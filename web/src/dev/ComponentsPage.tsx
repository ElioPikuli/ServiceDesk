import { useState } from 'react'
import { ApiError } from '../api/client'
import type { TicketPriority, TicketStatus } from '../api/types'
import { Button } from '../components/Button'
import { Alert, ErrorAlert, Loading } from '../components/Feedback'
import { SelectField, TextAreaField, TextField } from '../components/Field'
import { PriorityLabel, StatusLabel } from '../components/Labels'
import { Page } from '../components/Page'
import { formatDateTime, t } from '../i18n'

/** Shows every shared part in one place. It exists only in development. */
export default function ComponentsPage() {
  const [crash, setCrash] = useState(false)
  if (crash) throw new Error('A test crash.')

  return (
    <Page title="רכיבים משותפים">
      <h2>כפתורים</h2>
      <div className="button-row">
        <Button>שליחה והמתנה ללקוח</Button>
        <Button variant="secondary">שליחה בלבד</Button>
        <Button variant="danger">מחיקה</Button>
        <Button busy>שולח…</Button>
      </div>

      <h2>שדות</h2>
      <TextField label="שם מלא" required defaultValue="נועה כהן" />
      <TextField label="טלפון" type="tel" required hint="כדי שנוכל לחזור אליך" defaultValue="050-0000000" />
      <TextField label="אימייל" type="email" required defaultValue="noa@" error="כתובת האימייל לא תקינה" />
      <SelectField label="נושא" required>
        <option>תיקון</option>
        <option>החזרה</option>
      </SelectField>
      <TextAreaField label="הערות" />

      <h2>סטטוס ועדיפות</h2>
      <div className="button-row">
        {(Object.keys(t.status) as TicketStatus[]).map((status) => (
          <StatusLabel key={status} status={status} />
        ))}
      </div>
      <div className="button-row">
        {(Object.keys(t.priority) as TicketPriority[]).map((priority) => (
          <PriorityLabel key={priority} priority={priority} />
        ))}
      </div>

      <h2>הודעות</h2>
      <Alert kind="success">הפנייה נשלחה.</Alert>
      <Alert kind="info">הפנייה סגורה, ולכן אי אפשר להגיב.</Alert>
      <ErrorAlert error={new ApiError(0)} onRetry={() => {}} />
      <ErrorAlert error={new ApiError(429, [], 540)} />
      <Loading />
      <p>תאריך ושעה: {formatDateTime('2026-12-24T16:05:00Z')}</p>
      <div className="button-row">
        <Button variant="secondary" onClick={() => setCrash(true)}>
          הדמיית תקלה
        </Button>
      </div>
    </Page>
  )
}
