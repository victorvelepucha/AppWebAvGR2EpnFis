# MicroserviceSongV5

A lightweight RESTful Web API for the PoliMusic song catalog, built with **ASP.NET Core Minimal APIs**, **Entity Framework Core**, **SQL Server**, and **Swagger/OpenAPI (Swashbuckle)** on **.NET 11**.

The service exposes CRUD operations over the pre-existing `dbo.TBL_SONG` table in the existing `BDD_PoliMusic_Song` database. It does **not** create, migrate, or modify the database schema.

---

## 1. Architecture

The project intentionally stays thin and vertical:

```text
HTTP request
  -> Exception handler / status-code pages (ProblemDetails, no internal details)
  -> Swagger UI (Development only)
  -> HTTPS redirection
  -> /api/songs Minimal API endpoints
       -> validation (Data Annotations on SongRequest)
       -> SongDbContext (EF Core, async)
       -> SQL Server table dbo.TBL_SONG
```

| Folder / file | Responsibility |
| --- | --- |
| `Models/Song.cs` | EF Core entity mapped to `TBL_SONG`. |
| `Models/SongRequest.cs` | JSON request contract with validation attributes for POST and PUT. |
| `Data/SongDbContext.cs` | EF Core context: `DbSet<Song>`, table/column/key/identity mapping via Fluent API. |
| `Endpoints/SongEndpoints.cs` | All five Minimal API endpoints, validation, result mapping, OpenAPI metadata. |
| `Program.cs` | DI registration (`AddDbContext`, `AddProblemDetails`, Swagger), middleware, endpoint mapping. |
| `appsettings.json` | Connection string and logging configuration. |
| `appsettings.Development.json` | Development logging overrides. |
| `Properties/launchSettings.json` | Local `http`/`https` launch profiles (port `5122` / `7289`). |
| `MicroserviceSongV5.http` | Ready-to-run HTTP requests for Visual Studio / VS Code REST Client. |

No repository layer, service layer, or interfaces are added because this CRUD surface does not need them.

### Assumptions

- .NET SDK **11.0.101** is installed and the project targets `net11.0`.
- Package versions used: `Microsoft.EntityFrameworkCore.SqlServer` **11.0.1** and `Swashbuckle.AspNetCore` **11.0.1** (latest stable at creation time).
- SQL Server already contains the database `BDD_PoliMusic_Song`, the login `usr_polimusic` mapped to that database, and the table `dbo.TBL_SONG` exactly as specified.
- `TBL_SONG` resolves in the default `dbo` schema. `ID_SONG` is `IDENTITY(1,1)`, `SONG_NAME` is `varchar(50) NOT NULL`, `SONG_PATH` is `varchar(255) NOT NULL`, and `PLAYS` is `int NULL`.
- The existing login has `SELECT`, `INSERT`, `UPDATE`, and `DELETE` permission on `dbo.TBL_SONG`.
- No EF Core migrations are used or generated, and `EnsureCreated`/`Database.Migrate` are never called.

### Entity and table mapping

| SQL Server column | C# property | CLR type | Fluent API configuration |
| --- | --- | --- | --- |
| `ID_SONG` | `Song.IdSong` | `int` | Primary key `PK_TBL_SONG`, `UseIdentityColumn(1, 1)` |
| `SONG_NAME` | `Song.SongName` | `string` | Column `SONG_NAME`, max length 50, `varchar` (non-Unicode), required |
| `SONG_PATH` | `Song.SongPath` | `string` | Column `SONG_PATH`, max length 255, `varchar` (non-Unicode), required |
| `PLAYS` | `Song.Plays` | `int?` | Column `PLAYS`, nullable |

Table name: `TBL_SONG` (`entity.ToTable("TBL_SONG")`).

---

## 2. Project creation commands

Run from the repository root. These are the commands used to create the project:

```powershell
dotnet new webapi -n MicroserviceSongV5 -o MicroserviceSongV5 --no-openapi --framework net11.0
dotnet add MicroserviceSongV5/MicroserviceSongV5.csproj package Microsoft.EntityFrameworkCore.SqlServer --version 11.0.1
dotnet add MicroserviceSongV5/MicroserviceSongV5.csproj package Swashbuckle.AspNetCore --version 11.0.1
dotnet sln SlnAppPoliMusic.slnx add MicroserviceSongV5/MicroserviceSongV5.csproj
```

