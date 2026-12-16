# MicroserviceSongControllerV5

A controller-based RESTful Web API for the PoliMusic song catalog, built with **ASP.NET Core Controllers**, **Entity Framework Core**, **SQL Server**, and **Swagger/OpenAPI (Swashbuckle)** on **.NET 11**.

The service performs CRUD operations against the existing `dbo.TBL_SONG` table in `BDD_PoliMusic_Song`. It never creates, migrates, or modifies the database schema.

---

## 1. Architecture

```text
HTTP request
  -> Exception handler / status-code pages (ProblemDetails, no internal details)
  -> Swagger UI (Development only)
  -> HTTPS redirection
  -> SongController (routing, HTTP verbs, status codes, response contracts)
       -> ISongService (application service abstraction)
            -> SongService (business logic + EF Core data access)
                 -> SongDbContext (Fluent mapping, async queries)
                      -> SQL Server dbo.TBL_SONG
```

| Layer / file | Responsibility |
| --- | --- |
| `Controllers/SongController.cs` | REST endpoints, route `api/[controller]`, status codes, response metadata. Receives `ISongService` by constructor injection. Contains no database code. |
| `Interfaces/ISongService.cs` | Service contract consumed by the controller. |
| `Services/SongService.cs` | Business logic and async EF Core operations; maps entities to response DTOs. |
| `Data/SongDbContext.cs` | `DbSet<Song>` and explicit Fluent API mapping to `TBL_SONG`. |
| `Models/Song.cs` | Persistence entity. |
| `DTOs/SongCreateDto.cs` | POST request contract with validation. |
| `DTOs/SongUpdateDto.cs` | PUT request contract with validation. |
| `DTOs/SongResponseDto.cs` | Response contract returned to API consumers. |
| `Program.cs` | DI registration, SQL Server provider, controllers, ProblemDetails, Swagger, middleware. |
| `appsettings.json` | Connection string and logging configuration. |
| `appsettings.Development.json` | Development logging overrides. |

### Design decisions

- **Controllers instead of Minimal APIs**, as required. All endpoints live in `SongController`.
- **Service layer without a repository layer.** `SongDbContext` already provides unit-of-work and repository behavior for this single-table service, so an extra repository abstraction would add no value.
- **Separate DTOs from the entity.** `ID_SONG` cannot be supplied by clients because no request DTO defines it; create and update contracts stay decoupled from the database model and from each other.
- **Validation on DTOs with Data Annotations.** `[ApiController]` automatically returns `400 Bad Request` with `ValidationProblemDetails` before any service/database code runs.
- **Fluent API in `SongDbContext`.** For one entity, keeping the mapping in `OnModelCreating` is easy to locate and avoids an extra configuration class. The entity stays free of API validation attributes, which live on DTOs.
- **`PUT` is a full replacement** of `SongName`, `SongPath`, and `Plays`. It returns `204 No Content` on success as required.
- **Service returns `bool` for update/delete** to signal whether the row existed without leaking EF Core types into the controller.
- **No migrations or `EnsureCreated`.** The existing SQL Server table is mapped as-is.

### Assumptions

- .NET SDK 11.0.101 is installed; the project targets `net11.0`.
- Packages: `Microsoft.EntityFrameworkCore.SqlServer` **11.0.1** and `Swashbuckle.AspNetCore` **11.0.1** (latest stable at creation time).
- SQL Server is reachable at `localhost`; login `usr_polimusic` exists, is mapped to `BDD_PoliMusic_Song`, and has `SELECT`, `INSERT`, `UPDATE`, `DELETE` on `dbo.TBL_SONG`.
- `TBL_SONG` is in the default `dbo` schema with `ID_SONG int IDENTITY(1,1) NOT NULL` primary key, `SONG_NAME varchar(50) NOT NULL`, `SONG_PATH varchar(255) NOT NULL`, `PLAYS int NULL`.

---

## 2. Project structure

