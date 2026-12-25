# ServiceDesk

A support ticket system for small businesses. Customers send requests without creating an account, and staff handle them until they are closed. The interface is in Hebrew, right to left, and works on a phone.

> **Status: in development.** All screens of the first version work. It is not online yet.

| Customer: new ticket | Customer: following a ticket |
| --- | --- |
| <img src="docs/images/customer-form.jpg" width="300" alt="The Hebrew form for opening a ticket on a phone"> | <img src="docs/images/customer-ticket.jpg" width="300" alt="A ticket on a phone, with its status, the conversation and a reply box"> |

**Staff: the ticket list, with the longest-waiting customers first**

<img src="docs/images/staff-list.jpg" alt="The ticket list on a computer, with search, filters and labels for status and priority">

**Staff: one ticket, with an internal note in yellow that the customer never sees**

<img src="docs/images/staff-ticket.jpg" alt="A ticket on a computer, with the conversation, an internal note, a reply box and the customer's details">

The screenshots show invented data.

## What it does

- **Customers** open a ticket through a public form and follow it through a private link.
- **Agents** search and filter tickets, reply, write internal notes, assign tickets, and change status and priority.
- **Admins** also manage users and can permanently delete tickets.
- Every change of status, priority or assignee is kept in the ticket's history.
- If a customer writes while an agent is typing, the agent sees the new message before their reply can be sent, and keeps what they typed.

## Run it with one command

You need only Docker:

```bash
docker compose up
```

The first start takes a few minutes, because it downloads and builds everything. When the log says `Now listening on`, open:

- http://localhost:8080 for the customer form
- http://localhost:8080/t/dev-ticket-3 for a sample ticket that waits for its customer
- http://localhost:8080/staff for the staff pages

The database starts with invented tickets and these users, all with the password `local-dev-only`:

| User | Email |
| --- | --- |
| Admin | `admin@example.com` |
| Agents | `dana@example.com`, `yossi@example.com` |
| Disabled agent | `ron@example.com` |

Log in with Chrome, Firefox or Edge if another browser refuses the local address. Press Ctrl+C to stop. After pulling new code, use `docker compose up --build`. To erase the local data and start again, run `docker compose down --volumes`.

This setup is for trying the app on your own computer. Its passwords are public, so it must not be used for real customers.

## Architecture

```mermaid
flowchart LR
    customer["Customer's browser"] -->|"private link token"| api
    staff["Staff browser"] -->|"login cookie + CSRF token"| api
    subgraph image["One Docker image"]
        api["ASP.NET Core API"]
        pages["Built React pages"]
        api --- pages
    end
    api -->|"EF Core"| db[("PostgreSQL")]
```

- **One address:** the API also serves the built pages, so there is one app to host and no cross-site setup.
- **Two separate ways in:** customers use `/api/public`, which returns only what they may see. Staff endpoints need a login by default.
- **Rules in one place:** every change to a ticket goes through the `Ticket` class, which applies the status rules and writes the history. PostgreSQL enforces the most important data rules again.
- **Private by design:** only a hash of each private link is stored, and logs contain no tokens, messages or contact details.

| Part | Built with |
| --- | --- |
| API | C#, ASP.NET Core on .NET 10, Entity Framework Core, ASP.NET Core Identity |
| Database | PostgreSQL 18 |
| Front end | React, TypeScript, Vite, React Router |
| Tests | xUnit, integration tests against a real PostgreSQL container |
| CI | GitHub Actions |

| Folder | Contents |
| --- | --- |
| `src/Api` | The API: `PublicTickets`, `Tickets`, `Users`, `Auth`, `Data` and `Common` |
| `web/src` | The front end: `pages`, `components`, `api`, `session`, and all interface text in `i18n/he.ts` |
| `tests/UnitTests` | Fast tests of the rules, without a database |
| `tests/IntegrationTests` | Tests that run the API against PostgreSQL |
| `docs` | [Design decisions](docs/decisions.md) with their reasons, and [results](docs/results.md) |

## Work on the code

You need the .NET 10 SDK, Node 24 and Docker. This way, changes to the pages show at once.

Start only the database, and prepare it with the sample data:

```bash
docker compose up -d --wait db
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

Open http://localhost:5173. The page http://localhost:5173/dev/components shows all shared parts of the screens. The API is at http://localhost:5080, with its OpenAPI document at `/openapi/v1.json`.

### Run the tests

Docker must be running, because the integration tests start their own PostgreSQL container.

```bash
dotnet test
```

The unit tests alone need no Docker:

```bash
dotnet test tests/UnitTests
```

### Change the database

After changing an entity, create a migration, review it, then apply it to the local database:

```bash
dotnet tool restore
dotnet ef migrations add DescribeTheChange --project src/Api --output-dir Data/Migrations
dotnet ef database update --project src/Api
```

### Manage users from the server

A real database starts without users. After its tables exist, create the first admin:

```bash
dotnet run --project src/Api -- --create-admin EMAIL "FULL NAME"
```

The command prints a temporary password once, and the admin must replace it at the first login. It does nothing if there is already an active admin.

If the only admin forgets their password, this sets a new temporary one and logs them out everywhere:

```bash
dotnet run --project src/Api -- --reset-password EMAIL
```