`--no-openapi` skips the built-in `Microsoft.AspNetCore.OpenApi` package because Swashbuckle provides both OpenAPI generation and the Swagger UI.

If recreating the project in a fresh folder, the following can also be used with the latest compatible versions:

```powershell
dotnet add MicroserviceSongV5/MicroserviceSongV5.csproj package Microsoft.EntityFrameworkCore.SqlServer
dotnet add MicroserviceSongV5/MicroserviceSongV5.csproj package Swashbuckle.AspNetCore
```

---

## 3. Project structure

```text
MicroserviceSongV5/
├── Data/
│   └── SongDbContext.cs
├── Endpoints/
│   └── SongEndpoints.cs
├── Models/
│   ├── Song.cs
│   └── SongRequest.cs
├── Properties/
│   └── launchSettings.json
├── appsettings.Development.json
├── appsettings.json
├── MicroserviceSongV5.csproj
├── MicroserviceSongV5.http
├── Program.cs
└── README.md
```

---

## 4. Configuration and security

### Connection string

`appsettings.json` contains the connection string requested for this project:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=BDD_PoliMusic_Song;User Id=usr_polimusic;Password=Politecnica1;Encrypt=False;TrustServerCertificate=True;"
  }
}
```

`Program.cs` reads it through configuration:

```csharp
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found. ...");

builder.Services.AddDbContext<SongDbContext>(options =>
    options.UseSqlServer(connectionString));
```

The connection string is **never hardcoded in C#**. It is also never returned in API responses, and the application does not log it.

### Moving credentials out of `appsettings.json` (recommended for production)

This repository keeps the supplied development credentials in `appsettings.json` as specified. That file must not contain production secrets. Prefer one of the following:

**Option A — User Secrets (local development only)**

```powershell
cd MicroserviceSongV5
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=myserver;Database=BDD_PoliMusic_Song;User Id=usr_polimusic;Password=<secret>;Encrypt=True;TrustServerCertificate=False;"
```

Then remove the password from `appsettings.json` (or replace the value with a non-sensitive placeholder). User Secrets are loaded automatically in the `Development` environment and override `appsettings.json`. They are stored outside the repository in `%APPDATA%\Microsoft\UserSecrets\<id>\secrets.json`.

**Option B — Environment variables (any environment)**

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=myserver;Database=BDD_PoliMusic_Song;User Id=usr_polimusic;Password=<secret>;Encrypt=True;TrustServerCertificate=False;"
dotnet run --project MicroserviceSongV5 --no-launch-profile
```

The double underscore `__` maps to the configuration hierarchy `ConnectionStrings:DefaultConnection`. Environment variables override `appsettings.json` and User Secrets.

**Option C — Production secret store**

Use Azure Key Vault, AWS Secrets Manager, a container secret, or the hosting platform's secret injection. Prefer Managed Identity / integrated authentication over SQL passwords where possible (`Server=myserver;Database=BDD_PoliMusic_Song;Authentication=Active Directory Default;Encrypt=True;TrustServerCertificate=False;`).

Additional guidance:

- Rotate `Politecnica1` if it has ever been shared outside a development environment.
- Use `Encrypt=True;TrustServerCertificate=False;` in production with a trusted server certificate.
- Do not enable `EnableSensitiveDataLogging()` or `EnableDetailedErrors()` in production.
- EF Core SQL command logging is set to `Warning` in `appsettings.json` to reduce noise and avoid exposing query data in logs.
- Swagger UI is enabled only when `ASPNETCORE_ENVIRONMENT=Development`.

---

## 5. API endpoints

Base URL with the default `http` launch profile: `http://localhost:5122`

| Method | Route | Success | Error responses |
| --- | --- | --- | --- |
| `GET` | `/api/songs` | `200 OK` — JSON array of songs | `500` ProblemDetails |
| `GET` | `/api/songs/{id}` | `200 OK` — JSON song | `404 Not Found` if missing |
| `POST` | `/api/songs` | `201 Created` + `Location: /api/songs/{id}` — created song | `400 Bad Request` validation, `500` |
| `PUT` | `/api/songs/{id}` | `200 OK` — updated song | `400` validation, `404` if missing |
| `DELETE` | `/api/songs/{id}` | `204 No Content` | `404` if missing |

