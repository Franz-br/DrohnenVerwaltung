# DrohnenVerwaltung

A drone lending system for a school: teachers manage drones and student groups, loan drones with
batteries and propellers to a group, and see which loans are active or already returned.

OpenSpec-Projekt von Franz-Ludwig Broschek und Christoph Fercher.

## Features

- Add drones and student groups, each with a unique name
- Edit drones and student groups, and delete them if they have no loans
- Search drones by name or description and filter them by status
- Loan an available drone with batteries and propellers to a student group
- Log in with a shared password
- Return a loan. The backend sets the return date
- See active loans and the permanent loan history

A drone has at most one active loan. Its status (`Available` or `Loaned`) is derived from that loan and
never stored.

## Tech stack

| Part | Technology |
|---|---|
| Backend | ASP.NET Core 10 Minimal API, Entity Framework Core, SQLite |
| Frontend | Angular 22 with signals, Vitest |
| Specification | OpenSpec |

## Getting started

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Node.js 24](https://nodejs.org) or newer.

Start the backend. In Development it creates the SQLite database by itself:

```bash
Auth__Password=choose-one dotnet run --project backend/DroneInventory.Api --launch-profile http
```

The API does not start without a password. Everyone who uses the system logs in with it.
In PowerShell, set the environment variable `Auth__Password` first, then run the command without the prefix.

Start the frontend in a second terminal:

```bash
cd frontend/drone-inventory-ui
npm ci
npm start
```

Open <http://localhost:4200>. The dev server forwards `/api` to the backend on port 5092.

### With Docker

Docker is enough to run the whole system:

```bash
AUTH_PASSWORD=choose-one docker compose up --build
```

Open <http://localhost:8080>. Set `PORT` to use another port. The database is kept in the volume `drone-data`.

## Configuration

Settings come from `appsettings.json` or from environment variables.

| Environment variable | Default | Purpose |
|---|---|---|
| `Auth__Password` | none, required | Password for the login |
| `ConnectionStrings__DroneInventory` | `Data Source=drone-inventory.db` | SQLite database |
| `Database__MigrateOnStartup` | `true` in Development, otherwise `false` | Apply migrations when the API starts |

## Tests

```bash
dotnet test backend/DroneInventory.slnx
```

```bash
cd frontend/drone-inventory-ui
npm test -- --watch=false
```

## API

| Method and path | Purpose |
|---|---|
| `POST /api/auth/login` | Log in. Sets a session cookie |
| `POST /api/auth/logout` | Log out |
| `GET /api/drones?search=tello&status=Available` | List drones with their status. Both filters are optional |
| `POST /api/drones` | Add a drone |
| `GET /api/drones/{id}` | Read a drone |
| `PUT /api/drones/{id}` | Change name and description |
| `DELETE /api/drones/{id}` | Delete a drone that was never loaned |
| `GET /api/student-groups` | List student groups |
| `POST /api/student-groups` | Add a student group |
| `GET /api/student-groups/{id}` | Read a student group |
| `PUT /api/student-groups/{id}` | Rename a student group |
| `DELETE /api/student-groups/{id}` | Delete a student group that never had a loan |
| `GET /api/loans?status=Active` | List active loans |
| `GET /api/loans?status=Returned` | List the loan history |
| `POST /api/loans` | Loan a drone |
| `POST /api/loans/{id}/return` | Return a loan |
| `GET /health` | Check the API and its database |

Loan lists can be loaded page by page with `page` and `pageSize` (1 to 100, default 20), for example
`GET /api/loans?status=Returned&page=1&pageSize=20`. The header `X-Total-Count` then holds the total number.

All paths except the login and the health check answer `401` without a login.
Errors are returned as Problem Details (`400`, `404`, `409`). Example requests are in
[`DroneInventory.Api.http`](backend/DroneInventory.Api/DroneInventory.Api.http).

## Project structure

| Path | Content |
|---|---|
| `backend/DroneInventory.Api` | API, domain model, database access and migrations |
| `backend/DroneInventory.Api.Tests` | Integration and unit tests |
| `frontend/drone-inventory-ui` | Angular application |
| `openspec` | Proposal, design, specs and tasks |

## License

[MIT](LICENSE)
