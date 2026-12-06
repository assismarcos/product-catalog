import { computed, toValue, type MaybeRefOrGetter } from 'vue'
import type { CategoryNode } from '@/api/types'

// Mirrors the backend CategoryTree.MaxDepth (ADR-0004). The client only guides the user; the server decides.
export const MAX_DEPTH = 10

export type MoveBlockReason = 'self' | 'descendant' | 'too-deep' | 'current-parent'

export function useCategoryTree(categories: MaybeRefOrGetter<CategoryNode[]>) {
  const roots = computed(() => toValue(categories))

  const byId = computed(() => {
    const index = new Map<number, CategoryNode>()
    const visit = (node: CategoryNode) => {
      index.set(node.id, node)
      node.children.forEach(visit)
    }
    roots.value.forEach(visit)
    return index
  })

  function path(id: number): CategoryNode[] {
    const nodes: CategoryNode[] = []
    let node = byId.value.get(id)
    while (node) {
      nodes.unshift(node)
      node = node.parentId === null ? undefined : byId.value.get(node.parentId)
    }
    return nodes
  }

  // A top-level category is level 1 (DD-01 §5).
  function level(id: number): number {
    return path(id).length
  }

  function height(id: number): number {
    const heightOf = (node: CategoryNode): number => 1 + Math.max(0, ...node.children.map(heightOf))
    const node = byId.value.get(id)
    return node ? heightOf(node) : 0
  }

  function descendants(id: number): number[] {
    const collect = (node: CategoryNode): number[] => node.children.flatMap((child) => [child.id, ...collect(child)])
    const node = byId.value.get(id)
    return node ? collect(node) : []
  }

  // DD-01 §5: level(newParent) + height(subtree) <= MAX_DEPTH; at the top level the subtree height alone counts.
  function canMove(id: number, parentId: number | null): MoveBlockReason | null {
    if (parentId === id) return 'self'
    if (parentId !== null && descendants(id).includes(parentId)) return 'descendant'
    const parentLevel = parentId === null ? 0 : level(parentId)
    if (parentLevel + height(id) > MAX_DEPTH) return 'too-deep'
    // The server accepts this as a no-op; the Move dialog disables it because nothing would change.
    if (byId.value.get(id)?.parentId === parentId) return 'current-parent'
    return null
  }

  return { roots, byId, level, height, descendants, path, canMove }
}
