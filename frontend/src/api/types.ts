// Mirrors the JSON records in docs/api.md (camelCase); decimals arrive as numbers, dates as ISO strings.

export interface CategoryNode {
  id: number
  name: string
  parentId: number | null
  level: number
  productCount: number
  totalProductCount: number
  children: CategoryNode[]
}

export interface CategoryResponse {
  id: number
  name: string
  parentId: number | null
  level: number
}

export interface CreateCategoryRequest {
  name: string
  parentId: number | null
}

export interface RenameCategoryRequest {
  name: string
}

export interface MoveCategoryRequest {
  parentId: number | null
}

export interface CategoryRef {
  id: number
  name: string
}

export interface ProductSummary {
  id: number
  slug: string
  name: string
  priceMin: number
  priceMax: number
  imageUrl: string | null
  categoryId: number
  categoryName: string
}

export interface ProductDetail {
  id: number
  slug: string
  name: string
  description: string | null
  priceMin: number
  priceMax: number
  imageUrl: string | null
  categoryId: number
  categoryPath: CategoryRef[]
  createdAt: string
  updatedAt: string
}

export interface ProductRequest {
  slug: string
  name: string
  description: string | null
  priceMin: number
  priceMax: number
  imageUrl: string | null
  categoryId: number
}

export interface MoveProductRequest {
  categoryId: number
}

export interface ProductQuery {
  categoryIds?: number[]
  search?: string
}

export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  instance?: string
  code?: string
  traceId?: string
  errors?: Record<string, string[]>
}