```text
MicroserviceSongControllerV5/
├── Controllers/
│   └── SongController.cs
├── Data/
│   └── SongDbContext.cs
├── DTOs/
│   ├── SongCreateDto.cs
│   ├── SongResponseDto.cs
│   └── SongUpdateDto.cs
├── Interfaces/
│   └── ISongService.cs
├── Models/
│   └── Song.cs
├── Properties/
│   └── launchSettings.json
├── Services/
│   └── SongService.cs
├── appsettings.Development.json
├── appsettings.json
├── MicroserviceSongControllerV5.csproj
├── MicroserviceSongControllerV5.http
├── Program.cs
└── README.md
```

---

## 3. NuGet dependencies

```powershell
dotnet add MicroserviceSongControllerV5/MicroserviceSongControllerV5.csproj package Microsoft.EntityFrameworkCore.SqlServer --version 11.0.1
dotnet add MicroserviceSongControllerV5/MicroserviceSongControllerV5.csproj package Swashbuckle.AspNetCore --version 11.0.1
```

| Package | Purpose |
| --- | --- |
| `Microsoft.EntityFrameworkCore.SqlServer` | EF Core SQL Server provider (SQL Server dialect, identity columns, `varchar`, async database APIs). |
| `Swashbuckle.AspNetCore` | Generates the OpenAPI document and serves Swagger UI. |

No `Microsoft.EntityFrameworkCore.Design` or tools package is included because this project intentionally uses the existing database and has no migrations.

### Project creation commands

```powershell
dotnet new webapi -n MicroserviceSongControllerV5 -o MicroserviceSongControllerV5 --use-controllers --no-openapi --framework net11.0
dotnet add MicroserviceSongControllerV5/MicroserviceSongControllerV5.csproj package Microsoft.EntityFrameworkCore.SqlServer --version 11.0.1
dotnet add MicroserviceSongControllerV5/MicroserviceSongControllerV5.csproj package Swashbuckle.AspNetCore --version 11.0.1
dotnet sln SlnAppPoliMusic.slnx add MicroserviceSongControllerV5/MicroserviceSongControllerV5.csproj
```

`--no-openapi` skips `Microsoft.AspNetCore.OpenApi` because Swashbuckle provides both document generation and Swagger UI.

---

## 4. Entity mapping

| SQL Server column | SQL type | C# property | CLR type | Fluent API |
| --- | --- | --- | --- | --- |
| `ID_SONG` | `int IDENTITY(1,1) NOT NULL` | `IdSong` | `int` | Primary key `PK_TBL_SONG`, `UseIdentityColumn(1, 1)` |
| `SONG_NAME` | `varchar(50) NOT NULL` | `SongName` | `string` | `HasColumnName("SONG_NAME")`, `HasMaxLength(50)`, `IsUnicode(false)`, `IsRequired()` |
| `SONG_PATH` | `varchar(255) NOT NULL` | `SongPath` | `string` | `HasColumnName("SONG_PATH")`, `HasMaxLength(255)`, `IsUnicode(false)`, `IsRequired()` |
| `PLAYS` | `int NULL` | `Plays` | `int?` | `HasColumnName("PLAYS")`, `IsRequired(false)` |

Table: `TBL_SONG` (`entity.ToTable("TBL_SONG")`). `IsUnicode(false)` is important because the existing columns are `varchar`, not EF Core's default `nvarchar`.

---

## 5. Configuration and security

`appsettings.json` contains the requested development connection string:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=BDD_PoliMusic_Song;User Id=usr_polimusic;Password=Politecnica1;Encrypt=False;TrustServerCertificate=True;"
  }
}
```

`Program.cs` resolves it through configuration:

```csharp
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found. ...");

builder.Services.AddDbContext<SongDbContext>(options =>
    options.UseSqlServer(connectionString));
