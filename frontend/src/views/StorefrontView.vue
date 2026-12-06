<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, shallowRef } from 'vue'
import { Filter, Search } from '@element-plus/icons-vue'
import { getCategoryTree } from '@/api/categories'
import { getProducts } from '@/api/products'
import type { CategoryNode, ProductSummary } from '@/api/types'
import { useAsync } from '@/composables/useAsync'
import { useCategoryTree } from '@/composables/useCategoryTree'
import CategoryFilter from '@/components/CategoryFilter.vue'
import ProductCard from '@/components/ProductCard.vue'
import ProductDetailDrawer from '@/components/ProductDetailDrawer.vue'

// DD-03 §3: typing waits for a pause before the name search is sent.
const SEARCH_DEBOUNCE_MS = 300
// DD-03 §3: below 768 px the tree moves into a drawer and details fill the screen (same breakpoint as the styles).
const mobileQuery = window.matchMedia('(max-width: 767px)')

const tree = shallowRef<CategoryNode[]>([])
const products = shallowRef<ProductSummary[]>([])
const selectedIds = ref<number[]>([])
const search = ref('')
const openProductId = ref<number | null>(null)
const filtersOpen = ref(false)
const isMobile = ref(mobileQuery.matches)

const { byId } = useCategoryTree(tree)
const { loading: treeLoading, error: treeError, run: runTree } = useAsync()
const { loading: productsLoading, error: productsError, run: runProducts } = useAsync()

// CategoryFilter already keeps only the top-most checked categories, so each selected id is one chip.
const chips = computed(() => selectedIds.value.flatMap((id) => byId.value.get(id) ?? []))
const resultLabel = computed(() => `${products.value.length} ${products.value.length === 1 ? 'product' : 'products'}`)
const hasFilters = computed(() => selectedIds.value.length > 0 || search.value.trim() !== '')
const loadError = computed(() => treeError.value ?? productsError.value)

async function loadTree() {
  const result = await runTree(getCategoryTree)
  if (!result) return
  tree.value = result
  // A category deleted in the admin since the last load leaves the filter (AC-9).
  selectedIds.value = selectedIds.value.filter((id) => byId.value.has(id))
}

let latestProductsRequest = 0
async function loadProducts() {
  const request = ++latestProductsRequest
  const result = await runProducts(() => getProducts({ categoryIds: selectedIds.value, search: search.value }))
  // A slower answer to an older filter must not replace the newer one.
  if (result && request === latestProductsRequest) products.value = result
}

// AC-10: the server expands each selected id to its subtree.
function selectCategories(ids: number[]) {
  selectedIds.value = ids
  loadProducts()
}

function removeChip(id: number) {
  selectCategories(selectedIds.value.filter((selectedId) => selectedId !== id))
}

let searchTimer: ReturnType<typeof setTimeout> | undefined
function scheduleSearch() {
  clearTimeout(searchTimer)
  searchTimer = setTimeout(loadProducts, SEARCH_DEBOUNCE_MS)
}

function clearFilters() {
  clearTimeout(searchTimer)
  search.value = ''
  selectCategories([])
}

// AC-9: "live" means the tree is read again when the tab becomes visible.
async function onVisibilityChange() {
  if (document.visibilityState !== 'visible') return
  await loadTree()
  await loadProducts()
}

function onMobileChange(event: MediaQueryListEvent) {
  isMobile.value = event.matches
}

onMounted(() => {
  loadTree()
  loadProducts()
  document.addEventListener('visibilitychange', onVisibilityChange)
  mobileQuery.addEventListener('change', onMobileChange)
})

onBeforeUnmount(() => {
  clearTimeout(searchTimer)
  document.removeEventListener('visibilitychange', onVisibilityChange)
  mobileQuery.removeEventListener('change', onMobileChange)
})
</script>

