import type { ReactNode } from 'react'
import { Link, ScrollRestoration } from 'react-router'
import { t } from '../i18n'

interface Props {
  /** Where the app name in the header leads. */
  home: string
  /** Staff pages use the whole width of a computer screen. */
  wide?: boolean
  header?: ReactNode
  children: ReactNode
}

export function Layout({ home, wide = false, header, children }: Props) {
  return (
    <div className={wide ? 'wide' : undefined}>
      <a className="skip-link" href="#content">
        {t.common.skipToContent}
      </a>
      <header className="header">
        <div className="header-content">
          <Link className="header-name" to={home}>
            {t.appName}
          </Link>
          {header}
        </div>
      </header>
      <main id="content" className="main">
        {children}
      </main>
      <ScrollRestoration />
    </div>
  )
}
