<script setup lang="ts">
import { computed, onMounted, onUnmounted, reactive, ref, watch } from 'vue'
import { ArrowLeft, Delete, Edit, Folder, Plus, Rank } from '@element-plus/icons-vue'
import { ElMessage, ElMessageBox, vLoading, type TreeNodeData } from 'element-plus'
import { deleteCategory, getCategoryTree } from '@/api/categories'
import { ApiError } from '@/api/http'
import { deleteProduct, getProducts } from '@/api/products'
import type { CategoryNode, CategoryResponse, ProductDetail, ProductSummary } from '@/api/types'
import CategoryFormDialog from '@/components/CategoryFormDialog.vue'
import MoveCategoryDialog from '@/components/MoveCategoryDialog.vue'
import MoveProductDialog from '@/components/MoveProductDialog.vue'
import ProductFormDialog from '@/components/ProductFormDialog.vue'
import { useAsync } from '@/composables/useAsync'
import { MAX_DEPTH, useCategoryTree } from '@/composables/useCategoryTree'

// Same breakpoint as the CSS below (DD-03 §3): below it the tree and the detail are two screens.
const mobileQuery = window.matchMedia('(max-width: 767px)')
const isMobile = ref(mobileQuery.matches)

const categories = ref<CategoryNode[]>([])
const { byId, path, descendants } = useCategoryTree(categories)
const { loading: treeLoading, error: treeError, run: runTreeLoad } = useAsync()
const { loading: productsLoading, error: productsError, run: runProductsLoad } = useAsync()

const selectedId = ref<number | null>(null)
const showDetail = ref(false)
const products = ref<ProductSummary[]>([])

// Nodes the user opened, so reloading the tree keeps them open.
const expanded = new Set<number>()
const expandedKeys = ref<number[]>([])

const categoryForm = reactive<{ open: boolean; category: CategoryNode | null; parentId: number | null }>({
  open: false,
  category: null,
  parentId: null,
})
const moveCategoryOpen = ref(false)
const productForm = reactive<{ open: boolean; productId: number | null }>({ open: false, productId: null })
const moveProductForm = reactive<{ open: boolean; product: ProductSummary | null }>({ open: false, product: null })

const current = computed(() => (selectedId.value === null ? undefined : byId.value.get(selectedId.value)))
const ancestors = computed(() => (current.value ? path(current.value.id).slice(0, -1) : []))
const atMaxDepth = computed(() => (current.value?.level ?? 0) >= MAX_DEPTH)

function plural(count: number, one: string, many: string) {
  return `${count} ${count === 1 ? one : many}`
}

// Whole prices read as "$15"; others keep their cents ("$15.50").
function formatPrice(value: number) {
  return value.toLocaleString('en-US', {
    style: 'currency',
    currency: 'USD',
    minimumFractionDigits: Number.isInteger(value) ? 0 : 2,
  })
}

function priceRange(product: ProductSummary) {
  return `${formatPrice(product.priceMin)} – ${formatPrice(product.priceMax)}`
}

async function loadTree() {
  const tree = await runTreeLoad(getCategoryTree)
  if (!tree) return
  // The first load opens the top level, as in the prototype.
  if (!categories.value.length) tree.forEach((root) => expanded.add(root.id))
  expandedKeys.value = [...expanded]
  categories.value = tree
  if (selectedId.value === null || !byId.value.has(selectedId.value)) {
    // First load, or the category was deleted elsewhere (AC-9: the tree is reloaded when the tab is shown again).
    selectedId.value = tree[0]?.id ?? null
    showDetail.value = false
  }
}

async function loadProducts() {
  const id = selectedId.value
  products.value = []
  if (id === null) return
  const list = await runProductsLoad(() => getProducts({ categoryIds: [id] }))
  if (!list || selectedId.value !== id) return
  // The API adds descendants (AC-10); the admin lists only the category's own products.
  products.value = list.filter((product) => product.categoryId === id)
}

function refresh() {
  return Promise.all([loadTree(), loadProducts()])
}

