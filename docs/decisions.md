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
