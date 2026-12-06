<script setup lang="ts">
import { computed, useTemplateRef, watch } from 'vue'
import type { CheckedInfo, TreeInstance } from 'element-plus'
import type { CategoryNode } from '@/api/types'

const props = defineProps<{ tree: CategoryNode[] }>()
// Only the top-most checked categories: a checked parent stands for its whole subtree (DD-03 §3).
const selectedIds = defineModel<number[]>({ required: true })

const treeRef = useTemplateRef<TreeInstance>('treeRef')
const treeProps = { label: 'name', children: 'children' }

// The top level and its children start open, as in the prototype, so the main groups show without a click.
const expandedIds = computed(() => props.tree.flatMap((root) => [root.id, ...root.children.map((child) => child.id)]))

function onCheck(_node: unknown, { checkedNodes }: CheckedInfo) {
  const checked = checkedNodes as CategoryNode[]
  const checkedIds = new Set(checked.map((node) => node.id))
  selectedIds.value = checked
    .filter((node) => node.parentId === null || !checkedIds.has(node.parentId))
    .map((node) => node.id)
}

// Chip removal and "Clear" change the selection from outside; checking a key checks its subtree again.
watch(selectedIds, (ids) => treeRef.value?.setCheckedKeys(ids), { flush: 'post' })
</script>

<template>
  <!-- default-checked-keys restores the selection when the tree data is reloaded (AC-9). -->
  <el-tree
    ref="treeRef"
    :data="tree"
    node-key="id"
    :props="treeProps"
    show-checkbox
    :default-expanded-keys="expandedIds"
    :default-checked-keys="selectedIds"
    empty-text="No categories yet"
    aria-label="Categories"
    @check="onCheck"
  >
    <template #default="{ data }">
      <span class="tree-node">
        <span class="tree-name">{{ data.name }}</span>
        <span class="tree-count">{{ data.totalProductCount }}</span>
      </span>
    </template>
  </el-tree>
</template>
