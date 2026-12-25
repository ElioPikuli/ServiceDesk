# ServiceDesk

A support ticket system for small businesses. Customers send requests, and staff handle them until they are closed.

> **Status: early development.** The API is complete for the first version: customers open, view and answer tickets, staff handle them, and admins manage users. The screens are being built: the shared layout and navigation work, and the pages themselves are still placeholders.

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

Run the seed command again after pulling new code: it adds new tables and leaves existing data unchanged. Then start the API:

```bash
dotnet run --project src/Api
```

In a second terminal, start the front end:

```bash
cd web
npm ci
npm run dev
```

Open http://localhost:5173. During development, http://localhost:5173/dev/components shows all shared parts of the screens on one page. The API itself is at http://localhost:5080, with its OpenAPI document at `/openapi/v1.json`.

The sample tickets have fixed link tokens, `dev-ticket-1` to `dev-ticket-8`. With the API running, view one with:

```bash
curl http://localhost:5080/api/public/tickets/dev-ticket-1
```

The sample staff users are `admin@example.com`, `dana@example.com` and `yossi@example.com`, all with the password `local-dev-only`. A fourth, `ron@example.com`, is disabled.

To erase the local database and start again, run `docker compose down --volumes` and repeat the steps above.

## Create the first admin

A real database starts without users. After its tables exist, create the first admin:

```bash
dotnet run --project src/Api -- --create-admin EMAIL "FULL NAME"
```

The command prints a temporary password once, and the admin must replace it at the first login. It does nothing if there is already an active admin.

If the only admin forgets their password, this sets a new temporary one and logs them out everywhere:

```bash
dotnet run --project src/Api -- --reset-password EMAIL
```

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
