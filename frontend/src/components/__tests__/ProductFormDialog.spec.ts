import { flushPromises, mount, type VueWrapper } from '@vue/test-utils'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '@/api/http'
import { createProduct, getProduct, updateProduct } from '@/api/products'
import type { CategoryNode } from '@/api/types'
import ProductFormDialog from '@/components/ProductFormDialog.vue'

vi.mock('@/api/products', () => ({
  createProduct: vi.fn<typeof createProduct>(),
  updateProduct: vi.fn<typeof updateProduct>(),
  getProduct: vi.fn<typeof getProduct>(),
}))

const categories: CategoryNode[] = [
  { id: 3, name: 'Business Essentials', parentId: null, level: 1, productCount: 0, totalProductCount: 0, children: [] },
]

// el-dialog renders its content on the tick after it opens.
async function mountDialog() {
  const wrapper = mount(ProductFormDialog, { props: { modelValue: true, categories, categoryId: 3 } })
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

function valueOf(wrapper: VueWrapper, label: string) {
  return (field(wrapper, label).find('input').element as HTMLInputElement).value
}

async function typeNumber(wrapper: VueWrapper, label: string, value: string) {
  const input = field(wrapper, label).find('input')
  await input.setValue(value)
  await input.trigger('change')
}

function button(wrapper: VueWrapper, text: string) {
  const found = wrapper.findAll('button').find((b) => b.text() === text)
  if (!found) throw new Error(`No button "${text}"`)
  return found
}

beforeEach(() => {
  vi.resetAllMocks()
})

describe('ProductFormDialog', () => {
  it('name_WhileCodeIsNotEdited_FillsCodeFromName', async () => {
    // AC-7
    const wrapper = await mountDialog()

    await field(wrapper, 'Name').find('input').setValue('Door Hangers & Tags')

    expect(valueOf(wrapper, 'Product code')).toBe('door-hangers-tags')
  })

  it('name_AfterCodeWasEdited_KeepsTheEditedCode', async () => {
    // AC-7
    // Arrange
    const wrapper = await mountDialog()
    await field(wrapper, 'Name').find('input').setValue('Door Hangers')

    // Act
    await field(wrapper, 'Product code').find('input').setValue('hangers')
    await field(wrapper, 'Name').find('input').setValue('Door Hangers XL')

    // Assert
    expect(valueOf(wrapper, 'Product code')).toBe('hangers')
  })

  it('save_WhenPriceToIsBelowPriceFrom_ShowsErrorAndDoesNotSave', async () => {
    // AC-7
    // Arrange
    const wrapper = await mountDialog()
    await field(wrapper, 'Name').find('input').setValue('Door Hangers')
    await typeNumber(wrapper, 'Price from ($)', '100')
    await typeNumber(wrapper, 'Price to ($)', '50')

    // Act
    await button(wrapper, 'Create').trigger('click')
    await flushPromises()

    // Assert
    expect(await errorOf(wrapper, 'Price to ($)')).toBe('Must be greater than or equal to Price from.')
    expect(createProduct).not.toHaveBeenCalled()
  })

  it('save_WhenServerReportsSlugTaken_ShowsErrorUnderCodeField', async () => {
    // AC-7
    // Arrange
    const detail = "The code 'business-cards' is already used."
    vi.mocked(createProduct).mockRejectedValue(new ApiError(409, { code: 'product.slug_taken', detail }))
    const wrapper = await mountDialog()
    await field(wrapper, 'Name').find('input').setValue('Business Cards')
    await typeNumber(wrapper, 'Price from ($)', '15')
    await typeNumber(wrapper, 'Price to ($)', '100')

    // Act
    await button(wrapper, 'Create').trigger('click')
    await flushPromises()

    // Assert
    expect(createProduct).toHaveBeenCalledWith({
      slug: 'business-cards',
      name: 'Business Cards',
      description: null,
      priceMin: 15,
      priceMax: 100,
      imageUrl: null,
      categoryId: 3,
    })
    expect(await errorOf(wrapper, 'Product code')).toBe(detail)
    expect(wrapper.emitted('saved')).toBeUndefined()
  })
})
