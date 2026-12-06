<script lang="ts">
// Named exports need a plain <script> block; ProductDetailDrawer reuses them so prices read the same everywhere.
export function formatPrice(value: number): string {
  const digits = Number.isInteger(value) ? 0 : 2
  return value.toLocaleString('en-US', {
    style: 'currency',
    currency: 'USD',
    minimumFractionDigits: digits,
    maximumFractionDigits: digits,
  })
}

export function formatPriceRange(min: number, max: number): string {
  return min === max ? formatPrice(min) : `${formatPrice(min)} – ${formatPrice(max)}`
}
</script>

<script setup lang="ts">
import type { ProductSummary } from '@/api/types'

defineProps<{ product: ProductSummary }>()
const emit = defineEmits<{ open: [] }>()
</script>

<template>
  <!-- The whole card is one button; "View details" is only its visible label, so it is kept out of the tab order. -->
  <el-card
    class="product-card"
    shadow="always"
    role="button"
    tabindex="0"
    :aria-label="`${product.name}, view details`"
    @click="emit('open')"
    @keydown.enter="emit('open')"
    @keydown.space.prevent="emit('open')"
  >
    <el-image class="thumb" :src="product.imageUrl ?? undefined" :alt="product.name" fit="cover" loading="lazy">
      <template #error><div class="thumb-fallback"></div></template>
    </el-image>
    <span class="meta">{{ product.categoryName }}</span>
    <h3 class="name">{{ product.name }}</h3>
    <span class="price">{{ formatPriceRange(product.priceMin, product.priceMax) }}</span>
    <el-button class="details" size="small" plain tabindex="-1" aria-hidden="true">View details</el-button>
  </el-card>
</template>

<style scoped>
.product-card {
  border: 1px solid transparent;
  cursor: pointer;
  transition: border-color 0.15s;
}

.product-card:hover {
  border-color: var(--fog);
}

.product-card:focus-visible {
  outline: 2px solid var(--ink);
  outline-offset: 2px;
}

.product-card :deep(.el-card__body) {
  display: flex;
  flex-direction: column;
  gap: var(--space-xs);
  height: 100%;
  padding: var(--space-md);
}

.thumb {
  display: block;
  width: 100%;
  aspect-ratio: 3 / 2;
  border-radius: var(--r-xl);
  background: var(--cloud);
}

.thumb-fallback {
  width: 100%;
  height: 100%;
  background: var(--cloud);
}

.name {
  font-size: 20px;
}

.details {
  align-self: flex-start;
  margin-top: var(--space-xxs);
}

/* DD-03 §3: compact two-column cards on phones; the card itself is the tap target, so the button is dropped. */
@media (max-width: 767px) {
  .product-card :deep(.el-card__body) {
    gap: var(--space-xxs);
    padding: var(--space-sm);
  }

  .name,
  .price {
    font-size: 16px;
  }

  .details {
    display: none;
  }
}
</style>
