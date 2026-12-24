# Design decisions

Each entry gives the choice, the alternatives and the reason.

## 1. One address for the API and the front end

- **Choice:** in production the API will serve the built front end. In development, Vite forwards API calls.
- **Alternatives:** host the front end separately and allow cross-origin requests.
- **Reason:** the browser sees one site, so login cookies stay simple and there is one app to host.

## 2. The health check tests the database

- **Choice:** `/health` returns 200 only if the API can connect to PostgreSQL, otherwise 503.
- **Alternatives:** report only that the API process is running.
- **Reason:** the app cannot do anything useful without its database. The response says only "Healthy" or "Unhealthy", so it reveals no details publicly.

## 3. Integration tests use a real PostgreSQL container

- **Choice:** Testcontainers starts a temporary PostgreSQL for the tests, with the same major version as local development.
- **Alternatives:** EF Core's in-memory provider, SQLite, or a shared test database.
- **Reason:** other databases behave differently from PostgreSQL, and a shared one lets old data affect results.

## 4. PostgreSQL 18

- **Choice:** version 18.
- **Alternatives:** version 19, which has only its first release.
- **Reason:** 18 has had several fix releases and is supported until November 2030.

## 5. The database enforces the most important data rules

- **Choice:** PostgreSQL itself rejects an internal note written by a customer, a staff message without an author, and a closing time that doesn't match the status.
- **Alternatives:** check these rules only in the API code.
- **Reason:** a mistake in the code then causes an error instead of storing wrong data. The rules for changing status stay in the API, because they depend on the previous status.

## 6. Only the hash of a private link is stored

- **Choice:** store a SHA-256 hash of the customer's link token.
- **Alternatives:** store the token itself, or use a slow password hash.
- **Reason:** someone who sees the database cannot open customers' tickets. Tokens will be long and random, so they cannot be guessed and a slow hash adds nothing. The cost is that a lost link cannot be recovered, only replaced.

## 7. `UnansweredSince` is stored on the ticket

- **Choice:** save when the customer began waiting, and clear it when staff reply.
- **Alternatives:** work it out from the messages each time the list is shown.
- **Reason:** "oldest unanswered first" becomes a simple sort on an indexed column. The cost is that every new message must keep it correct.

## 8. The second of two conflicting edits fails

- **Choice:** use PostgreSQL's built-in row version (`xmin`) to detect that a ticket changed since it was loaded.
- **Alternatives:** let the last save win, or lock the ticket while someone edits it.
- **Reason:** no agent silently overwrites another's change, and no one is blocked by a forgotten lock.

## 9. Role is a column on the user

- **Choice:** one `Role` column, with ASP.NET Core Identity's separate role tables left out.
- **Alternatives:** Identity's role tables.
- **Reason:** each user has exactly one of two fixed roles.

## 10. Migrations are a separate step

- **Choice:** the app never changes the database structure when it starts. Only the local seed command applies migrations by itself.
- **Alternatives:** apply migrations at every start.
- **Reason:** in production, a backup and a review must come before a change to the tables.

## 11. Status rules live in one plain class

- **Choice:** `StatusRules` has no database or web code. Any code that changes a status must ask it first.
- **Alternatives:** check the rules inside each endpoint, use a state machine library, or use a database trigger.
- **Reason:** the rules can be read in one place and tested in milliseconds. There are only seven allowed changes, so a library would add more than it saves.
- **Detail:** changing a status to itself is not a change, so it is refused and never recorded in the history.
