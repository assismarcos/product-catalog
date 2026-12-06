import { enableAutoUnmount, flushPromises, mount, type VueWrapper } from '@vue/test-utils'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { getCategoryTree } from '@/api/categories'
import { getProducts } from '@/api/products'
import type { CategoryNode } from '@/api/types'
import AdminView from '@/views/AdminView.vue'

vi.mock('@/api/categories')
vi.mock('@/api/products')

enableAutoUnmount(afterEach)

// Level 1 > Level 2 > Level 3, shaped like GET /api/categories/tree.
function chain(): CategoryNode[] {
  const node = (id: number, children: CategoryNode[]): CategoryNode => ({
    id,
    name: `Level ${id}`,
    parentId: id === 1 ? null : id - 1,
    level: id,
    productCount: 0,
    totalProductCount: 0,
    children,
  })
  return [node(1, [node(2, [node(3, [])])])]
}

function breadcrumb(wrapper: VueWrapper) {
  return wrapper.findAll('.el-breadcrumb__inner').map((item) => ({
    name: item.text(),
    link: item.find('a').exists(),
  }))
}

async function openSubcategory(wrapper: VueWrapper, name: string) {
  const button = wrapper.findAll('.subcats button').find((b) => b.text() === name)
  if (!button) throw new Error(`No subcategory button named ${name}`)
  await button.trigger('click')
  await flushPromises()
}

beforeEach(() => {
  // jsdom has no matchMedia; a non-matching query renders the desktop layout.
  const desktop = { matches: false, addEventListener: vi.fn<() => void>(), removeEventListener: vi.fn<() => void>() }
  vi.stubGlobal('matchMedia', vi.fn<() => typeof desktop>(() => desktop))
  vi.mocked(getCategoryTree).mockResolvedValue(chain())
  vi.mocked(getProducts).mockResolvedValue([])
})

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('AdminView', () => {
  it('breadcrumb_WithSubcategorySelected_EndsWithItAndLinksEveryAncestor', async () => {
    // DD-03 §3: the path above the details matches the category selected in the tree
    const wrapper = mount(AdminView)
    await flushPromises()
    expect(breadcrumb(wrapper)).toEqual([{ name: 'Level 1', link: false }])

    await openSubcategory(wrapper, 'Level 2')
    await openSubcategory(wrapper, 'Level 3')

    expect(breadcrumb(wrapper)).toEqual([
      { name: 'Level 1', link: true },
      { name: 'Level 2', link: true },
      { name: 'Level 3', link: false },
    ])
  })
})