watch(selectedId, loadProducts)

function select(id: number) {
  selectedId.value = id
  showDetail.value = true
}

function onNodeClick(node: TreeNodeData) {
  select(node.id)
}

function onNodeExpand(node: TreeNodeData) {
  expanded.add(node.id)
}

// el-tree also opens the parents of every default-expanded key, so a closed node forgets its subtree too.
function onNodeCollapse(node: TreeNodeData) {
  for (const key of [node.id, ...descendants(node.id)]) expanded.delete(key)
}

function openCreateCategory(parentId: number | null) {
  Object.assign(categoryForm, { open: true, category: null, parentId })
}

function openRenameCategory() {
  Object.assign(categoryForm, { open: true, category: current.value ?? null, parentId: null })
}

async function onCategorySaved(saved: CategoryResponse) {
  await loadTree()
  select(saved.id)
}

function confirmDelete(title: string, message: string) {
  return ElMessageBox.confirm(message, title, {
    type: 'warning',
    confirmButtonText: 'Delete',
    confirmButtonClass: 'el-button--danger',
    cancelButtonText: 'Cancel',
  }).then(
    () => true,
    () => false,
  )
}

function showBlockedDelete(message: string) {
  return ElMessageBox.alert(message, 'Can’t delete this category', {
    type: 'error',
    confirmButtonText: 'Got it',
    closeOnPressEscape: true,
  }).catch(() => undefined)
}

async function removeCategory() {
  const category = current.value
  if (!category) return

  // AC-6: deleting never cascades, so a category with content is refused with the counts.
  const contents: string[] = []
  if (category.children.length) contents.push(plural(category.children.length, 'subcategory', 'subcategories'))
  if (category.productCount) contents.push(plural(category.productCount, 'product', 'products'))
  if (contents.length) {
    await showBlockedDelete(
      `“${category.name}” still has ${contents.join(' and ')}. Move or delete them first. Nothing is deleted in cascade.`,
    )
    return
  }

  if (!(await confirmDelete('Delete category?', `“${category.name}” will be permanently deleted.`))) return
  try {
    await deleteCategory(category.id)
  } catch (error) {
    if (!(error instanceof ApiError)) throw error
    // Content added since the tree loaded: the server detail gives the counts.
    if (error.code === 'category.not_empty') await showBlockedDelete(error.message)
    else ElMessage.error(error.message)
    await refresh()
    return
  }
  ElMessage.success('Category deleted')
  selectedId.value = category.parentId
  showDetail.value = false
  await loadTree()
}

function openCreateProduct() {
  Object.assign(productForm, { open: true, productId: null })
}

function openEditProduct(product: ProductSummary) {
  Object.assign(productForm, { open: true, productId: product.id })
}

function openMoveProduct(product: ProductSummary) {
  Object.assign(moveProductForm, { open: true, product })
}

// Shows the product where it now lives, as the prototype does.
async function onProductSaved(product: ProductDetail) {
  if (selectedId.value === product.categoryId) {
    await refresh()
  } else {
    selectedId.value = product.categoryId
    await loadTree()
  }
}

async function removeProduct(product: ProductSummary) {
  const message = `“${product.name}” will be removed from the storefront and permanently deleted.`
  if (!(await confirmDelete('Delete product?', message))) return
  try {
    await deleteProduct(product.id)
    ElMessage.success('Product deleted')
  } catch (error) {
    if (!(error instanceof ApiError)) throw error
    ElMessage.error(error.message)
  }
  await refresh()
}

function onBreakpointChange(event: MediaQueryListEvent) {
  isMobile.value = event.matches
}

function onVisibilityChange() {
  if (document.visibilityState === 'visible') refresh()
}

onMounted(() => {
  mobileQuery.addEventListener('change', onBreakpointChange)
  document.addEventListener('visibilitychange', onVisibilityChange)
  loadTree()
})

onUnmounted(() => {
  mobileQuery.removeEventListener('change', onBreakpointChange)
  document.removeEventListener('visibilitychange', onVisibilityChange)
})
</script>