```

Credentials are not hardcoded in C#, `SongDbContext`, or `SongService`, and connection strings are not returned in API responses or application logs.

### Moving credentials to User Secrets (local development)

```powershell
cd MicroserviceSongControllerV5
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=myserver;Database=BDD_PoliMusic_Song;User Id=usr_polimusic;Password=<secret>;Encrypt=True;TrustServerCertificate=False;"
```

User Secrets are loaded automatically in `Development` and override `appsettings.json`. Remove the password from `appsettings.json` (or replace it with a placeholder) when doing this. Secrets are stored outside the repository under `%APPDATA%\Microsoft\UserSecrets\<id>\secrets.json`.

### Environment variable (any environment)

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=myserver;Database=BDD_PoliMusic_Song;User Id=usr_polimusic;Password=<secret>;Encrypt=True;TrustServerCertificate=False;"
dotnet run --project MicroserviceSongControllerV5 --no-launch-profile
```

`__` maps to the `:` configuration hierarchy; environment variables override `appsettings.json`.

For production, prefer a managed secret store (Azure Key Vault, AWS Secrets Manager, platform secrets) or integrated authentication/Managed Identity over SQL passwords. Rotate the shared development password, use `Encrypt=True;TrustServerCertificate=False;` with a trusted certificate, and do not enable EF Core sensitive-data logging.

---

## 6. API endpoints

Base URL (default `http` profile): `http://localhost:5281`

| Method | Route | Success | Errors |
| --- | --- | --- | --- |
| `GET` | `/api/Song` | `200 OK` — JSON array | `500` ProblemDetails |
| `GET` | `/api/Song/{id}` | `200 OK` — JSON song | `404` ProblemDetails |
| `POST` | `/api/Song` | `201 Created` + `Location` header — created song | `400` ValidationProblemDetails |
| `PUT` | `/api/Song/{id}` | `204 No Content` | `400` ValidationProblemDetails, `404` ProblemDetails |
| `DELETE` | `/api/Song/{id}` | `204 No Content` | `404` ProblemDetails |

JSON uses camelCase (`idSong`, `songName`, `songPath`, `plays`). Incoming property names are case-insensitive. `idSong` is never read from request DTOs: if a client sends it, it is ignored and SQL Server's identity value is used.

Validation rules:

- `songName`: required, non-blank, maximum 50 characters.
- `songPath`: required, non-blank, maximum 255 characters.
- `plays`: optional/nullable; when provided must be `>= 0`.

---

## 7. Request and response examples

### 7.1 Get all songs

```http
GET /api/Song HTTP/1.1
Host: localhost:5281
```

`200 OK`

```json
[
  {
    "idSong": 1,
    "songName": "Adventure",
    "songPath": "../songFiles/bensound-adventure.mp3",
    "plays": null
  }
]
```

### 7.2 Get song by ID

```http
GET /api/Song/1 HTTP/1.1
Host: localhost:5281
```

`200 OK`

```json
{
  "idSong": 1,
  "songName": "Adventure",
  "songPath": "../songFiles/bensound-adventure.mp3",
  "plays": null
}
```

`404 Not Found` (for example `/api/Song/999`)

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Song not found",
  "status": 404,
  "detail": "No song with ID 999 was found.",
  "traceId": "..."
}
```

### 7.3 Create song

```http
POST /api/Song HTTP/1.1
Host: localhost:5281
Content-Type: application/json

{
  "songName": "Bohemian Rhapsody",
  "songPath": "/music/queen/bohemian-rhapsody.mp3",
  "plays": 0
}
```

`plays` may be omitted or `null`.

`201 Created`

```http
Location: http://localhost:5281/api/Song/8
Content-Type: application/json; charset=utf-8
```

```json
{
  "idSong": 8,
  "songName": "Bohemian Rhapsody",
  "songPath": "/music/queen/bohemian-rhapsody.mp3",
  "plays": 0
}
```

The actual `idSong` and `Location` reflect the identity value generated by SQL Server.

### 7.4 Update song

```http
PUT /api/Song/8 HTTP/1.1
Host: localhost:5281
Content-Type: application/json

