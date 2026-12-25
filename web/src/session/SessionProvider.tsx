import { useCallback, useEffect, useMemo, useState } from 'react'
import { Outlet } from 'react-router'
import { api, ApiError, setCsrfToken, setLoggedOutHandler } from '../api/client'
import type { StaffSession } from '../api/types'
import { ErrorAlert, Loading } from '../components/Feedback'
import { Layout } from '../components/Layout'
import { paths } from '../paths'
import { SessionContext } from './session'

type State = { status: 'loading' } | { status: 'failed'; error: unknown } | { status: 'ready'; session: StaffSession | null }

/** Finds out who is logged in before any staff page is shown. Customer pages never ask. */
export function SessionProvider() {
  const [state, setState] = useState<State>({ status: 'loading' })
  const [attempt, setAttempt] = useState(1)
  const [choseToLeave, setChoseToLeave] = useState(false)

  const setSession = useCallback((session: StaffSession | null) => {
    setCsrfToken(session?.csrfToken ?? null)
    setState({ status: 'ready', session })
  }, [])

  useEffect(() => {
    // An expired login on any page leads back to the login page.
    setLoggedOutHandler(() => setSession(null))

    const controller = new AbortController()
    api.get<StaffSession>('/api/auth/me', controller.signal).then(setSession, (error: unknown) => {
      if (controller.signal.aborted || isLoggedOut(error)) return
      setState({ status: 'failed', error })
    })

    return () => {
      controller.abort()
      setLoggedOutHandler(() => {})
    }
  }, [attempt, setSession])

  const logIn = useCallback(
    async (email: string, password: string) => {
      const session = await api.post<StaffSession>('/api/auth/login', { email, password })
      setChoseToLeave(false)
      setSession(session)
    },
    [setSession],
  )

  const logOut = useCallback(async () => {
    try {
      await api.post('/api/auth/logout')
    } catch (error) {
      // Already logged out on the server, which is what was asked for.
      if (!isLoggedOut(error)) throw error
    }
    setChoseToLeave(true)
    setSession(null)
  }, [setSession])

  const session = state.status === 'ready' ? state.session : null
  const value = useMemo(
    () => ({ session, choseToLeave, logIn, logOut, update: setSession }),
    [session, choseToLeave, logIn, logOut, setSession],
  )

  if (state.status !== 'ready') {
    return (
      <Layout home={paths.tickets} wide>
        {state.status === 'loading' ? (
          <Loading />
        ) : (
          <ErrorAlert
            error={state.error}
            onRetry={() => {
              setState({ status: 'loading' })
              setAttempt(attempt + 1)
            }}
          />
        )}
      </Layout>
    )
  }

  return (
    <SessionContext value={value}>
      <Outlet />
    </SessionContext>
  )
}

function isLoggedOut(error: unknown): boolean {
  return error instanceof ApiError && error.status === 401
}