<template>
  <div v-if="!isMobile || !showDetail" class="page-head">
    <div>
      <h1>Catalog</h1>
      <p class="caption">Organize categories and the products inside them.</p>
    </div>
    <el-button v-if="!isMobile" :icon="Plus" @click="openCreateCategory(null)">New category</el-button>
  </div>

  <div class="admin">
    <el-card v-show="!isMobile || !showDetail" class="tree-panel" :shadow="isMobile ? 'never' : 'always'">
      <div class="panel-head">
        <h2>Categories</h2>
        <el-button v-if="isMobile" size="small" :icon="Plus" @click="openCreateCategory(null)">New</el-button>
      </div>
      <el-alert v-if="treeError" type="error" :title="treeError.message" :closable="false" />
      <el-tree
        v-loading="treeLoading && !categories.length"
        :data="categories"
        node-key="id"
        :props="{ label: 'name' }"
        highlight-current
        :current-node-key="selectedId ?? undefined"
        :default-expanded-keys="expandedKeys"
        :expand-on-click-node="false"
        empty-text="No categories yet."
        @node-click="onNodeClick"
        @node-expand="onNodeExpand"
        @node-collapse="onNodeCollapse"
      >
        <template #default="{ data }">
          <span class="tree-node">
            <el-icon class="folder"><Folder /></el-icon>
            <span class="tree-name">{{ data.name }}</span>
            <span class="tree-count">{{ data.productCount || '' }}</span>
          </span>
        </template>
      </el-tree>
    </el-card>

    <el-card v-if="current && (!isMobile || showDetail)" class="detail" :shadow="isMobile ? 'never' : 'always'">
      <el-button v-if="isMobile" class="back" link :icon="ArrowLeft" @click="showDetail = false">
        All categories
      </el-button>
      <el-breadcrumb separator="/">
        <el-breadcrumb-item v-for="ancestor in ancestors" :key="ancestor.id">
          <a href="#" class="crumb" @click.prevent="select(ancestor.id)">{{ ancestor.name }}</a>
        </el-breadcrumb-item>
        <!-- The path ends with the selected category; Element Plus styles the last item as plain text. -->
        <el-breadcrumb-item>{{ current.name }}</el-breadcrumb-item>
      </el-breadcrumb>

      <div class="detail-head">
        <div>
          <h2>{{ current.name }}</h2>
          <div class="caption">
            Level {{ current.level }} of {{ MAX_DEPTH }} ·
            {{ plural(current.children.length, 'subcategory', 'subcategories') }} ·
            {{ plural(current.productCount, 'product', 'products') }}
          </div>
          <div class="depth" aria-hidden="true">
            <span v-for="n in MAX_DEPTH" :key="n" :class="{ on: n <= current.level }"></span>
          </div>
        </div>
        <div class="actions">
          <el-button plain :icon="Edit" @click="openRenameCategory">Rename</el-button>
          <el-button plain :icon="Rank" @click="moveCategoryOpen = true">Move</el-button>
          <el-button plain type="danger" :icon="Delete" @click="removeCategory">Delete</el-button>
        </div>
      </div>

      <div class="section-title">
        <h3>Subcategories</h3>
        <el-tooltip :disabled="!atMaxDepth" :content="`Maximum depth reached (${MAX_DEPTH} levels)`">
          <span>
            <el-button size="small" :icon="Plus" :disabled="atMaxDepth" @click="openCreateCategory(current.id)">
              Add subcategory
            </el-button>
          </span>
        </el-tooltip>
      </div>
      <div v-if="current.children.length" class="subcats">
        <el-button v-for="child in current.children" :key="child.id" round @click="select(child.id)">
          {{ child.name }}
        </el-button>
      </div>
      <p v-else class="caption flat">
        {{ atMaxDepth ? `This category is at the maximum depth (${MAX_DEPTH}).` : 'No subcategories.' }}
      </p>

      <div class="section-title">
        <h3>Products</h3>
        <el-button type="primary" size="small" :icon="Plus" @click="openCreateProduct">Add product</el-button>
      </div>
      <div v-loading="productsLoading" class="products">
        <el-alert v-if="productsError" type="error" :title="productsError.message" :closable="false" />
        <el-empty
          v-else-if="!products.length"
          v-show="!productsLoading"
          description="No products in this category yet."
          :image-size="80"
        />
        <!-- el-table types slot rows loosely (DefaultRow); they are the ProductSummary rows bound to :data. -->
        <el-table v-else-if="!isMobile" :data="products" row-key="id">
          <el-table-column width="88">
            <template #default="{ row }">
              <el-image class="thumb" :src="row.imageUrl ?? ''" fit="cover" alt="">
                <template #error><span></span></template>
              </el-image>
            </template>
          </el-table-column>
          <el-table-column label="Name" prop="name" min-width="160">
            <template #default="{ row }">
              <strong class="product-name">{{ row.name }}</strong>
            </template>
          </el-table-column>
          <el-table-column label="Code" prop="slug" min-width="130" />
          <el-table-column label="Price range" min-width="140">
            <template #default="{ row }">{{ priceRange(row as ProductSummary) }}</template>
          </el-table-column>
          <el-table-column width="168" align="right">
            <template #default="{ row }">
              <span class="row-actions">
                <el-tooltip content="Edit">
                  <el-button
                    link
                    :icon="Edit"
                    :aria-label="`Edit ${row.name}`"
                    @click="openEditProduct(row as ProductSummary)"
                  />
                </el-tooltip>
                <el-tooltip content="Move to another category">
                  <el-button
                    link
                    :icon="Rank"
                    :aria-label="`Move ${row.name}`"
                    @click="openMoveProduct(row as ProductSummary)"
                  />
                </el-tooltip>
                <el-tooltip content="Delete">
                  <el-button
                    link
                    type="danger"
                    :icon="Delete"
                    :aria-label="`Delete ${row.name}`"
                    @click="removeProduct(row as ProductSummary)"
                  />
                </el-tooltip>
              </span>
            </template>
          </el-table-column>
        </el-table>
        <ul v-else class="product-cards">
          <li v-for="product in products" :key="product.id" class="product-card">
            <el-image class="thumb" :src="product.imageUrl ?? ''" fit="cover" alt="">
              <template #error><span></span></template>
            </el-image>
            <strong class="product-name">{{ product.name }}</strong>
            <span class="row-actions">
              <el-button link :icon="Edit" :aria-label="`Edit ${product.name}`" @click="openEditProduct(product)" />
              <el-button link :icon="Rank" :aria-label="`Move ${product.name}`" @click="openMoveProduct(product)" />
              <el-button
                link
                type="danger"
                :icon="Delete"
                :aria-label="`Delete ${product.name}`"
                @click="removeProduct(product)"
              />
            </span>
            <span class="caption">{{ priceRange(product) }}</span>
          </li>
        </ul>
      </div>
    </el-card>

    <el-card v-else-if="!isMobile && !treeLoading && !treeError" class="detail" shadow="always">
      <el-empty description="Create a category to start the catalog." />
    </el-card>
  </div>

  <CategoryFormDialog
    v-model="categoryForm.open"
    :categories="categories"
    :category="categoryForm.category"
    :parent-id="categoryForm.parentId"
    :fullscreen="isMobile"
    @saved="onCategorySaved"
  />
  <MoveCategoryDialog
    v-if="current"
    v-model="moveCategoryOpen"
    :categories="categories"
    :category="current"
    :fullscreen="isMobile"
    @moved="loadTree"
  />
  <ProductFormDialog
    v-model="productForm.open"
    :categories="categories"
    :product-id="productForm.productId"
    :category-id="selectedId"
    :fullscreen="isMobile"
    @saved="onProductSaved"
  />
  <MoveProductDialog
    v-if="moveProductForm.product"
    v-model="moveProductForm.open"
    :categories="categories"
    :product="moveProductForm.product"
    :fullscreen="isMobile"
    @moved="refresh"
  />