Validation rules:

- `songName`: required, not blank, maximum 50 characters.
- `songPath`: required, not blank, maximum 255 characters.
- `plays`: optional/nullable, must be `>= 0` when supplied.
- JSON uses camelCase (`songName`, `songPath`, `plays`, `idSong`) because that is ASP.NET Core's default serializer behavior; incoming property names are case-insensitive.
- `idSong` is generated by SQL Server. It is not accepted in the request body and is ignored if sent.

Errors are returned as RFC 7807/9457 `application/problem+json`. Validation errors include an `errors` object:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "SongName": ["SongName is required."],
    "SongPath": ["SongPath cannot exceed 255 characters."],
    "Plays": ["Plays cannot be negative."]
  },
  "traceId": "..."
}
```

Unexpected exceptions are handled centrally by `app.UseExceptionHandler()`; the client receives a generic `500` with a `traceId` only. Details are written to the server log, not the response.

---

## 6. Example requests and responses

### 6.1 Get all songs

```http
GET /api/songs HTTP/1.1
Host: localhost:5122
```

`200 OK`

```json
[
  {
    "idSong": 1,
    "songName": "Bohemian Rhapsody",
    "songPath": "/music/queen/bohemian-rhapsody.mp3",
    "plays": 150
  },
  {
    "idSong": 2,
    "songName": "We Will Rock You",
    "songPath": "/music/queen/we-will-rock-you.mp3",
    "plays": null
  }
]
```

### 6.2 Get song by ID

```http
GET /api/songs/1 HTTP/1.1
Host: localhost:5122
```

`200 OK`

```json
{
  "idSong": 1,
  "songName": "Bohemian Rhapsody",
  "songPath": "/music/queen/bohemian-rhapsody.mp3",
  "plays": 150
}
```

Missing ID — `404 Not Found`

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Song not found",
  "status": 404,
  "detail": "No song with ID 9999 was found.",
  "traceId": "..."
}
```

### 6.3 Create song

```http
POST /api/songs HTTP/1.1
Host: localhost:5122
Content-Type: application/json

{
  "songName": "Bohemian Rhapsody",
  "songPath": "/music/queen/bohemian-rhapsody.mp3",
  "plays": 0
}
```

`plays` may be omitted or `null`.

`201 Created` with header `Location: /api/songs/3` (the actual identity value returned by SQL Server)

```json
{
  "idSong": 3,
  "songName": "Bohemian Rhapsody",
  "songPath": "/music/queen/bohemian-rhapsody.mp3",
  "plays": 0
}
```

Invalid payload — `400 Bad Request` with validation errors (see section 5).

### 6.4 Update song

```http
PUT /api/songs/1 HTTP/1.1
Host: localhost:5122
Content-Type: application/json

{
  "songName": "Bohemian Rhapsody (Remastered)",
  "songPath": "/music/queen/bohemian-rhapsody-remastered.mp3",
  "plays": 150
}
```

`200 OK`

```json
{
  "idSong": 1,
  "songName": "Bohemian Rhapsody (Remastered)",
  "songPath": "/music/queen/bohemian-rhapsody-remastered.mp3",
  "plays": 150
}
```

Unknown ID — `404 Not Found` (`Song not found`). Invalid payload — `400 Bad Request`.

### 6.5 Delete song

```http
DELETE /api/songs/2 HTTP/1.1
Host: localhost:5122
```

`204 No Content` with an empty body. Unknown ID — `404 Not Found`.

### Command-line examples

These PowerShell examples work in both Windows PowerShell 5.1 and PowerShell 7+:

