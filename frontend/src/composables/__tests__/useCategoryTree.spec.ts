import { describe, expect, it } from 'vitest'
import { ref } from 'vue'
import type { CategoryNode } from '@/api/types'
import { MAX_DEPTH, useCategoryTree } from '@/composables/useCategoryTree'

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

// A single branch of `length` nodes with ids firstId, firstId + 1, ...
function chain(firstId: number, length: number): CategoryNode {
  const node = category(firstId, `Level ${firstId}`)
  if (length > 1) node.children.push(chain(firstId + 1, length - 1))
  return node
}

function catalog(): CategoryNode[] {
  return tree([
    category(1, 'Print Products', [
      category(2, 'Business', [category(3, 'Business Essentials'), category(4, 'Marketing Materials')]),
      category(5, 'Publishing', [category(6, 'Stationery')]),
    ]),
    category(7, 'Signage'),
  ])
}

// Levels 1 to 9 (ids 101..109) plus a top-level category with one child, so its height is 2.
function deepCatalog(): CategoryNode[] {
  return tree([chain(101, 9), category(200, 'Mover', [category(201, 'Mover Child')])])
}

describe('useCategoryTree', () => {
  it('MaxDepth_MirrorsBackendCategoryTree_IsTen', () => {
    // AC-5
    expect(MAX_DEPTH).toBe(10)
  })

  it('roots_ReturnsTopLevelCategories', () => {
    const { roots } = useCategoryTree(catalog())

    expect(roots.value.map((c) => c.id)).toEqual([1, 7])
  })

  it('byId_IndexesEveryNodeOfTheTree', () => {
    const { byId } = useCategoryTree(catalog())

    expect(byId.value.size).toBe(7)
    expect(byId.value.get(4)?.name).toBe('Marketing Materials')
  })

  it('descendants_OfNode_ReturnsWholeSubtreeWithoutTheNode', () => {
    // AC-10
    const { descendants } = useCategoryTree(catalog())

    expect(descendants(1)).toEqual([2, 3, 4, 5, 6])
  })

  it('descendants_OfLeaf_ReturnsEmpty', () => {
    // AC-10
    const { descendants } = useCategoryTree(catalog())

    expect(descendants(3)).toEqual([])
  })

  it('level_OfTopLevelCategory_IsOne', () => {
    // AC-5
    const { level } = useCategoryTree(catalog())

    expect(level(1)).toBe(1)
    expect(level(7)).toBe(1)
  })

  it('level_OfNestedCategory_CountsItsAncestors', () => {
    // AC-5
    const { level } = useCategoryTree(deepCatalog())

    expect(level(103)).toBe(3)
    expect(level(109)).toBe(9)
  })

  it('height_OfLeaf_IsOne', () => {
    // AC-5
    const { height } = useCategoryTree(catalog())

    expect(height(7)).toBe(1)
  })

  it('height_OfNode_CountsItsDeepestChain', () => {
    // AC-5
    const { height } = useCategoryTree(catalog())

    expect(height(1)).toBe(3)
    expect(height(5)).toBe(2)
  })

  it('path_ReturnsCategoriesFromTopLevelDownToTheNode', () => {
    // AC-11
    const { path } = useCategoryTree(catalog())

    expect(path(3).map((c) => c.name)).toEqual(['Print Products', 'Business', 'Business Essentials'])
  })

  it('canMove_WhenDeepestNodeEndsAtLevel10_ReturnsNull', () => {
    // AC-5: parent at level 8 + subtree height 2 = level 10
    const { canMove } = useCategoryTree(deepCatalog())

    expect(canMove(200, 108)).toBeNull()
  })

  it('canMove_WhenSubtreeWouldReachLevel11_ReturnsTooDeep', () => {
    // AC-5: parent at level 9 + subtree height 2 = level 11
    const { canMove } = useCategoryTree(deepCatalog())

    expect(canMove(200, 109)).toBe('too-deep')
  })

  it('canMove_UnderItself_ReturnsSelf', () => {
    // AC-4
    const { canMove } = useCategoryTree(catalog())

    expect(canMove(2, 2)).toBe('self')
  })

  it('canMove_UnderOwnDescendant_ReturnsDescendant', () => {
    // AC-4
    const { canMove } = useCategoryTree(catalog())

    expect(canMove(1, 3)).toBe('descendant')
  })

  it('canMove_ToCurrentParent_ReturnsCurrentParent', () => {
    // AC-4
    const { canMove } = useCategoryTree(catalog())

    expect(canMove(3, 2)).toBe('current-parent')
  })

  it('canMove_TopLevelCategoryToTopLevel_ReturnsCurrentParent', () => {
    // AC-4
    const { canMove } = useCategoryTree(catalog())

    expect(canMove(7, null)).toBe('current-parent')
  })

  it('canMove_ToTopLevel_ReturnsNull', () => {
    // AC-4
    const { canMove } = useCategoryTree(catalog())

    expect(canMove(2, null)).toBeNull()
  })

  it('canMove_UnderAnotherBranch_ReturnsNull', () => {
    // AC-4
    const { canMove } = useCategoryTree(catalog())

    expect(canMove(5, 7)).toBeNull()
  })

  it('useCategoryTree_WhenSourceIsReloaded_RecomputesTheTree', () => {
    // AC-9: views reload the tree when the tab becomes visible again
    // Arrange
    const source = ref<CategoryNode[]>(catalog())
    const { roots, level } = useCategoryTree(source)

    // Act
    source.value = deepCatalog()

    // Assert
    expect(roots.value.map((c) => c.id)).toEqual([101, 200])
    expect(level(109)).toBe(9)
  })
})
