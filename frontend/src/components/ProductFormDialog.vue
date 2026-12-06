<script setup lang="ts">
import { computed, nextTick, reactive, ref, watch } from 'vue'
import { ElMessage, vLoading, type FormInstance, type FormRules, type InputInstance } from 'element-plus'
import { ApiError } from '@/api/http'
import { createProduct, getProduct, updateProduct } from '@/api/products'
import type { CategoryNode, ProductDetail, ProductRequest } from '@/api/types'

// Edits the product `productId` when given; otherwise creates a product in `categoryId`.
const props = defineProps<{
  categories: CategoryNode[]
  productId?: number | null
  categoryId?: number | null
  fullscreen?: boolean
}>()

const open = defineModel<boolean>({ required: true })
const emit = defineEmits<{ saved: [product: ProductDetail] }>()

// Limits and patterns from ProductRequest (DD-02 §3); the server checks them again.
const SLUG_MAX_LENGTH = 100
const NAME_MAX_LENGTH = 150
const DESCRIPTION_MAX_LENGTH = 2000
const PRICE_MAX = 999_999.99
const SLUG_PATTERN = /^[a-z0-9]+(-[a-z0-9]+)*$/
const HTTP_URL_PATTERN = /^https?:\/\/\S+$/i

interface ProductForm {
  name: string
  slug: string
  categoryId: number | undefined
  priceMin: number | undefined
  priceMax: number | undefined
  imageUrl: string
  description: string
}

type Field = keyof ProductForm

// Same names as the JSON fields, so server validation errors map onto them directly.
const FIELDS: Field[] = ['name', 'slug', 'categoryId', 'priceMin', 'priceMax', 'imageUrl', 'description']

const formRef = ref<FormInstance>()
const nameInput = ref<InputInstance>()
const form = reactive<ProductForm>(emptyForm())
const serverErrors = reactive<Record<Field, string>>(noErrors())
const slugEdited = ref(false)
const previewUrl = ref('')
const loading = ref(false)
const saving = ref(false)

const isEdit = computed(() => props.productId != null)

const rules: FormRules<ProductForm> = {
  name: [{ required: true, whitespace: true, message: 'Name is required.', trigger: 'blur' }],
  slug: [
    { required: true, message: 'Code is required.', trigger: 'blur' },
    { pattern: SLUG_PATTERN, message: 'Lowercase letters, digits and hyphens only.', trigger: 'blur' },
  ],
  categoryId: [{ required: true, message: 'Pick a category.', trigger: 'change' }],
  priceMin: [{ required: true, type: 'number', message: 'Price from is required.', trigger: ['blur', 'change'] }],
  priceMax: [
    { required: true, type: 'number', message: 'Price to is required.', trigger: ['blur', 'change'] },
    { validator: priceMaxNotBelowMin, trigger: ['blur', 'change'] },
  ],
  imageUrl: [{ pattern: HTTP_URL_PATTERN, message: 'Must be a full http(s) URL.', trigger: 'blur' }],
}

function emptyForm(): ProductForm {
  return {
    name: '',
    slug: '',
    categoryId: props.categoryId ?? undefined,
    priceMin: undefined,
    priceMax: undefined,
    imageUrl: '',
    description: '',
  }
}

function noErrors(): Record<Field, string> {
  return { name: '', slug: '', categoryId: '', priceMin: '', priceMax: '', imageUrl: '', description: '' }
}

function priceMaxNotBelowMin(_rule: unknown, value: number | undefined, callback: (error?: Error) => void) {
  if (value != null && form.priceMin != null && value < form.priceMin) {
    callback(new Error('Must be greater than or equal to Price from.'))
  } else {
    callback()
  }
}

