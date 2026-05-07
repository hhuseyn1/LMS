# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Solution Overview

`Logbook.sln` — a .NET 9 Learning Management System with a REST API backend and a Blazor WebAssembly admin frontend.

## Commands

### Run locally (development)

```bash
# API — auto-migrates DB and seeds on startup in Development
dotnet run --project LMS.API

# Admin (Blazor WASM)
dotnet run --project LMS.Admin
```

### Build & run via Docker Compose

The shared base image must be built first (used by both API and Admin Dockerfiles):

```bash
docker build -f Dockerfile -t shared:Development .
APP_ENV=Development docker compose --profile db up -d        # postgres + elasticsearch + kibana
APP_ENV=Development docker compose --profile backend up -d   # API
APP_ENV=Development docker compose --profile frontend up -d  # Admin
```

Environment variables are loaded from `.env.${APP_ENV}` (gitignored).

### EF Core migrations

```bash
# Add a new migration
dotnet ef migrations add <MigrationName> --project LMS.Infrastructure --startup-project LMS.API

# Apply migrations manually
dotnet ef database update --project LMS.Infrastructure --startup-project LMS.API
```

### Build / test

```bash
dotnet build Logbook.sln
dotnet test Logbook.sln   # no test project currently exists
```

## Architecture

### Layer structure

```
LMS.Domain          ← entities, enums, exceptions, domain models (no dependencies)
LMS.Application     ← service interfaces (IXxxService), validators, helpers, constants
LMS.Infrastructure  ← EF Core DbContext, entity configs, service implementations, entity→model extensions
LMS.API             ← ASP.NET Core controllers, DI wiring, middleware, JWT auth config
LMS.Admin           ← Blazor WASM frontend, typed HTTP clients, custom auth state provider
```

Dependency flow: `Domain ← Application ← Infrastructure ← API`. `Admin` depends only on `Domain` and calls `API` over HTTP.

### Service pattern

Interfaces live in `LMS.Application/Interfaces/`. Implementations live in `LMS.Infrastructure/Services/`. All services are registered as `Scoped` in `LMS.API/Configs/ServicesConfig.cs`.

### Entity → model mapping

Mapping from EF entities to domain models is done via static extension methods in `LMS.Infrastructure/Extensions/` (e.g. `lesson.MapToModel()`). These are not AutoMapper — they are hand-written extension methods.

### Entity configuration

All EF Core `IEntityTypeConfiguration<T>` classes live in `LMS.Infrastructure/Configurations/`. They are applied via `modelBuilder.ApplyConfigurationsFromAssembly(...)` in `ApplicationDbContext.OnModelCreating`.

### Request validation

FluentValidation with auto-validation (`AddFluentValidationAutoValidation`). All validators are in `LMS.Application/Validators/` and are scanned from that assembly. Invalid requests return a custom error shape set up in `LMS.API/Configs/ApiConfig.cs`.

### Exception handling

`GlobalExceptionHandlingMiddleware` maps typed domain exceptions to HTTP status codes. Throw the appropriate exception from `LMS.Domain/Exceptions/` rather than returning error results manually.

### Authentication

JWT Bearer with scheme name `"AuthScheme"`. Tokens carry claims: `sub` (user ID), `role` (enum name), `locale`, `sid` (session ID). `BaseApiController` provides `GetUserId()`, `GetUserRole()`, `GetUserLocale()`, `GetSessionId()` helpers.

Roles: `Admin = 0`, `Manager = 1`, `Student = 2`, `Teacher = 3`.

### Key domain concepts

- **User** (abstract): concrete subtypes are `Student`, `Teacher`, `Manager`, `Admin` — all stored in the same `Users` table (TPH).
- **GroupScheduleRule**: a recurring weekly rule (DayOfWeek, StartTime, Duration, Room, MainTeacher, ValidFrom/ValidTo) that is used to generate `Lesson` rows.
- **Lesson**: a concrete scheduled class instance; has `MainTeacherId` and optional `SubstituteTeacherId`; can be cancelled.
- **LessonAttendance**: per-student attendance record per lesson.
- **Session**: refresh token / device session tied to a User.
- Grading scale: marks 1–12 (`AppConstants.MinMark` / `MaxMark`).

### Time zones

All `DateTime` values stored as UTC. Use `BakuTimeConverter.ToBaku(utc)` (UTC+4) when formatting times for display.

### Logging

Serilog writes to both console and Elasticsearch. Data stream name is `logs-<AppName>-<Environment>`. Kibana is available at the port defined by `KIBANA_HTTP_PORT`.

### Configuration

In development, secrets live in `appsettings.Development.json` (gitignored patterns: `.env*`). In production, secrets are pulled from Azure Key Vault via `ManagedIdentityCredential`. Required settings are validated at startup and throw `MissingSettingException` if absent.

### Admin frontend (Blazor WASM)

- `CustomAuthenticationStateProvider` handles auth state; tokens are persisted in localStorage via `TokenProvider`.
- `CustomAuthorizationMessageHandler` attaches the Bearer token to outgoing HTTP requests.
- Each domain area has a typed HTTP client in `LMS.Infrastructure/ApiClients/` (e.g. `StudentApiClient`).
- Table components use per-entity `*TableDataSource` services for pagination/filtering.
- Built as a static site and served by nginx (see `LMS.Admin/nginx.conf`).

## Communication style

Be concise and direct. No preamble like "I'll help you with that" or "Let me analyze...". 
No closing summaries unless asked. Skip apologies. When you finish a task, list what 
changed in 1-2 lines, not paragraphs.

When uncertain about a requirement, ask one specific question instead of guessing.

## UI conventions (Admin / Blazor WASM)

- Display human-readable names (e.g. `RoomName`) instead of raw IDs (e.g. `RoomId`) wherever the user sees them.
- For dropdowns showing resources with availability (rooms, teachers), show unavailable options as disabled (greyed out) rather than hiding them — users need to understand why a choice is missing.
- Pagination defaults must come from `AppConstants` or a single source. No magic numbers (`take: 100`) inline.

## Working agreements with Claude

- Read before write. Use `Grep`/`Glob` to find existing patterns before introducing new ones.
- For any change touching the database, propose the migration name and confirm before running `dotnet ef migrations add`.
- For business-rule violations, throw a typed exception from `LMS.Domain/Exceptions/` — never return a string error.
- When you finish after non-trivial changes, run `dotnet build Logbook.sln` and report the result.