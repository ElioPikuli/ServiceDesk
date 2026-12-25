import { useCallback, useEffect, useRef, useState } from 'react'
import { api } from '../api/client'

/**
 * Loads something from the API, and again whenever the user returns to the tab.
 * While a new address loads, the previous answer stays available.
 */
export function useApi<T>(url: string) {
  const [state, setState] = useState<{ url: string; data: T | null; error: unknown }>({ url, data: null, error: null })
  /** Counts the answers shown, so a slow older answer never replaces a newer one. */
  const shown = useRef(0)

  /** Shows data that arrived in another way, such as the answer to a change. */
  const replace = useCallback(
    (data: T) => {
      shown.current += 1
      setState({ url, data, error: null })
    },
    [url],
  )

  const reload = useCallback(
    (signal?: AbortSignal) => {
      const before = shown.current
      return api.get<T>(url, signal).then(
        (data) => {
          if (!signal?.aborted && shown.current === before) replace(data)
        },
        (error: unknown) => {
          if (!signal?.aborted) setState((current) => ({ ...current, url, error }))
        },
      )
    },
    [url, replace],
  )

  useEffect(() => {
    const controller = new AbortController()
    void reload(controller.signal)

    const refresh = () => {
      if (document.visibilityState === 'visible') void reload(controller.signal)
    }
    document.addEventListener('visibilitychange', refresh)
    return () => {
      controller.abort()
      document.removeEventListener('visibilitychange', refresh)
    }
  }, [reload])

  return {
    data: state.data,
    error: state.error,
    /** True while the shown data belongs to a previous address. */
    outdated: state.url !== url,
    reload: useCallback(() => reload(), [reload]),
    replace,
  }
}
