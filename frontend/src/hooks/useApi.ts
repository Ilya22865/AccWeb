import { useCallback, useEffect, useRef, useState, type DependencyList } from 'react'
import { ApiError } from '@/lib/api'

interface ApiState<T> {
  data: T | null
  error: ApiError | null
  loading: boolean
}

interface InternalState<T> extends ApiState<T> {
  key: string
}

export function useApi<T>(
  loader: (signal: AbortSignal) => Promise<T>,
  deps: DependencyList
): ApiState<T> & { reload: () => void; setData: (value: T | null) => void } {
  const loaderRef = useRef(loader)
  const [version, setVersion] = useState(0)

  // Держим актуальный загрузчик, не читая ref во время рендера.
  useEffect(() => {
    loaderRef.current = loader
  })

  const key = JSON.stringify([...deps, version])
  const [state, setState] = useState<InternalState<T>>({
    data: null,
    error: null,
    loading: true,
    key: '',
  })

  useEffect(() => {
    const controller = new AbortController()
    let active = true

    loaderRef
      .current(controller.signal)
      .then((data) => {
        if (active) setState({ data, error: null, loading: false, key })
      })
      .catch((error: unknown) => {
        if (!active || controller.signal.aborted) return
        const apiError =
          error instanceof ApiError
            ? error
            : new ApiError(0, error instanceof Error ? error.message : 'Неизвестная ошибка')
        setState({ data: null, error: apiError, loading: false, key })
      })

    return () => {
      active = false
      controller.abort()
    }
  }, [key])

  const reload = useCallback(() => setVersion((current) => current + 1), [])
  const setData = useCallback((value: T | null) => {
    setState((current) => ({ ...current, data: value }))
  }, [])

  return {
    data: state.data,
    error: state.error,
    loading: state.key !== key || state.loading,
    reload,
    setData,
  }
}