function slugify(text: string): string {
  return text
    .normalize('NFD')
    .replace(/\p{M}/gu, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .slice(0, SLUG_MAX_LENGTH)
    .replace(/^-+|-+$/g, '')
}

watch(
  open,
  (isOpen) => {
    if (!isOpen) return
    reset()
    if (props.productId != null) loadProduct(props.productId)
  },
  { immediate: true },
)

for (const field of FIELDS) {
  watch(
    () => form[field],
    () => {
      serverErrors[field] = ''
    },
  )
}

function reset() {
  Object.assign(form, emptyForm())
  Object.assign(serverErrors, noErrors())
  slugEdited.value = false
  previewUrl.value = ''
  nextTick(() => formRef.value?.clearValidate())
}

async function loadProduct(id: number) {
  loading.value = true
  try {
    const product = await getProduct(id)
    // The dialog may have been closed or reopened for another product meanwhile.
    if (!open.value || props.productId !== id) return
    Object.assign(form, {
      name: product.name,
      slug: product.slug,
      categoryId: product.categoryId,
      priceMin: product.priceMin,
      priceMax: product.priceMax,
      imageUrl: product.imageUrl ?? '',
      description: product.description ?? '',
    })
    // An existing product keeps its code unless Bob edits it.
    slugEdited.value = true
    updatePreview()
  } catch (error) {
    if (!(error instanceof ApiError)) throw error
    ElMessage.error(error.message)
    open.value = false
  } finally {
    loading.value = false
  }
}

function onNameInput(name: string) {
  if (!slugEdited.value) form.slug = slugify(name)
}

function updatePreview() {
  const url = form.imageUrl.trim()
  previewUrl.value = HTTP_URL_PATTERN.test(url) ? url : ''
}

function toRequest(): ProductRequest {
  // Called after validation, so the category and both prices are set.
  return {
    slug: form.slug,
    name: form.name.trim(),
    description: form.description.trim() || null,
    priceMin: form.priceMin as number,
    priceMax: form.priceMax as number,
    imageUrl: form.imageUrl.trim() || null,
    categoryId: form.categoryId as number,
  }
}

async function save() {
  Object.assign(serverErrors, noErrors())
  const valid = await formRef.value?.validate().catch(() => false)
  if (!valid) return

  saving.value = true
  try {
    const request = toRequest()
    const saved =
      props.productId != null ? await updateProduct(props.productId, request) : await createProduct(request)
    ElMessage.success(isEdit.value ? 'Product saved' : 'Product created')
    emit('saved', saved)
    open.value = false
  } catch (error) {
    if (!(error instanceof ApiError)) throw error
    showServerError(error)
  } finally {
    saving.value = false
  }
}

const FIELD_BY_CODE: Partial<Record<string, Field>> = {
  'product.slug_taken': 'slug',
  'category.not_found': 'categoryId',
}

// DD-03 §3: an error about a field goes under it; anything else is a message.
function showServerError(error: ApiError) {
  const codeField = FIELD_BY_CODE[error.code]
  if (codeField) {
    serverErrors[codeField] = error.message
    return
  }

  let shown = false
  for (const field of FIELDS) {
    const message = error.errors[field]?.[0]
    if (message) {
      serverErrors[field] = message
      shown = true
    }
  }
  if (!shown) ElMessage.error(error.message)
}
</script>

<template>
  <el-dialog
    v-model="open"
    :title="isEdit ? 'Edit product' : 'New product'"
    width="600px"
    top="5vh"
    :fullscreen="fullscreen"
    @opened="nameInput?.focus()"
  >
    <el-image v-if="previewUrl" class="preview" :src="previewUrl" fit="cover" alt="">
      <template #error>
        <div class="preview-error meta">The image could not be loaded.</div>
      </template>
    </el-image>
    <el-form
      ref="formRef"
      v-loading="loading"
      :model="form"
      :rules="rules"
      label-position="top"
      @submit.prevent="save"
    >
      <el-form-item label="Name" prop="name" :error="serverErrors.name">
        <el-input ref="nameInput" v-model="form.name" :maxlength="NAME_MAX_LENGTH" @input="onNameInput" />
      </el-form-item>
      <el-form-item label="Product code" prop="slug" :error="serverErrors.slug">
        <el-input v-model="form.slug" :maxlength="SLUG_MAX_LENGTH" @input="slugEdited = true" />
        <div class="meta">Unique, URL-friendly. Filled from the name.</div>
      </el-form-item>
      <el-form-item label="Category" prop="categoryId" :error="serverErrors.categoryId">
        <el-tree-select
          v-model="form.categoryId"
          class="full-width"
          :data="categories"
          node-key="id"
          :props="{ label: 'name' }"
          check-strictly
          default-expand-all
          filterable
          :render-after-expand="false"
        />
      </el-form-item>
      <el-row :gutter="16">
        <el-col :xs="24" :sm="12">
          <el-form-item label="Price from ($)" prop="priceMin" :error="serverErrors.priceMin">
            <el-input-number
              v-model="form.priceMin"
              class="full-width"
              :min="0"
              :max="PRICE_MAX"
              :precision="2"
              controls-position="right"
            />
          </el-form-item>
        </el-col>
        <el-col :xs="24" :sm="12">
          <el-form-item label="Price to ($)" prop="priceMax" :error="serverErrors.priceMax">
            <el-input-number
              v-model="form.priceMax"
              class="full-width"
              :min="0"
              :max="PRICE_MAX"
              :precision="2"
              controls-position="right"
            />
          </el-form-item>
        </el-col>
      </el-row>
      <el-form-item label="Image URL" prop="imageUrl" :error="serverErrors.imageUrl">
        <el-input v-model="form.imageUrl" type="url" placeholder="https://" @change="updatePreview" />
      </el-form-item>
      <el-form-item label="Description" prop="description" :error="serverErrors.description">
        <el-input
          v-model="form.description"
          type="textarea"
          :rows="3"
          :maxlength="DESCRIPTION_MAX_LENGTH"
          show-word-limit
        />
      </el-form-item>
    </el-form>
    <template #footer>
      <el-button @click="open = false">Cancel</el-button>
      <el-button type="primary" :loading="saving" :disabled="loading" @click="save">
        {{ isEdit ? 'Save' : 'Create' }}
      </el-button>
    </template>
  </el-dialog>
</template>

<style scoped>
.preview {
  display: block;
  width: 100%;
  aspect-ratio: 3 / 2;
  margin-bottom: var(--space-md);
  border-radius: var(--r-xl);
  background: var(--cloud);
}

.preview-error {
  display: flex;
  align-items: center;
  justify-content: center;
  height: 100%;
}

.full-width {
  width: 100%;
}
</style>
