import { flushPromises, mount, type VueWrapper } from '@vue/test-utils'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createCategory, renameCategory } from '@/api/categories'
import { ApiError } from '@/api/http'
import type { CategoryNode } from '@/api/types'
import CategoryFormDialog from '@/components/CategoryFormDialog.vue'

vi.mock('@/api/categories', () => ({
  createCategory: vi.fn<typeof createCategory>(),
  renameCategory: vi.fn<typeof renameCategory>(),
}))

const business: CategoryNode = {
  id: 2,
  name: 'Business',
  parentId: 1,
  level: 2,
  productCount: 0,
  totalProductCount: 0,
  children: [],
}

const categories: CategoryNode[] = [
  { id: 1, name: 'Print Products', parentId: null, level: 1, productCount: 0, totalProductCount: 0, children: [business] },
]

// el-dialog renders its content on the tick after it opens.
async function mountDialog(props: { parentId?: number | null; category?: CategoryNode }) {
  const wrapper = mount(CategoryFormDialog, { props: { modelValue: true, categories, ...props } })
  await flushPromises()
  return wrapper
}

function field(wrapper: VueWrapper, label: string) {
  const item = wrapper.findAll('.el-form-item').find((i) => i.find('.el-form-item__label').text() === label)
  if (!item) throw new Error(`No field labelled "${label}"`)
  return item
}

// el-form-item shows its message after a short debounce, so the check is retried until it appears.
function errorOf(wrapper: VueWrapper, label: string) {
  return vi.waitFor(() => field(wrapper, label).find('.el-form-item__error').text())
}

function button(wrapper: VueWrapper, text: string) {
  const found = wrapper.findAll('button').find((b) => b.text() === text)
  if (!found) throw new Error(`No button "${text}"`)
  return found
}

beforeEach(() => {
  vi.resetAllMocks()
})

describe('CategoryFormDialog', () => {
  it('save_WhenServerReportsNameTaken_ShowsErrorUnderNameField', async () => {
    // AC-2
    // Arrange
    const detail = "A category named 'business' already exists."
    vi.mocked(createCategory).mockRejectedValue(new ApiError(409, { code: 'category.name_taken', detail }))
    const wrapper = await mountDialog({ parentId: 1 })

    // Act
    await field(wrapper, 'Name').find('input').setValue('business')
    await button(wrapper, 'Create').trigger('click')
    await flushPromises()

    // Assert
    expect(createCategory).toHaveBeenCalledWith({ name: 'business', parentId: 1 })
    expect(await errorOf(wrapper, 'Name')).toBe(detail)
    expect(wrapper.emitted('saved')).toBeUndefined()
  })

  it('save_WhenRenameIsAccepted_SendsTrimmedNameAndEmitsSaved', async () => {
    // AC-3
    // Arrange
    const renamed = { id: 2, name: 'Business & Office', parentId: 1, level: 2 }
    vi.mocked(renameCategory).mockResolvedValue(renamed)
    const wrapper = await mountDialog({ category: business })

    // Act
    await field(wrapper, 'Name').find('input').setValue('  Business & Office ')
    await button(wrapper, 'Save').trigger('click')
    await flushPromises()

    // Assert
    expect(renameCategory).toHaveBeenCalledWith(2, { name: 'Business & Office' })
    expect(wrapper.emitted('saved')).toEqual([[renamed]])
    expect(wrapper.emitted('update:modelValue')).toEqual([[false]])
  })
})