<template>
  <div class="storefront">
    <!-- defer: App renders the nav bar target in the same pass as this view. -->
    <Teleport defer to="#nav-actions">
      <el-input
        v-model="search"
        class="search"
        placeholder="Search products"
        aria-label="Search products"
        clearable
        :suffix-icon="Search"
        @input="scheduleSearch"
      />
    </Teleport>

    <section class="hero">
      <h1>Print products</h1>
      <p>Pick one or more categories to narrow the catalog.</p>
    </section>

    <div class="shop">
      <el-card v-if="!isMobile" v-loading="treeLoading" class="sidebar" shadow="always" role="region" aria-label="Categories">
        <div class="sidebar-head">
          <h2>Categories</h2>
          <el-button link type="primary" :disabled="selectedIds.length === 0" @click="selectCategories([])">
            Clear
          </el-button>
        </div>
        <CategoryFilter :tree="tree" :model-value="selectedIds" @update:model-value="selectCategories" />
      </el-card>

      <section class="results" aria-label="Products">
        <div class="toolbar">
          <el-button v-if="isMobile" size="small" :icon="Filter" @click="filtersOpen = true">
            Filters<template v-if="chips.length"> ({{ chips.length }})</template>
          </el-button>
          <el-tag
            v-for="chip in chips"
            :key="chip.id"
            class="chip"
            closable
            disable-transitions
            @close="removeChip(chip.id)"
          >
            {{ chip.name }}
          </el-tag>
          <el-button v-if="chips.length > 1" link type="primary" @click="selectCategories([])">Clear all</el-button>
          <span class="count" role="status">{{ resultLabel }}</span>
        </div>

        <el-alert v-if="loadError" class="load-error" type="error" :title="loadError.message" show-icon :closable="false" />

        <div v-loading="productsLoading" class="grid-area">
          <el-empty
            v-if="!productsLoading && products.length === 0"
            :description="
              hasFilters ? 'No products here yet. Try another category or clear the filters.' : 'No products yet.'
            "
          >
            <el-button v-if="hasFilters" @click="clearFilters">Clear filters</el-button>
          </el-empty>
          <div v-else class="grid">
            <ProductCard
              v-for="product in products"
              :key="product.id"
              :product="product"
              @open="openProductId = product.id"
            />
          </div>
        </div>
      </section>
    </div>

    <ProductDetailDrawer v-model:product-id="openProductId" :full-screen="isMobile" />

    <el-drawer v-if="isMobile" v-model="filtersOpen" direction="btt" size="100%" title="Filter by category">
      <CategoryFilter :tree="tree" :model-value="selectedIds" @update:model-value="selectCategories" />
      <template #footer>
        <div class="filters-foot">
          <el-button @click="selectCategories([])">Clear</el-button>
          <el-button type="primary" @click="filtersOpen = false">Show {{ resultLabel }}</el-button>
        </div>
      </template>
    </el-drawer>
  </div>
</template>

<style scoped>
.search {
  flex: 1;
  max-width: 520px;
}

.hero {
  margin: var(--space-xxl) 0 var(--space-xl);
}

.hero h1 {
  font-size: 44px;
}

.hero p {
  margin: var(--space-xs) 0 0;
  color: var(--charcoal);
  font-size: 18px;
}

.shop {
  display: grid;
  grid-template-columns: 300px 1fr;
  gap: var(--space-xxl);
  align-items: start;
}

/* Lets the chip row scroll instead of widening the page. */
.results {
  min-width: 0;
}

.sidebar {
  position: sticky;
  top: calc(var(--header-height) + var(--space-xl));
  max-height: calc(100vh - var(--header-height) - var(--status-height) - 2 * var(--space-xl));
  overflow: auto;
}

.sidebar-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: var(--space-xs);
}

.sidebar-head h2 {
  font-size: 20px;
}

.toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: var(--space-xs);
  min-height: 36px;
  margin-bottom: var(--space-lg);
}

.count {
  margin-left: auto;
  color: var(--graphite);
  font-size: 14px;
}

.load-error {
  margin-bottom: var(--space-lg);
}

.grid-area {
  min-height: 200px;
}

.grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(240px, 1fr));
  gap: var(--space-xl);
}

.filters-foot {
  display: flex;
  gap: var(--space-sm);
}

.filters-foot .el-button--primary {
  flex: 1;
}

@media (max-width: 1023px) {
  .shop {
    grid-template-columns: 260px 1fr;
    gap: var(--space-xl);
  }

  /* DD-03 §3 asks for 2–3 columns here; 240 px cards would leave a single column at 768 px. */
  .grid {
    grid-template-columns: repeat(auto-fill, minmax(180px, 1fr));
  }
}

@media (max-width: 767px) {
  .hero {
    margin: var(--space-lg) 0 var(--space-md);
  }

  .hero h1 {
    font-size: 30px;
  }

  .hero p {
    font-size: 16px;
  }

  .shop {
    grid-template-columns: 1fr;
  }

  /* Chips scroll sideways on phones, edge to edge of the container padding. */
  .toolbar {
    flex-wrap: nowrap;
    margin: 0 calc(-1 * var(--space-md)) var(--space-sm);
    padding: 0 var(--space-md) var(--space-xxs);
    overflow-x: auto;
  }

  .chip,
  .count {
    flex-shrink: 0;
    white-space: nowrap;
  }

  .grid {
    grid-template-columns: 1fr 1fr;
    gap: var(--space-sm);
  }
}
</style>
