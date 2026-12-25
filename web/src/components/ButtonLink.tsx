import { Link } from 'react-router'
import type { ReactNode } from 'react'

/** A link that looks like a button, for moving to another page. */
export function ButtonLink({
  to,
  variant = 'primary',
  children,
}: {
  to: string
  variant?: 'primary' | 'secondary'
  children: ReactNode
}) {
  return (
    <Link className={`button button-${variant}`} to={to}>
      {children}
    </Link>
  )
}
