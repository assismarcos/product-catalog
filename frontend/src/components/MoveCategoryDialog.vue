<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue'
import { ElMessage, type TreeInstance, type TreeNodeData } from 'element-plus'
import { moveCategory } from '@/api/categories'
import { ApiError } from '@/api/http'
import type { CategoryNode, CategoryResponse } from '@/api/types'
import { MAX_DEPTH, useCategoryTree, type MoveBlockReason } from '@/composables/useCategoryTree'

const props = defineProps<{
  categories: CategoryNode[]
  category: CategoryNode
  fullscreen?: boolean
}>()

const open = defineModel<boolean>({ required: true })
const emit = defineEmits<{ moved: [category: CategoryResponse] }>()

const REASONS: Record<MoveBlockReason, string> = {
  self: 'this category',
  descendant: 'inside this category',
  'too-deep': `would exceed ${MAX_DEPTH} levels`,
  'current-parent': 'current parent',
}

const { canMove, descendants, path } = useCategoryTree(() => props.categories)

const targets = ref<HTMLElement>()
const treeRef = ref<TreeInstance>()
// undefined = nothing picked yet; null = the top level.
const target = ref<number | null | undefined>(undefined)
const moving = ref(false)

// The client only guides the user (AC-4, AC-5); the server still checks the move.
function reasonFor(parentId: number | null): string {
  const reason = canMove(props.category.id, parentId)
  return reason ? REASONS[reason] : ''
}

const topLevelReason = computed(() => reasonFor(null))
const subcategoryCount = computed(() => descendants(props.category.id).length)
const destination = computed(() => {
  if (target.value === undefined) return '—'
  if (target.value === null) return 'Top level'
  return path(target.value)
    .map((node) => node.name)
    .join(' / ')
})

watch(
  open,
  (isOpen) => {
    if (!isOpen) return
    target.value = undefined
    nextTick(() => treeRef.value?.setCurrentKey(undefined))
  },
  { immediate: true },
)

// The first field is the "Top level" radio, or the tree when the category is already at the top level.
function focusFirstTarget() {
  targets.value?.querySelector<HTMLElement>('input:not(:disabled), [role="treeitem"][tabindex="0"]')?.focus()
}

function pick(node: TreeNodeData) {
  if (!reasonFor(node.id)) target.value = node.id
  // el-tree highlights any clicked row; keep the highlight on the picked target only.
  treeRef.value?.setCurrentKey(target.value ?? undefined)
}

function pickTopLevel() {
  target.value = null
  treeRef.value?.setCurrentKey(undefined)
}

async function confirm() {
  if (target.value === undefined) return
  moving.value = true
  try {
    const moved = await moveCategory(props.category.id, { parentId: target.value })
    ElMessage.success('Category moved')
    emit('moved', moved)
    open.value = false
  } catch (error) {
    if (!(error instanceof ApiError)) throw error
    // category.cycle, category.max_depth_exceeded or a deleted target: the detail says which.
    ElMessage.error(error.message)
  } finally {
    moving.value = false
  }
}
</script>

<template>
  <el-dialog
    v-model="open"
    :title="`Move “${category.name}”`"
    width="560px"
    :fullscreen="fullscreen"
    @opened="focusFirstTarget"
  >
    <p class="caption intro">
      Pick the new parent. The category moves with its
      {{ subcategoryCount === 1 ? '1 subcategory' : `${subcategoryCount} subcategories` }} and their products.
    </p>
    <div ref="targets">
      <el-radio
        :model-value="target === null"
        :value="true"
        :disabled="!!topLevelReason"
        border
        class="top-level"
        @change="pickTopLevel"
      >
        Top level <span v-if="topLevelReason" class="meta">({{ topLevelReason }})</span>
      </el-radio>
      <el-tree
        ref="treeRef"
        class="picker"
        :data="categories"
        node-key="id"
        :props="{ label: 'name' }"
        default-expand-all
        :expand-on-click-node="false"
        highlight-current
        @node-click="pick"
      >
        <template #default="{ data }">
          <span
            class="move-target"
            :class="{ 'is-blocked': reasonFor(data.id) }"
            :aria-disabled="!!reasonFor(data.id)"
          >
            <span class="move-target-name">{{ data.name }}</span>
            <span class="move-target-reason">{{ reasonFor(data.id) }}</span>
          </span>
        </template>
      </el-tree>
    </div>
    <div class="destination">
      Destination: <strong>{{ destination }}</strong>
    </div>
    <template #footer>
      <el-button @click="open = false">Cancel</el-button>
      <el-button type="primary" :disabled="target === undefined" :loading="moving" @click="confirm">
        Move here
      </el-button>
    </template>
  </el-dialog>
</template>

<style scoped>
.intro {
  margin-top: 0;
}

.top-level {
  width: 100%;
  margin: 0 0 var(--space-xs);
}

.picker {
  max-height: 320px;
  overflow: auto;
  padding: var(--space-xxs);
  border: 1px solid var(--hairline);
  border-radius: var(--r-lg);
}

.move-target {
  display: flex;
  flex: 1;
  align-items: center;
  gap: var(--space-xs);
  min-width: 0;
  padding-right: var(--space-xs);
}

.move-target.is-blocked {
  color: var(--steel);
  cursor: not-allowed;
}

.move-target-reason {
  margin-left: auto;
  font-size: 12px;
  color: var(--graphite);
  white-space: nowrap;
}

.destination {
  margin-top: var(--space-sm);
  font-size: 14px;
}
</style>
