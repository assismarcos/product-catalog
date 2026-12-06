import { http } from './http'
import type { MoveProductRequest, ProductDetail, ProductQuery, ProductRequest, ProductSummary } from './types'

export function getProducts(query: ProductQuery = {}): Promise<ProductSummary[]> {
  const params = new URLSearchParams()
  // Repeated keys (categoryIds=3&categoryIds=4) are what ASP.NET Core binds to an int array.
  query.categoryIds?.forEach((id) => params.append('categoryIds', String(id)))
  const search = query.search?.trim()
  if (search) params.append('search', search)

  const queryString = params.toString()
  return http.get<ProductSummary[]>(queryString ? `/products?${queryString}` : '/products')
}

export function getProduct(id: number): Promise<ProductDetail> {
  return http.get<ProductDetail>(`/products/${id}`)
}

export function createProduct(request: ProductRequest): Promise<ProductDetail> {
  return http.post<ProductDetail>('/products', request)
}

export function updateProduct(id: number, request: ProductRequest): Promise<ProductDetail> {
  return http.put<ProductDetail>(`/products/${id}`, request)
}

export function moveProduct(id: number, request: MoveProductRequest): Promise<ProductDetail> {
  return http.put<ProductDetail>(`/products/${id}/category`, request)
}

export function deleteProduct(id: number): Promise<void> {
  return http.delete(`/products/${id}`)
}
