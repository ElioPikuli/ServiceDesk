# ServiceDesk

A support ticket system for small businesses. Customers send requests, and staff handle them until they are closed.

> **Status: early development.** Only the project skeleton exists: an API with a health check, a start page, a database and tests. No ticket features work yet.

## Planned for the first version

- **Customers** open a ticket through a public form, without an account, and follow it through a private link.
- **Agents** log in, reply, write internal notes, assign tickets, and change status and priority.
- **Admins** also manage agent accounts and can permanently delete tickets.
- The interface is in Hebrew, right to left, and works on a phone.

## Planned stack

| Part | Choice |
| --- | --- |
| API | C#, ASP.NET Core on .NET 10, Entity Framework Core |
| Database | PostgreSQL |
| Front end | React, TypeScript, Vite |
| Tests | xUnit, integration tests against a real PostgreSQL container |
| CI | GitHub Actions |

## Run it locally

You need the .NET 10 SDK, Node 24 and Docker.

Start the database and the API:

```bash
docker compose up -d --wait
dotnet run --project src/Api
```

In a second terminal, start the front end:

```bash
cd web
npm ci
npm run dev
```

Open http://localhost:5173. The page shows whether the API and the database are connected. The API itself is at http://localhost:5080, with its OpenAPI document at `/openapi/v1.json`.

## Run the tests

Docker must be running, because the tests start their own PostgreSQL container.

```bash
dotnet test
```

## Project layout

| Folder | Contents |
| --- | --- |
| `src/Api` | ASP.NET Core API |
| `web` | React front end |
| `tests/IntegrationTests` | Tests that run the API against PostgreSQL |
| `docs` | Design decisions |

Screenshots and an architecture overview will be added as the app is built.