```powershell
$baseUrl = 'http://localhost:5122'

# Get all songs
Invoke-RestMethod -Uri "$baseUrl/api/songs"

# Get one song
Invoke-RestMethod -Uri "$baseUrl/api/songs/1"

# Create a song (returns the created song including the generated idSong)
$newSong = @{
    songName = 'Bohemian Rhapsody'
    songPath = '/music/queen/bohemian-rhapsody.mp3'
    plays    = 0
} | ConvertTo-Json

$created = Invoke-RestMethod -Method Post -Uri "$baseUrl/api/songs" -ContentType 'application/json' -Body $newSong
$id = $created.idSong

# Update the song
$updatedSong = @{
    songName = 'Bohemian Rhapsody (Remastered)'
    songPath = '/music/queen/bohemian-rhapsody-remastered.mp3'
    plays    = 150
} | ConvertTo-Json

Invoke-RestMethod -Method Put -Uri "$baseUrl/api/songs/$id" -ContentType 'application/json' -Body $updatedSong

# Delete the song
Invoke-RestMethod -Method Delete -Uri "$baseUrl/api/songs/$id"
```

The checked-in `MicroserviceSongV5.http` file contains the same requests for Visual Studio / VS Code. On bash/zsh, `curl` with single-quoted JSON works as usual, for example `curl -i http://localhost:5122/api/songs`.

---

## 7. Restore, build, and run

Run from the repository root:

```powershell
dotnet restore MicroserviceSongV5/MicroserviceSongV5.csproj
dotnet build MicroserviceSongV5/MicroserviceSongV5.csproj
dotnet run --project MicroserviceSongV5 --launch-profile http
```

The API listens on `http://localhost:5122` with the `http` profile (`ASPNETCORE_ENVIRONMENT=Development`).

For HTTPS:

```powershell
dotnet dev-certs https --trust
dotnet run --project MicroserviceSongV5 --launch-profile https
```

Then use `https://localhost:7289`.

> `UseHttpsRedirection()` is enabled. With the plain `http` profile no HTTPS port is configured, so Kestrel logs a harmless "Failed to determine the https port for redirect" warning and keeps serving HTTP. Use the `https` profile when you need HTTPS locally.

### Database prerequisites

The application does not run migrations. Verify the existing database, table, and login first:

```powershell
sqlcmd -S localhost -d BDD_PoliMusic_Song -U usr_polimusic -P <password> -Q "SELECT TOP (5) ID_SONG, SONG_NAME, SONG_PATH, PLAYS FROM dbo.TBL_SONG;"
```

If the table is missing, create it with the exact schema from the requirements (do not run `dotnet ef database update`):

```sql
CREATE TABLE [dbo].[TBL_SONG](
    [ID_SONG] [int] IDENTITY(1,1) NOT NULL,
    [SONG_NAME] [varchar](50) NOT NULL,
    [SONG_PATH] [varchar](255) NOT NULL,
    [PLAYS] [int] NULL,
    CONSTRAINT [PK_TBL_SONG] PRIMARY KEY CLUSTERED ([ID_SONG] ASC)
);
```

---

## 8. Swagger UI testing steps

1. Start the API in Development (`dotnet run --project MicroserviceSongV5 --launch-profile http`).
2. Open `http://localhost:5122/swagger` (or `https://localhost:7289/swagger` with the `https` profile).
3. The **Songs** group lists five operations: `GET /api/songs`, `POST /api/songs`, `GET /api/songs/{id}`, `PUT /api/songs/{id}`, `DELETE /api/songs/{id}`.
4. For **GET /api/songs**: expand it, click **Try it out**, then **Execute**. Expect `200` and a JSON array.
5. For **POST /api/songs**: expand it, click **Try it out**, replace the request body with:

   ```json
   {
     "songName": "Bohemian Rhapsody",
     "songPath": "/music/queen/bohemian-rhapsody.mp3",
     "plays": 0
   }
   ```

   Click **Execute**. Expect `201` and a body containing the generated `idSong`; note the `Location` response header.
6. For **GET /api/songs/{id}**: enter the generated `idSong`, execute, and expect `200`. Try an unused ID to see the documented `404` response.
7. For **PUT /api/songs/{id}**: enter the same ID, provide a new payload, execute, and expect `200` with the updated values.
8. For **DELETE /api/songs/{id}**: enter the ID and execute; expect `204`. Execute again to see `404`.
9. To test validation, POST with `"songName": ""`, a 51-character name, a 256-character path, or `"plays": -1`. Expect `400` and the validation `errors` map.
10. The raw OpenAPI document is available at `http://localhost:5122/swagger/v1/swagger.json`.

