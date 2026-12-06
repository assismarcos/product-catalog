import { flushPromises, mount, type VueWrapper } from '@vue/test-utils'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { moveCategory } from '@/api/categories'
import type { CategoryNode } from '@/api/types'
import MoveCategoryDialog from '@/components/MoveCategoryDialog.vue'

vi.mock('@/api/categories', () => ({ moveCategory: vi.fn<typeof moveCategory>() }))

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

// A single branch "Level 1" ... "Level <depth>" with ids firstId, firstId + 1, ...
function chain(firstId: number, depth: number, level = 1): CategoryNode {
  const node = category(firstId, `Level ${level}`)
  if (level < depth) node.children.push(chain(firstId + 1, depth, level + 1))
  return node
}

// Business (height 2) is the category being moved; the Level chain ends at level 9.
function catalog() {
  const business = category(2, 'Business', [category(3, 'Business Essentials')])
  const categories = tree([category(1, 'Print Products', [business, category(4, 'Publishing')]), chain(101, 9)])
  return { categories, business }
}

// el-dialog renders its content on the tick after it opens.
async function mountDialog() {
  const { categories, business } = catalog()
  const wrapper = mount(MoveCategoryDialog, { props: { modelValue: true, categories, category: business } })
  await flushPromises()
  return wrapper
}

function target(wrapper: VueWrapper, name: string) {
  const found = wrapper.findAll('.move-target').find((t) => t.find('.move-target-name').text() === name)
  if (!found) throw new Error(`No move target "${name}"`)
  return found
}

function reasonOf(wrapper: VueWrapper, name: string) {
  return target(wrapper, name).find('.move-target-reason').text()
}

function button(wrapper: VueWrapper, text: string) {
  const found = wrapper.findAll('button').find((b) => b.text() === text)
  if (!found) throw new Error(`No button "${text}"`)
  return found
}

beforeEach(() => {
  vi.resetAllMocks()
})

describe('MoveCategoryDialog', () => {
  it('tree_DisablesTheCategoryItselfWithItsReason', async () => {
    // AC-4
    const wrapper = await mountDialog()

    expect(target(wrapper, 'Business').classes()).toContain('is-blocked')
    expect(reasonOf(wrapper, 'Business')).toBe('this category')
  })

  it('tree_DisablesDescendantsWithTheirReason', async () => {
    // AC-4
    const wrapper = await mountDialog()

    expect(target(wrapper, 'Business Essentials').classes()).toContain('is-blocked')
    expect(reasonOf(wrapper, 'Business Essentials')).toBe('inside this category')
  })

  it('tree_DisablesTargetsThatWouldExceedTenLevelsWithTheReason', async () => {
    // AC-5: Level 9 + height 2 = level 11; Level 8 + height 2 = level 10
    const wrapper = await mountDialog()

    expect(target(wrapper, 'Level 9').classes()).toContain('is-blocked')
    expect(reasonOf(wrapper, 'Level 9')).toBe('would exceed 10 levels')
    expect(target(wrapper, 'Level 8').classes()).not.toContain('is-blocked')
    expect(reasonOf(wrapper, 'Level 8')).toBe('')
  })

  it('tree_DisablesTheCurrentParentWithItsReason', async () => {
    // AC-4
    const wrapper = await mountDialog()

    expect(target(wrapper, 'Print Products').classes()).toContain('is-blocked')
    expect(reasonOf(wrapper, 'Print Products')).toBe('current parent')
  })

  it('select_BlockedTarget_KeepsMoveDisabled', async () => {
    // AC-4
    // Arrange
    const wrapper = await mountDialog()

    // Act
    await target(wrapper, 'Business Essentials').trigger('click')

    // Assert
    expect(button(wrapper, 'Move here').attributes('disabled')).toBeDefined()
  })

  it('confirm_WithAllowedTarget_MovesTheCategoryThere', async () => {
    // AC-4
    // Arrange
    const moved = { id: 2, name: 'Business', parentId: 4, level: 3 }
    vi.mocked(moveCategory).mockResolvedValue(moved)
    const wrapper = await mountDialog()

    // Act
    await target(wrapper, 'Publishing').trigger('click')
    const destination = wrapper.find('.destination').text()
    await button(wrapper, 'Move here').trigger('click')
    await flushPromises()

    // Assert
    expect(destination).toBe('Destination: Print Products / Publishing')
    expect(moveCategory).toHaveBeenCalledWith(2, { parentId: 4 })
    expect(wrapper.emitted('moved')).toEqual([[moved]])
  })
})
