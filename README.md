# ServiceDesk

A support ticket system for small businesses. Customers send requests, and staff handle them until they are closed.

> **Status: early development.** The public API works: a customer can open a ticket, view it and reply. There are no screens or staff features yet.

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

Start the database, create the tables and add invented sample data:

```bash
docker compose up -d --wait
dotnet run --project src/Api -- --seed
```

The seed command leaves a database that already has data unchanged. Then start the API:

```bash
dotnet run --project src/Api
```

In a second terminal, start the front end:

```bash
cd web
npm ci
npm run dev
```

Open http://localhost:5173. The page shows whether the API and the database are connected. The API itself is at http://localhost:5080, with its OpenAPI document at `/openapi/v1.json`.

The sample tickets have fixed link tokens, `dev-ticket-1` to `dev-ticket-8`. With the API running, view one with:

```bash
curl http://localhost:5080/api/public/tickets/dev-ticket-1
```

To erase the local database and start again, run `docker compose down --volumes` and repeat the steps above.

## Change the database

After changing an entity, create a migration, review it, then apply it to the local database:

```bash
dotnet tool restore
dotnet ef migrations add DescribeTheChange --project src/Api --output-dir Data/Migrations
dotnet ef database update --project src/Api
```

## Run the tests

Docker must be running, because the integration tests start their own PostgreSQL container.

```bash
dotnet test
```

The unit tests alone need no Docker:

```bash
dotnet test tests/UnitTests
```

## Project layout

| Folder | Contents |
| --- | --- |
| `src/Api` | ASP.NET Core API |
| `web` | React front end |
| `tests/UnitTests` | Fast tests of the rules, without a database |
| `tests/IntegrationTests` | Tests that run the API against PostgreSQL |
| `docs` | Design decisions and results |

Screenshots and an architecture overview will be added as the app is built.