Swagger is intentionally disabled outside Development; `/swagger` returns `404` in Production.

---

## 9. Troubleshooting

| Symptom | Likely cause | Fix |
| --- | --- | --- |
| `Login failed for user 'usr_polimusic'` | Login missing/disabled, wrong password, or SQL Server is in Windows-only authentication mode. | Verify the login exists and is enabled, SQL Server allows mixed-mode authentication, and credentials match. Restart SQL Server after enabling mixed mode. |
| `Cannot open database "BDD_PoliMusic_Song" requested by the login` | Database does not exist, is offline, or the login is not mapped to it. | Confirm the database exists and the login has a user in it with CRUD permissions on `dbo.TBL_SONG`. |
| `Invalid object name 'TBL_SONG'` | Table is missing or is in another schema/table name. | Run the `INFORMATION_SCHEMA` check below; ensure the table is `dbo.TBL_SONG`. |
| `Invalid column name '...'` | Table columns differ from `ID_SONG`, `SONG_NAME`, `SONG_PATH`, `PLAYS`. | Compare the schema with `INFORMATION_SCHEMA.COLUMNS`; mapping lives in `SongDbContext.OnModelCreating`. |
| `String or binary data would be truncated` | Data exceeds `varchar(50)` / `varchar(255)`, or contains characters `varchar` cannot store. | Keep `songName` ≤ 50 and `songPath` ≤ 255 characters; use data supported by the column's collation. |
| `The certificate chain was issued by an authority that is not trusted` | SQL Server uses TLS with a self-signed/development certificate. | For local development only, add `TrustServerCertificate=True` to the connection string. Use a trusted certificate in production. |
| `A network-related or instance-specific error occurred` | SQL Server not running, wrong server/instance, or TCP not reachable. | Start the SQL Server service; use `Server=localhost` for the default instance or `Server=localhost\SQLEXPRESS` for a named instance; verify TCP/IP and the SQL Browser service if needed. |
| `The ConnectionString property has not been initialized` / startup error about `DefaultConnection` | Configuration key missing. | Ensure `ConnectionStrings:DefaultConnection` exists in `appsettings.json`, User Secrets, or `ConnectionStrings__DefaultConnection`. |
| API returns `500` with a `traceId` only | An unexpected server/DB exception occurred. Details are intentionally hidden from clients. | Read the API console/log output and correlate with the `traceId`. Fix the connection/permissions/schema issue. |
| `Failed to determine the https port for redirect` warning | Running the `http` launch profile while `UseHttpsRedirection()` is active. | Harmless for HTTP testing; use the `https` profile or ignore the warning. |
| `Swagger` returns `404` | Not running in Development. | Set `ASPNETCORE_ENVIRONMENT=Development` or use a launch profile. |
| `Address already in use` | Another process holds port 5122/7289. | Stop the other process or run with `--urls "http://localhost:5130"`. |

Useful SQL diagnostics (run with an account that can read metadata):

```sql
SELECT name FROM sys.databases WHERE name = 'BDD_PoliMusic_Song';

USE BDD_PoliMusic_Song;

SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'TBL_SONG'
ORDER BY ORDINAL_POSITION;

SELECT TOP (5) ID_SONG, SONG_NAME, SONG_PATH, PLAYS
FROM dbo.TBL_SONG
ORDER BY ID_SONG;
```

If the table exists but permissions are missing, a database administrator can grant the least required permissions (the application itself never runs DDL):

```sql
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.TBL_SONG TO usr_polimusic;
```

For isolated local testing without the main SQL Server instance, a LocalDB database with the same schema can be used by setting:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=(localdb)\MSSQLLocalDB;Database=BDD_PoliMusic_Song;Trusted_Connection=True;Encrypt=False;TrustServerCertificate=True;"
dotnet run --project MicroserviceSongV5 --launch-profile http
```

LocalDB requires creating `BDD_PoliMusic_Song` and `dbo.TBL_SONG` once with `sqlcmd` or SSMS; the API still does not create them.
