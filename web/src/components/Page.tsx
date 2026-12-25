import { useEffect, useRef, type ReactNode } from 'react'
import { useNavigationType } from 'react-router'
import { t } from '../i18n'

/** The title and content of one page. */
export function Page({ title, children }: { title: string; children?: ReactNode }) {
  const heading = useRef<HTMLHeadingElement>(null)
  const navigation = useNavigationType()

  useEffect(() => {
    document.title = `${title} | ${t.appName}`
    // After following a link, screen readers continue from the new title.
    // On the first load the browser starts at the top by itself.
    if (navigation !== 'POP') heading.current?.focus()
  }, [title, navigation])

  return (
    <>
      <h1 ref={heading} tabIndex={-1}>
        {title}
      </h1>
      {children}
    </>
  )
}