{
  "songName": "Bohemian Rhapsody (Remastered)",
  "songPath": "/music/queen/bohemian-rhapsody-remastered.mp3",
  "plays": 150
}
```

`204 No Content` with an empty body. `GET /api/Song/8` then returns the updated values.

Unknown ID returns `404 Not Found`; invalid payload returns `400 Bad Request`.

### 7.5 Delete song

```http
DELETE /api/Song/8 HTTP/1.1
Host: localhost:5281
```

`204 No Content` with an empty body. Repeating the request returns `404 Not Found`.

### 7.6 Validation error response

Request body with blank name, 256-character path, and negative plays:

```json
{
  "songName": "   ",
  "songPath": "pppp... (256 characters)",
  "plays": -1
}
```

`400 Bad Request` (`application/problem+json`)

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Plays": ["Plays cannot be negative."],
    "SongName": ["SongName is required."],
    "SongPath": ["SongPath cannot exceed 255 characters."]
  },
  "traceId": "..."
}
```

### 7.7 PowerShell examples

```powershell
$baseUrl = 'http://localhost:5281'

# Get all songs
Invoke-RestMethod -Uri "$baseUrl/api/Song"

# Get one song
Invoke-RestMethod -Uri "$baseUrl/api/Song/1"

# Create a song
$newSong = @{
    songName = 'Bohemian Rhapsody'
    songPath = '/music/queen/bohemian-rhapsody.mp3'
    plays    = 0
} | ConvertTo-Json

$created = Invoke-RestMethod -Method Post -Uri "$baseUrl/api/Song" -ContentType 'application/json' -Body $newSong
$id = $created.idSong

# Update the song (204 No Content)
$updatedSong = @{
    songName = 'Bohemian Rhapsody (Remastered)'
    songPath = '/music/queen/bohemian-rhapsody-remastered.mp3'
    plays    = 150
} | ConvertTo-Json

Invoke-RestMethod -Method Put -Uri "$baseUrl/api/Song/$id" -ContentType 'application/json' -Body $updatedSong

# Delete the song (204 No Content)
Invoke-RestMethod -Method Delete -Uri "$baseUrl/api/Song/$id"
```

`MicroserviceSongControllerV5.http` contains equivalent requests for Visual Studio / VS Code REST Client.

---

## 8. Restore, build, and run

From the repository root:

```powershell
dotnet restore MicroserviceSongControllerV5/MicroserviceSongControllerV5.csproj
dotnet build MicroserviceSongControllerV5/MicroserviceSongControllerV5.csproj
dotnet run --project MicroserviceSongControllerV5 --launch-profile http
```

- API base URL: `http://localhost:5281`
- Swagger UI: `http://localhost:5281/swagger`
- OpenAPI JSON: `http://localhost:5281/swagger/v1/swagger.json`

For HTTPS:

```powershell
dotnet dev-certs https --trust
dotnet run --project MicroserviceSongControllerV5 --launch-profile https
```

HTTPS profile URL: `https://localhost:7045` / `https://localhost:7045/swagger`.

> `UseHttpsRedirection()` is enabled. With the plain `http` profile no HTTPS port is configured, so a harmless "Failed to determine the https port for redirect" warning is logged and HTTP continues to work.

### Database prerequisite check

The API does not create the database or table. Verify connectivity with:

```powershell
sqlcmd -S localhost -d BDD_PoliMusic_Song -U usr_polimusic -P <password> -Q "SELECT TOP (5) ID_SONG, SONG_NAME, SONG_PATH, PLAYS FROM dbo.TBL_SONG;"
```

Expected schema (already exists in the target database):

