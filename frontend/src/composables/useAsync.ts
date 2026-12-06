import { ref, shallowRef } from 'vue'
import { ApiError } from '@/api/http'

export function useAsync() {
  const loading = ref(false)
  const error = shallowRef<ApiError | null>(null)

  // Resolves to undefined when the call fails with an ApiError, which is then in `error`.
  async function run<T>(fn: () => Promise<T>): Promise<T | undefined> {
    loading.value = true
    error.value = null
    try {
      return await fn()
    } catch (e) {
      // Anything other than an ApiError is a bug, so it is not swallowed.
      if (!(e instanceof ApiError)) throw e
      error.value = e
      return undefined
    } finally {
      loading.value = false
    }
  }

  return { loading, error, run }
}
