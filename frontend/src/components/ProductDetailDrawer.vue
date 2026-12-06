<script setup lang="ts">
import { computed, shallowRef, watch } from 'vue'
import { getProduct } from '@/api/products'
import type { ProductDetail } from '@/api/types'
import { useAsync } from '@/composables/useAsync'
import { formatPrice, formatPriceRange } from './ProductCard.vue'

// DD-03 §3: a 480 px side panel on desktop, the whole screen on mobile.
const PANEL_WIDTH = '480px'

defineProps<{ fullScreen: boolean }>()
// The product shown; null closes the drawer.
const productId = defineModel<number | null>('productId', { required: true })

const product = shallowRef<ProductDetail | null>(null)
const { loading, error, run } = useAsync()

// The path runs from the top level down to the product's own category.
const categoryName = computed(() => {
  const path = product.value?.categoryPath ?? []
  return path[path.length - 1]?.name ?? ''
})

watch(
  productId,
  async (id) => {
    // Closing keeps the last product, so the panel does not go blank while it slides out.
    if (id === null) return
    if (product.value?.id !== id) product.value = null
    const result = await run(() => getProduct(id))
    // A late response for a product the user has already left is dropped.
    if (result && productId.value === id) product.value = result
  },
  { immediate: true },
)
</script>

<template>
  <el-drawer
    :model-value="productId !== null"
    direction="rtl"
    :size="fullScreen ? '100%' : PANEL_WIDTH"
    title="Product details"
    @closed="productId = null"
  >
    <div v-loading="loading" class="detail">
      <el-alert v-if="error" type="error" :title="error.message" show-icon :closable="false" />
      <template v-else-if="product">
        <el-image class="image" :src="product.imageUrl ?? undefined" :alt="product.name" fit="cover">
          <template #error><div class="image-fallback"></div></template>
        </el-image>
        <el-breadcrumb class="path" separator="/">
          <el-breadcrumb-item v-for="category in product.categoryPath" :key="category.id">
            {{ category.name }}
          </el-breadcrumb-item>
        </el-breadcrumb>
        <h2 class="name">{{ product.name }}</h2>
        <div class="price">{{ formatPriceRange(product.priceMin, product.priceMax) }}</div>
        <p v-if="product.description" class="description">{{ product.description }}</p>
        <el-descriptions class="facts" :column="1" border>
          <el-descriptions-item label="Product code">{{ product.slug }}</el-descriptions-item>
          <el-descriptions-item label="Category">{{ categoryName }}</el-descriptions-item>
          <el-descriptions-item label="Price range">
            From {{ formatPrice(product.priceMin) }} to {{ formatPrice(product.priceMax) }}
          </el-descriptions-item>
        </el-descriptions>
        <p class="note">Prices are ranges that depend on quantity, stock and finish.</p>
      </template>
    </div>
    <template #footer>
      <el-button @click="productId = null">Back to catalog</el-button>
    </template>
  </el-drawer>
</template>

<style scoped>
.detail {
  min-height: 200px;
}

.image {
  display: block;
  width: 100%;
  margin-bottom: var(--space-lg);
  aspect-ratio: 3 / 2;
  border-radius: var(--r-xl);
  background: var(--cloud);
}

.image-fallback {
  width: 100%;
  height: 100%;
  background: var(--cloud);
}

.path {
  margin-bottom: var(--space-xs);
  line-height: 1.4;
}

.name {
  margin-bottom: var(--space-sm);
  font-size: 32px;
}

.description {
  font-size: 18px;
  color: var(--charcoal);
}

.facts {
  margin-top: var(--space-xl);
}

.note {
  margin-top: var(--space-xl);
  padding: var(--space-sm) var(--space-md);
  border-radius: var(--r-lg);
  background: var(--cloud);
  color: var(--graphite);
  font-size: 12px;
}
</style>
