import { useMutation, useQueryClient, type QueryKey } from '@tanstack/react-query'
import { useToast } from '@/components/ui/Toast'

interface Options<TData, TVars> {
  /** Success toast text, or a function of the result. */
  success?: string | ((data: TData, vars: TVars) => string)
  /** Query keys to invalidate after success. */
  invalidate?: QueryKey[]
  onSuccess?: (data: TData, vars: TVars) => void
  /** Suppress the default error toast (when the caller shows its own). */
  silentError?: boolean
  onError?: (error: unknown, vars: TVars) => void
}

/** `useMutation` with the app's conventions: toast on result, invalidate affected queries. */
export function useAppMutation<TVars = void, TData = unknown>(
  fn: (vars: TVars) => Promise<TData>,
  options: Options<TData, TVars> = {},
) {
  const queryClient = useQueryClient()
  const toast = useToast()

  return useMutation<TData, unknown, TVars>({
    mutationFn: fn,
    onSuccess: async (data, vars) => {
      if (options.invalidate) {
        await Promise.all(options.invalidate.map((queryKey) => queryClient.invalidateQueries({ queryKey })))
      }
      if (options.success) {
        toast.success(typeof options.success === 'function' ? options.success(data, vars) : options.success)
      }
      options.onSuccess?.(data, vars)
    },
    onError: (error, vars) => {
      if (!options.silentError) toast.error(error)
      options.onError?.(error, vars)
    },
  })
}