</template>

<style scoped>
.page-head {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: var(--space-md);
  margin: var(--space-xxl) 0 var(--space-xl);
}

.page-head h1 {
  font-size: 32px;
}

.page-head .caption {
  margin: 6px 0 0;
}

.admin {
  display: grid;
  grid-template-columns: 340px minmax(0, 1fr);
  align-items: start;
  gap: var(--space-xl);
}

/* Sticky under the nav; it scrolls on its own when the tree is taller than the screen. */
.tree-panel {
  position: sticky;
  top: calc(var(--header-height) + var(--space-xl));
  max-height: calc(100vh - var(--header-height) - var(--status-height) - 2 * var(--space-xl));
  overflow: auto;
}

.panel-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: var(--space-xs);
}

.panel-head h2 {
  font-size: 20px;
}

.folder {
  color: var(--graphite);
}

.detail :deep(.el-card__body) {
  padding: var(--space-xxl);
}

.detail-head {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-start;
  justify-content: space-between;
  gap: var(--space-md);
}

.detail-head h2 {
  margin: var(--space-xs) 0;
  font-size: 32px;
}

.depth {
  display: flex;
  gap: 3px;
  margin-top: 10px;
}

.depth span {
  width: 18px;
  height: 6px;
  border-radius: 2px;
  background: var(--fog);
}

