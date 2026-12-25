import { useId, type FormEvent } from 'react'
import { Link, useLocation, useSearchParams } from 'react-router'
import type { StaffMember, TicketListItem, TicketListResponse } from '../../api/types'
import { Button } from '../../components/Button'
import { Alert, ErrorAlert, Loading } from '../../components/Feedback'
import { SelectField } from '../../components/Field'
import { PriorityLabel, StatusLabel } from '../../components/Labels'
import { Page } from '../../components/Page'
import { useApi } from '../../hooks/useApi'
import { formatAgo, t } from '../../i18n'
import { ticketPath } from '../../paths'

const nobody = 'none'

/** The filters live in the page's address, so "back" and a saved link show the same list. */
export function TicketListPage() {
  const [params, setParams] = useSearchParams()
  const { data, error, outdated, reload } = useApi<TicketListResponse>(`/api/tickets?${toApiQuery(params)}`)

  function change(name: string, value: string) {
    const next = new URLSearchParams(params)
    if (value) next.set(name, value)
    else next.delete(name)
    // Another filter means another list, which starts at its first page.
    if (name !== 'page') next.delete('page')
    setParams(next)
  }

  return (
    <Page title={t.pages.tickets}>
      <Filters params={params} onChange={change} onClear={() => setParams({})} />
      {error !== null ? (
        <ErrorAlert error={error} onRetry={() => void reload()} />
      ) : !data ? (
        <Loading />
      ) : (
        <div className="results" aria-busy={outdated}>
          <p role="status">{t.ticketList.total(data.total)}</p>
          {data.items.length === 0 ? (
            <Alert kind="info">{t.ticketList.empty}</Alert>
          ) : (
            <ul className="ticket-list">
              {data.items.map((ticket) => (
                <li key={ticket.id}>
                  <TicketRow ticket={ticket} />
                </li>
              ))}
            </ul>
          )}
          <Pages data={data} onChange={(page) => change('page', page > 1 ? String(page) : '')} />
        </div>
      )}
    </Page>
  )
}

function toApiQuery(params: URLSearchParams): string {
  const query = new URLSearchParams(params)
  if (query.get('assigneeId') === nobody) {
    query.delete('assigneeId')
    query.set('unassigned', 'true')
  }
  return query.toString()
}

interface FiltersProps {
  params: URLSearchParams
  onChange: (name: string, value: string) => void
  onClear: () => void
}

function Filters({ params, onChange, onClear }: FiltersProps) {
  const searchId = useId()
  const { data: staff } = useApi<StaffMember[]>('/api/users/assignees')
  const search = params.get('search') ?? ''
  const active = [...params.keys()].some((name) => name !== 'page')

  function handleSearch(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    onChange('search', String(new FormData(event.currentTarget).get('search') ?? '').trim())
  }

  function filter(name: string) {
    return {
      required: true,
      value: params.get(name) ?? '',
      onChange: (event: { target: { value: string } }) => onChange(name, event.target.value),
    }
  }

  return (
    <div className="filters">
      <form role="search" className="search" onSubmit={handleSearch}>
        <div className="field">
          <label htmlFor={searchId}>{t.ticketList.search}</label>
          {/* The key refills the box when "back" changes the search. */}
          <input key={search} id={searchId} name="search" type="search" dir="auto" defaultValue={search} />
        </div>
        <Button type="submit" variant="secondary">
          {t.ticketList.find}
        </Button>
      </form>
      <div className="filter-row">
        <SelectField label={t.ticketList.status} {...filter('status')}>
          <option value="">{t.ticketList.all}</option>
          <Options names={t.status} />
        </SelectField>
        <SelectField label={t.ticketList.priority} {...filter('priority')}>
          <option value="">{t.ticketList.all}</option>
          <Options names={t.priority} />
        </SelectField>
        <SelectField label={t.ticketList.category} {...filter('category')}>
          <option value="">{t.ticketList.all}</option>
          <Options names={t.category} />
        </SelectField>
        <SelectField label={t.ticketList.assignee} {...filter('assigneeId')}>
          <option value="">{t.ticketList.all}</option>
          <option value={nobody}>{t.ticketList.nobody}</option>
          {staff?.map((member) => (
            <option key={member.id} value={member.id}>
              {member.name}
            </option>
          ))}
        </SelectField>
      </div>
      {active && (
        <div>
          <Button variant="secondary" onClick={onClear}>
            {t.ticketList.clear}
          </Button>
        </div>
      )}
    </div>
  )
}

function Options({ names }: { names: Record<string, string> }) {
  return Object.entries(names).map(([value, name]) => (
    <option key={value} value={value}>
      {name}
    </option>
  ))
}

function TicketRow({ ticket }: { ticket: TicketListItem }) {
  const { search } = useLocation()
  return (
    <article className="ticket-row">
      <div className="ticket-row-main">
        {/* The whole row is clickable, see .ticket-row a::after. */}
        <Link to={ticketPath(ticket.id)} state={{ list: search }}>
          {ticket.number} · <bdi>{ticket.subject}</bdi>
        </Link>
        <p className="muted">
          <bdi>{ticket.customerName}</bdi> · {t.category[ticket.category]}
        </p>
      </div>
      <p className="ticket-row-labels">
        <StatusLabel status={ticket.status} />
        {ticket.priority !== 'Normal' && (
          <>
            {' '}
            <PriorityLabel priority={ticket.priority} />
          </>
        )}
      </p>
      <p>{ticket.assignee ? <bdi>{ticket.assignee.name}</bdi> : <span className="muted">{t.ticketList.nobody}</span>}</p>
      <p className={ticket.unansweredSince ? 'waiting' : 'muted'}>
        {ticket.unansweredSince ? t.ticketList.waiting(formatAgo(ticket.unansweredSince)) : t.ticketList.answered}
      </p>
    </article>
  )
}

function Pages({ data, onChange }: { data: TicketListResponse; onChange: (page: number) => void }) {
  const last = Math.max(1, Math.ceil(data.total / data.pageSize))
  if (last === 1 && data.page === 1) return null

  return (
    <nav className="pages" aria-label={t.ticketList.pages}>
      <Button variant="secondary" disabled={data.page <= 1} onClick={() => onChange(Math.min(data.page - 1, last))}>
        {t.ticketList.previous}
      </Button>
      <span>{t.ticketList.page(data.page, last)}</span>
      <Button variant="secondary" disabled={data.page >= last} onClick={() => onChange(data.page + 1)}>
        {t.ticketList.next}
      </Button>
    </nav>
  )
}