```sql
CREATE TABLE [dbo].[TBL_SONG](
    [ID_SONG] [int] IDENTITY(1,1) NOT NULL,
    [SONG_NAME] [varchar](50) NOT NULL,
    [SONG_PATH] [varchar](255) NOT NULL,
    [PLAYS] [int] NULL,
    CONSTRAINT [PK_TBL_SONG] PRIMARY KEY CLUSTERED ([ID_SONG] ASC)
);
```

Do not run `dotnet ef migrations` or `dotnet ef database update`; no migrations exist for this project.

---

## 9. Swagger UI testing steps

1. Run `dotnet run --project MicroserviceSongControllerV5 --launch-profile http`.
2. Open `http://localhost:5281/swagger`.
3. The **Song** section lists all five operations with summaries and documented status codes.
4. `GET /api/Song`: expand, click **Try it out**, then **Execute**. Expect `200` and the existing rows.
5. `GET /api/Song/{id}`: enter an existing ID for `200`; enter an unused ID for the documented `404`.
6. `POST /api/Song`: click **Try it out**, use the example request body, execute, and expect `201` with the generated `idSong` and a `Location` header.
7. `PUT /api/Song/{id}`: enter the created ID with replacement values; expect `204` with no body. Call `GET` to confirm the update.
8. `DELETE /api/Song/{id}`: enter the test ID; expect `204`. Repeat to see `404`.
9. To test validation, send blank `songName`, a 51-character `songName`, a 256-character `songPath`, or `plays: -1`; expect `400` and the `errors` map.
10. Swagger is disabled outside Development, so `/swagger` returns `404` in Production.

---

## 10. Troubleshooting

| Symptom | Cause | Fix |
| --- | --- | --- |
| `Login failed for user 'usr_polimusic'` | Login missing/disabled, wrong password, or SQL Server is Windows-only authentication. | Verify login and password, enable mixed-mode authentication if needed, restart SQL Server. |
| `Cannot open database "BDD_PoliMusic_Song" requested by the login` | Database missing/offline or login not mapped to it. | Ensure the database exists and the login has a database user with CRUD rights on `dbo.TBL_SONG`. |
| `Invalid object name 'TBL_SONG'` | Table missing or in a different schema/name. | Verify `dbo.TBL_SONG` with `INFORMATION_SCHEMA.TABLES`. |
| `Invalid column name ...` | Schema differs from `ID_SONG`, `SONG_NAME`, `SONG_PATH`, `PLAYS`. | Compare columns with `INFORMATION_SCHEMA.COLUMNS`; mapping is in `SongDbContext.OnModelCreating`. |
| `String or binary data would be truncated` | Data exceeds `varchar(50)` / `varchar(255)` or contains characters not supported by the column collation. | Keep `songName` ≤ 50 and `songPath` ≤ 255 characters; respect the column collation. |
| `The certificate chain was issued by an authority that is not trusted` | SQL Server uses a self-signed/development certificate. | For local development only use `TrustServerCertificate=True`; use a trusted certificate in production. |
| `A network-related or instance-specific error occurred` | SQL Server not running, wrong instance, or TCP unreachable. | Start the SQL Server service; use `Server=localhost` or `Server=localhost\\SQLEXPRESS`; verify TCP/IP and SQL Browser for named instances. |
| HTTP `500` with only a `traceId` | Unexpected database/server exception; details are intentionally hidden from clients. | Read the API console/log output for the exception and correlate the `traceId`. |
| `500` on every request after changing configuration | Invalid/unknown connection string target. | Validate `ConnectionStrings:DefaultConnection` in configuration and test with `sqlcmd`. |
| Swagger returns `404` | Not running in Development. | Use a launch profile or set `ASPNETCORE_ENVIRONMENT=Development`. |
| `dotnet ef` command not found / not used | `Microsoft.EntityFrameworkCore.Design` is intentionally not installed. | No migrations are needed; manage the existing database with SQL tools. |
| `Failed to determine the https port` warning | Running the `http` profile with HTTPS redirection enabled. | Harmless locally; use the `https` profile if HTTPS is required. |