.depth span.on {
  background: var(--ink);
}

.actions,
.subcats {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-xs);
}

/* The flex gap spaces the buttons; Element Plus would add its own margin between siblings. */
.actions .el-button,
.subcats .el-button {
  margin-left: 0;
}

.subcats .el-button {
  font-weight: 500;
  letter-spacing: 0;
  text-transform: none;
}

.section-title {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-sm);
  margin: var(--space-xxl) 0 var(--space-sm);
}

.section-title h3 {
  font-size: 20px;
}

.flat {
  margin: 0;
}

/* Room for the loading mask before the first products arrive. */
.products {
  min-height: 120px;
}

.thumb {
  display: block;
  width: 64px;
  height: 44px;
  border-radius: var(--r-lg);
  background: var(--cloud);
}

.product-name {
  font-weight: 600;
}

.row-actions {
  display: inline-flex;
}

.row-actions .el-button {
  min-width: 44px;
  margin-left: 0;
  font-size: 18px;
}

.product-cards {
  margin: 0;
  padding: 0;
  list-style: none;
}

.product-card {
  display: grid;
  grid-template-columns: 64px minmax(0, 1fr) auto;
  align-items: center;
  gap: var(--space-xxs) var(--space-sm);
  padding: var(--space-sm) 0;
  border-bottom: 1px solid var(--hairline);
}

.product-card .thumb {
  grid-row: span 2;
}

.product-card .row-actions {
  grid-row: span 2;
  grid-column: 3;
}

.back {
  margin: var(--space-xs) 0 var(--space-xxs) calc(-1 * var(--space-xxs));
}

/* Breadcrumb links reach 44px on touch screens (DESIGN-hp.md, Touch Targets). */
@media (pointer: coarse) {
  .crumb {
    display: inline-flex;
    align-items: center;
    min-height: 44px;
  }
}

@media (max-width: 1023px) {
  .admin {
    grid-template-columns: 280px minmax(0, 1fr);
  }

  .detail :deep(.el-card__body) {
    padding: var(--space-xl);
  }
}

@media (max-width: 767px) {
  .page-head {
    margin: var(--space-md) 0;
  }

  .page-head h1 {
    font-size: 24px;
  }

  .admin {
    grid-template-columns: 1fr;
  }

  .tree-panel {
    position: static;
    max-height: none;
  }

  .tree-panel :deep(.el-card__body),
  .detail :deep(.el-card__body) {
    padding: 0;
  }

  .detail-head h2 {
    font-size: 26px;
  }

  .actions .el-button {
    flex: 1;
  }
}
</style>
