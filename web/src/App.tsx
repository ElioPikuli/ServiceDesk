import { useEffect, useState } from 'react'
import { isHealthy } from './api/health'
import { he } from './i18n/he'

type HealthState = 'checking' | 'ok' | 'down'

// Temporary start page: it proves the browser, API and database are connected.
export default function App() {
  const [health, setHealth] = useState<HealthState>('checking')

  useEffect(() => {
    const controller = new AbortController()
    isHealthy(controller.signal)
      .then((ok) => setHealth(ok ? 'ok' : 'down'))
      .catch(() => {
        if (!controller.signal.aborted) setHealth('down')
      })
    return () => controller.abort()
  }, [])

  return (
    <main>
      <h1>{he.appName}</h1>
      <p>{he.tagline}</p>
      <p role="status" className={`health health-${health}`}>
        {he.health[health]}
      </p>
    </main>
  )
}
