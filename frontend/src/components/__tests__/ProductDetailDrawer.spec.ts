import { flushPromises, mount } from '@vue/test-utils'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { getProduct } from '@/api/products'
import type { ProductDetail } from '@/api/types'
import ProductDetailDrawer from '@/components/ProductDetailDrawer.vue'

vi.mock('@/api/products', () => ({ getProduct: vi.fn<typeof getProduct>() }))

const businessCards: ProductDetail = {
  id: 1,
  slug: 'business-cards',
  name: 'Business Cards',
  description: 'Business cards in matte, gloss, or soft-touch finish.',
  priceMin: 15,
  priceMax: 100,
  imageUrl: 'https://placehold.co/600x400/png?text=Business+Cards',
  categoryId: 3,
  categoryPath: [
    { id: 1, name: 'Print Products' },
    { id: 2, name: 'Business' },
    { id: 3, name: 'Business Essentials' },
  ],
  createdAt: '2026-12-06T15:00:00Z',
  updatedAt: '2026-12-06T15:00:00Z',
}

async function mountDrawer(fullScreen = false) {
  vi.mocked(getProduct).mockResolvedValue(businessCards)
  const wrapper = mount(ProductDetailDrawer, { props: { productId: 1, fullScreen } })
  await flushPromises()
  return wrapper
}

afterEach(() => {
  vi.clearAllMocks()
})

describe('ProductDetailDrawer', () => {
  it('open_WithProductId_RendersCategoryPathPriceRangeAndDescription', async () => {
    // AC-11
    const wrapper = await mountDrawer()

    expect(getProduct).toHaveBeenCalledWith(1)
    expect(wrapper.findAll('.el-breadcrumb__inner').map((item) => item.text())).toEqual([
      'Print Products',
      'Business',
      'Business Essentials',
    ])
    expect(wrapper.find('.price').text()).toBe('$15 – $100')
    expect(wrapper.text()).toContain('Business cards in matte, gloss, or soft-touch finish.')
  })

  it('open_OnMobile_FillsTheWholeScreen', async () => {
    // AC-11, AC-12: side panel on desktop, full-screen sheet on mobile
    const wrapper = await mountDrawer(true)

    expect(wrapper.find('.el-drawer').attributes('style')).toContain('width: 100%')
  })
})
