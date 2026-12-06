<script setup lang="ts">
import { computed, nextTick, reactive, ref, watch } from 'vue'
import { ElMessage, type FormInstance, type FormRules, type InputInstance } from 'element-plus'
import { createCategory, renameCategory } from '@/api/categories'
import { ApiError } from '@/api/http'
import type { CategoryNode, CategoryResponse } from '@/api/types'
import { MAX_DEPTH, useCategoryTree } from '@/composables/useCategoryTree'

// Renames `category` when given; otherwise creates a category under `parentId` (null = top level).
const props = defineProps<{
  categories: CategoryNode[]
  category?: CategoryNode | null
  parentId?: number | null
  fullscreen?: boolean
}>()

const open = defineModel<boolean>({ required: true })
const emit = defineEmits<{ saved: [category: CategoryResponse] }>()

const NAME_MAX_LENGTH = 100

const { path } = useCategoryTree(() => props.categories)

const formRef = ref<FormInstance>()
const nameInput = ref<InputInstance>()
const form = reactive({ name: '' })
const serverError = ref('')
const saving = ref(false)

const rules: FormRules = {
  name: [{ required: true, whitespace: true, message: 'Name is required.', trigger: 'blur' }],
}

const parentPath = computed(() => (props.parentId == null ? [] : path(props.parentId)))
const parentLabel = computed(() => parentPath.value.map((node) => node.name).join(' / ') || 'Top level')

watch(
  open,
  (isOpen) => {
    if (!isOpen) return
    form.name = props.category?.name ?? ''
    serverError.value = ''
    nextTick(() => formRef.value?.clearValidate())
  },
  { immediate: true },
)

watch(
  () => form.name,
  () => {
    serverError.value = ''
  },
)

function send(name: string): Promise<CategoryResponse> {
  return props.category
    ? renameCategory(props.category.id, { name })
    : createCategory({ name, parentId: props.parentId ?? null })
}

async function save() {
  serverError.value = ''
  const valid = await formRef.value?.validate().catch(() => false)
  if (!valid) return

  saving.value = true
  try {
    const saved = await send(form.name.trim())
    ElMessage.success(props.category ? 'Category renamed' : 'Category created')
    emit('saved', saved)
    open.value = false
  } catch (error) {
    if (!(error instanceof ApiError)) throw error
    showServerError(error)
  } finally {
    saving.value = false
  }
}

// DD-03 §3: an error about the name goes under the field; anything else is a message.
function showServerError(error: ApiError) {
  const nameError = error.code === 'category.name_taken' ? error.message : error.errors.name?.[0]
  if (nameError) serverError.value = nameError
  else ElMessage.error(error.message)
}
</script>

<template>
  <el-dialog
    v-model="open"
    :title="category ? 'Rename category' : 'New category'"
    width="520px"
    :fullscreen="fullscreen"
    @opened="nameInput?.focus()"
  >
    <el-alert
      v-if="!category"
      class="parent-info"
      type="info"
      :closable="false"
      :title="`Parent: ${parentLabel} · new level ${parentPath.length + 1} of ${MAX_DEPTH}`"
    />
    <el-form ref="formRef" :model="form" :rules="rules" label-position="top" @submit.prevent="save">
      <el-form-item label="Name" prop="name" :error="serverError">
        <el-input ref="nameInput" v-model="form.name" :maxlength="NAME_MAX_LENGTH" show-word-limit />
        <div class="meta">Must be unique in the whole catalog (case-insensitive).</div>
      </el-form-item>
    </el-form>
    <template #footer>
      <el-button @click="open = false">Cancel</el-button>
      <el-button type="primary" :loading="saving" @click="save">{{ category ? 'Save' : 'Create' }}</el-button>
    </template>
  </el-dialog>
</template>

<style scoped>
.parent-info {
  margin-bottom: var(--space-md);
}
</style>
