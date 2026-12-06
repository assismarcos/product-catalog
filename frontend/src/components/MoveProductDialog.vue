<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { ElMessage } from 'element-plus'
import { ApiError } from '@/api/http'
import { moveProduct } from '@/api/products'
import type { CategoryNode, ProductDetail, ProductSummary } from '@/api/types'
import { useCategoryTree } from '@/composables/useCategoryTree'

const props = defineProps<{
  categories: CategoryNode[]
  product: ProductSummary
  fullscreen?: boolean
}>()

const open = defineModel<boolean>({ required: true })
const emit = defineEmits<{ moved: [product: ProductDetail] }>()

const { byId, path } = useCategoryTree(() => props.categories)

const categorySelect = ref<{ focus: () => void }>()
const target = ref<number>()
const serverError = ref('')
const moving = ref(false)

const currentPath = computed(() =>
  path(props.product.categoryId)
    .map((node) => node.name)
    .join(' / '),
)

watch(
  open,
  (isOpen) => {
    if (!isOpen) return
    target.value = props.product.categoryId
    serverError.value = ''
  },
  { immediate: true },
)

watch(target, () => {
  serverError.value = ''
})

async function confirm() {
  if (target.value === undefined) return
  moving.value = true
  try {
    const moved = await moveProduct(props.product.id, { categoryId: target.value })
    ElMessage.success(`Moved to ${byId.value.get(moved.categoryId)?.name ?? 'the new category'}`)
    emit('moved', moved)
    open.value = false
  } catch (error) {
    if (!(error instanceof ApiError)) throw error
    // A target deleted meanwhile goes under the field; anything else (product.not_found) is a message.
    if (error.code === 'category.not_found') serverError.value = error.message
    else ElMessage.error(error.message)
  } finally {
    moving.value = false
  }
}
</script>

<template>
  <el-dialog
    v-model="open"
    :title="`Move “${product.name}”`"
    width="480px"
    :fullscreen="fullscreen"
    @opened="categorySelect?.focus()"
  >
    <el-form label-position="top" @submit.prevent="confirm">
      <el-form-item label="New category" :error="serverError">
        <el-tree-select
          ref="categorySelect"
          v-model="target"
          class="full-width"
          :data="categories"
          node-key="id"
          :props="{ label: 'name' }"
          check-strictly
          default-expand-all
          filterable
          :render-after-expand="false"
        />
        <div class="meta">Currently in {{ currentPath }}</div>
      </el-form-item>
    </el-form>
    <template #footer>
      <el-button @click="open = false">Cancel</el-button>
      <el-button
        type="primary"
        :disabled="target === undefined || target === product.categoryId"
        :loading="moving"
        @click="confirm"
      >
        Move
      </el-button>
    </template>
  </el-dialog>
</template>

<style scoped>
.full-width {
  width: 100%;
}
</style>
