import { enableAutoUnmount, flushPromises, mount, type VueWrapper } from '@vue/test-utils'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { getCategoryTree } from '@/api/categories'
import { getProduct, getProducts } from '@/api/products'
import type { CategoryNode, ProductSummary } from '@/api/types'
import ProductCard from '@/components/ProductCard.vue'
import StorefrontView from '@/views/StorefrontView.vue'

vi.mock('@/api/categories', () => ({ getCategoryTree: vi.fn<typeof getCategoryTree>() }))
vi.mock('@/api/products', () => ({
  getProducts: vi.fn<typeof getProducts>(),
  getProduct: vi.fn<typeof getProduct>(),
}))

// Each test mounts its own view; a leftover one would still react to document events.
enableAutoUnmount(afterEach)

function category(id: number, name: string, children: CategoryNode[] = []): CategoryNode {
  return { id, name, parentId: null, level: 0, productCount: 0, totalProductCount: 0, children }
}

// Fills parentId and level the way GET /api/categories/tree returns them.
function tree(roots: CategoryNode[]): CategoryNode[] {
  const link = (node: CategoryNode, parent: CategoryNode | null) => {
    node.parentId = parent?.id ?? null
    node.level = (parent?.level ?? 0) + 1
    node.children.forEach((child) => link(child, node))
  }
  roots.forEach((root) => link(root, null))
  return roots
}

function catalog(): CategoryNode[] {
  return tree([
    category(1, 'Print Products', [
      category(2, 'Business', [category(3, 'Business Essentials'), category(4, 'Marketing Materials')]),
      category(5, 'Publishing', [category(6, 'Stationery')]),
    ]),
  ])
}

function product(id: number, name: string, categoryId: number, categoryName: string): ProductSummary {
  return { id, slug: `product-${id}`, name, priceMin: 15, priceMax: 100, imageUrl: null, categoryId, categoryName }
}

const businessCards = product(1, 'Business Cards', 3, 'Business Essentials')
const flyers = product(2, 'Flyers', 4, 'Marketing Materials')
const books = product(3, 'Books', 6, 'Stationery')

// Stands in for the server: Business (2) expands to its subtree, no ids means the whole catalog (AC-10).
function serveProducts() {
  vi.mocked(getProducts).mockImplementation(async (query = {}) =>
    query.categoryIds?.includes(2) ? [businessCards, flyers] : [businessCards, flyers, books],
  )
}

async function mountStorefront() {
  // The search box teleports into App's nav bar, which is not mounted here.
  const wrapper = mount(StorefrontView, { global: { stubs: { teleport: true } } })
  await flushPromises()
  return wrapper
}

async function checkCategory(wrapper: VueWrapper, name: string) {
  const node = wrapper.findAll('.el-tree-node').find((n) => n.find('.tree-name').text() === name)
  if (!node) throw new Error(`No tree node named ${name}`)
  await node.find('input[type="checkbox"]').setValue(true)
  await flushPromises()
}

function productNames(wrapper: VueWrapper) {
  return wrapper.findAllComponents(ProductCard).map((card) => card.props('product').name)
}

function chipNames(wrapper: VueWrapper) {
  return wrapper.findAll('.chip').map((chip) => chip.text())
}

beforeEach(() => {
  // jsdom has no matchMedia; a non-matching query renders the desktop layout.
  const desktop = { matches: false, addEventListener: vi.fn<() => void>(), removeEventListener: vi.fn<() => void>() }
  vi.stubGlobal('matchMedia', vi.fn<() => typeof desktop>(() => desktop))
  vi.mocked(getCategoryTree).mockResolvedValue(catalog())
  serveProducts()
})

afterEach(() => {
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
  vi.clearAllMocks()
})

describe('StorefrontView', () => {
  it('checkCategory_WithParent_RequestsItsIdAndShowsItsSubtreeProducts', async () => {
    // AC-10
    // Arrange
    const wrapper = await mountStorefront()

    // Act
    await checkCategory(wrapper, 'Business')

    // Assert
    expect(getProducts).toHaveBeenLastCalledWith(expect.objectContaining({ categoryIds: [2] }))
    expect(productNames(wrapper)).toEqual(['Business Cards', 'Flyers'])
    expect(chipNames(wrapper)).toEqual(['Business'])
  })

  it('clearFilter_AfterCheckingCategory_ShowsAllProducts', async () => {
    // AC-10
    // Arrange
    const wrapper = await mountStorefront()
    await checkCategory(wrapper, 'Business')

    // Act
    const clear = wrapper.findAll('button').find((button) => button.text() === 'Clear')
    await clear?.trigger('click')
    await flushPromises()

    // Assert
    expect(getProducts).toHaveBeenLastCalledWith(expect.objectContaining({ categoryIds: [] }))
    expect(productNames(wrapper)).toEqual(['Business Cards', 'Flyers', 'Books'])
    expect(chipNames(wrapper)).toEqual([])
    expect(wrapper.findAll('.el-tree-node.is-checked')).toHaveLength(0)
  })

  it('visibilityChange_WhenTabBecomesVisible_ReloadsTheTree', async () => {
    // AC-9
    // Arrange
    await mountStorefront()
    vi.spyOn(document, 'visibilityState', 'get').mockReturnValue('visible')

    // Act
    document.dispatchEvent(new Event('visibilitychange'))
    await flushPromises()

    // Assert
    expect(getCategoryTree).toHaveBeenCalledTimes(2)
  })
})
