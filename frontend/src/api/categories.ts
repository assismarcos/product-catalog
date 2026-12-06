import { http } from './http'
import type {
  CategoryNode,
  CategoryResponse,
  CreateCategoryRequest,
  MoveCategoryRequest,
  RenameCategoryRequest,
} from './types'

export function getCategoryTree(): Promise<CategoryNode[]> {
  return http.get<CategoryNode[]>('/categories/tree')
}

export function getCategory(id: number): Promise<CategoryResponse> {
  return http.get<CategoryResponse>(`/categories/${id}`)
}

export function createCategory(request: CreateCategoryRequest): Promise<CategoryResponse> {
  return http.post<CategoryResponse>('/categories', request)
}

export function renameCategory(id: number, request: RenameCategoryRequest): Promise<CategoryResponse> {
  return http.put<CategoryResponse>(`/categories/${id}`, request)
}

export function moveCategory(id: number, request: MoveCategoryRequest): Promise<CategoryResponse> {
  return http.put<CategoryResponse>(`/categories/${id}/parent`, request)
}

export function deleteCategory(id: number): Promise<void> {
  return http.delete(`/categories/${id}`)
}
