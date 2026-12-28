# A1. Startup and health

The server is the only process that uses the database and the storage folder.

## Settings
| Key | Rule |
|---|---|
| `ConnectionStrings:DefaultConnection` | Required |
| `Storage:BasePath` | Required. The folder is created when it does not exist |

1. When a required setting is missing, empty or only spaces, the server does not start. The error text contains the exact key name, and never a password from another setting.
2. When both are missing, one error names both keys.

## Database
3. The server brings the database to the current schema at start, in every environment, with EF Core migrations. An empty database works. The applied migrations are recorded in `__EFMigrationsHistory`.
4. A second start on the same database works, applies nothing again, and keeps the data already there. Data is what people entered or uploaded and what was made from it. A list of work that the server still has to do is no data: the server may do that work at the start and remove the entries.
5. When the database cannot be reached at start, the server does not start.

   A database name that does not exist also stops the start; the server never creates a database.
   A connection string that cannot be read is reported by its key name, without quoting any part of it.

## Health
6. `GET /health` needs no sign-in and returns 200 with JSON `{"status":"Healthy"}` while the database answers.
7. While the server runs and its database does not answer, `GET /health` returns 503 with JSON `{"status":"Unhealthy"}`. The body has no other property: no exception text, host name or connection string.
8. When the database answers again, `/health` returns 200 without a restart.

## API basics
9. Any `/api/v1/...` data endpoint without sign-in returns 401, for example `GET /api/v1/projects`.
10. An unknown path under `/api/` returns 404 and not the viewer page.
11. Built viewer files under `/viewer/`, such as scripts and `.wasm`, are served as themselves. Other paths under `/viewer/` return the viewer page.
12. `/health` answers over plain HTTP too, also when other requests are redirected to HTTPS. Many requests at once do not use up the database connections.
