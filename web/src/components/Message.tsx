import { formatDateTime } from '../i18n'

interface Props {
  author: string
  /** Decides the colour: what the customer wrote, an answer, or a note only staff can see. */
  kind: 'customer' | 'agent' | 'note'
  /** Shown next to the author, for a note. */
  tag?: string
  body: string
  createdAt: string
}

export function Message({ author, kind, tag, body, createdAt }: Props) {
  return (
    <article className={`message message-${kind}`}>
      <header>
        <strong>
          <bdi>{author}</bdi>
        </strong>{' '}
        {tag && <span className="label label-note">{tag}</span>} <time dateTime={createdAt}>{formatDateTime(createdAt)}</time>
      </header>
      <p className="user-text" dir="auto">
        {body}
      </p>
    </article>
  )
}
