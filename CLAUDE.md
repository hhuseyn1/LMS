# CLAUDE.md

Guidance for Claude Code when working in this repository. See `README.md` for the full setup guide and feature list.

## Overview

LMS runs a teaching center: students, groups, schedules, attendance, homework, exams, live quizzes, payments, support chat and a student marketplace.

- `backend/`: .NET 10 Web API (`backend/LMS.sln`) with PostgreSQL, Redis and SignalR
- `frontend/`: React 19 + TypeScript + Vite + Tailwind CSS 4 single-page app
- `compose.yaml`: PostgreSQL, Redis, Elasticsearch, Kibana, API and frontend containers

## Commands

Run everything from the repository root unless noted.

### First-time setup

```bash
cp .env.Example .env.Local                     # fill in values, set APP_ENV=Local
cp frontend/.env.Example frontend/.env.Local   # set VITE_API_BASE_URL=http://localhost:5001
```

### Data services

```bash
docker compose --env-file .env.Local --profile db up -d                  # everything
docker compose --env-file .env.Local --profile db up -d postgres redis   # minimum
```

### API

`dotnet run` does not read `.env` files, so export the variables first:

```bash
set -a; source .env.Local; set +a
dotnet run --project backend/LMS.API --launch-profile http
```

This serves `http://localhost:5001`, with Swagger at `/swagger` (Development only). Pending EF Core migrations are applied on every startup, in every environment.

Demo data is off by default. To seed it, export `ApiSettings__SeedDemoData=true` in Development with an empty database.

### Frontend (from `frontend/`)

```bash
npm install
npm run dev -- --mode Local   # http://localhost:5173, reads .env.Local
npm run typecheck
npm run build                 # typecheck + production build
```

### Build and test

```bash
dotnet build backend/LMS.sln
dotnet test backend/LMS.Tests   # xUnit
```

There are no frontend tests, no linter and no CI workflow, so run the relevant checks locally.

### EF Core migrations

These need the `dotnet-ef` tool and the exported `.env.Local` variables.

```bash
dotnet ef migrations add <Name> --project backend/LMS.Infrastructure --startup-project backend/LMS.API
dotnet ef database update --project backend/LMS.Infrastructure --startup-project backend/LMS.API
```

### Docker images

The API image builds on a local base image that contains Domain, Application and Infrastructure. Rebuild the base after changing any of those projects.

```bash
docker build -t shared:Local backend
docker compose --env-file .env.Local --profile backend --profile frontend build
```

## Backend architecture

```
LMS.Domain          entities, enums, exceptions, request/response models (no dependencies)
LMS.Application     service interfaces, validators, helpers, constants
LMS.Infrastructure  DbContext, entity configurations, migrations, service implementations, mapping
LMS.API             controllers, hubs, auth, rate limiting, middleware, startup wiring
LMS.Tests           xUnit tests
```

- **Services:** interfaces live in `LMS.Application/Interfaces/`, implementations in `LMS.Infrastructure/Services/`. Register new ones as scoped in `LMS.API/Configs/ServicesConfig.cs`.
- **Mapping:** hand-written extension methods in `LMS.Infrastructure/Extensions/` (for example `lesson.MapToModel()`). There is no AutoMapper.
- **Entity configuration:** one `IEntityTypeConfiguration<T>` per entity in `LMS.Infrastructure/Configurations/`, picked up automatically.
- **Validation:** FluentValidation validators in `LMS.Application/Validators/` run automatically on action parameters. Requests a controller builds itself, such as from multipart forms, must call `BaseApiController.ValidateAsync`.
- **Errors:** throw a typed exception from `LMS.Domain/Exceptions/`. `GlobalExceptionHandlingMiddleware` maps it to a status code; an exception type it does not handle becomes a 500, so add a mapping when needed.
- **JSON:** the API returns PascalCase. The frontend converts responses to camelCase in `lib/http.ts`.
- **Limits:** shared values live in `AppConstants` and `FieldLimits`, mirrored in `frontend/src/lib/config.ts` and `frontend/src/lib/validation.ts`. Change both sides together.

### Authentication and authorization

- JWT Bearer, scheme `AuthScheme`. Claims include `sub` (user ID), `role`, `locale` and `sid` (session ID). Read them through the `BaseApiController` helpers (`GetUserId()`, `GetUserRole()`, `GetUserLocale()`, `GetSessionId()`).
- Each access token is tied to a `Session` that can be revoked. The check goes through the distributed cache, then PostgreSQL. Code that deletes a session must also remove its cache entry (`AppConstants.SessionCacheKey`).
- Every endpoint requires login by default through the fallback policy. Use `[AllowAnonymous]` only on purpose, and restrict roles with `[Authorize(Roles = "...")]`.
- Roles: `Admin = 0`, `Manager = 1`, `Student = 2`, `Teacher = 3`.
- Rate-limit policies are defined in `LMS.API/Configs/RateLimitingConfig.cs`.

### Real time

SignalR hubs are `/hubs/support` (support chat) and `/hubs/quiz` (live quizzes). The token is passed as the `access_token` query parameter, which is accepted only on `/hubs` paths. Never log query strings.

### Redis

Redis backs the distributed cache, the SignalR backplane and login attempt tracking. It is optional in Development, with in-memory fallbacks. Outside Development, startup fails without `RedisSettings__ConnectionString`.

### File uploads

Uploads are stored on local disk through `IFileStorageService`:

- Public files go under `backend/LMS.API/wwwroot`. Public folders are listed in `LocalDiskFileStorageService`.
- Everything else is private, goes under `backend/LMS.API/App_Data/private`, and is served through authorized endpoints.

`compose.yaml` keeps only `App_Data` on a volume, so public uploads are lost when the API container is recreated.

### Configuration and logging

- `appsettings.json` holds empty placeholders. Real values come from environment variables (`Section__Key`), kept locally in `.env.Local`. Only the `.env.Example` templates are committed.
- A new setting also needs an entry in the matching `.env.Example`.
- The PostgreSQL connection string and the JWT issuer, audience and signing key (at least 32 characters) are required at startup.
- Serilog writes to the console, and also to Elasticsearch when `ApiSettings__ElasticsearchBaseAddress` is set.

## Domain concepts

- **User** is abstract, with `Student`, `Teacher`, `Manager` and `Admin` subtypes. It uses TPC mapping: each type has its own table and there is no shared `Users` table. Email uniqueness across types is guarded by an advisory lock.
- **Soft delete:** a global query filter hides users with `IsDeleted` set.
- **GroupScheduleRule** is a recurring weekly rule used to generate **Lesson** rows. A lesson can have a substitute teacher and can be cancelled.
- **Payments** are recorded by staff; there is no online checkout. Admins and managers mark an installment as paid, and only admins can undo it.
- **Payment reminders** run daily at 08:00 Baku time, guarded by a PostgreSQL advisory lock so only one instance sends them.
- **Grades** run from 1 to 12, and the pass mark is 6 (`AppConstants`).
- **Time:** instants are stored in UTC and shown in Baku time (UTC+4). Use `BakuTimeConverter` in the backend and `lib/dates.ts` in the frontend. Lesson dates and times are already local, so never convert them.

## Frontend architecture (`frontend/src`)

```
app/         router, providers, navigation, legacy URL redirects
api/         one typed module per API area
components/  ui/ (component library) and layout/ (app shell)
features/    one folder per domain area
hooks/       shared hooks (useAppMutation, useTableState, ...)
i18n/        setup and locales (en, ru, az)
lib/         HTTP client, dates, formatting, limits, validation
types/       shared API types
```

- Make API calls through the `api/` modules, which use `lib/http.ts` for tokens, refresh and errors.
- Use TanStack Query for server state, `useAppMutation` for writes and `useTableState` for paged tables.
- Reuse `components/ui` before adding a new component.
- Routes are the same for every role. Each page picks its staff, teacher or student variant, and `RequireRole` guards restricted routes.
- Import with the `@/` alias for `src/`.

### UI conventions

- UI text is in English, Russian and Azerbaijani. Wrap it in `t('English text')`; the English text is the key. Add translations to `ru.json` and `az.json`.
- Show readable names (`roomName`), never raw IDs.
- In dropdowns, show unavailable rooms and teachers as disabled instead of hiding them.
- Take page sizes from shared constants (`LIMITS`, `AppConstants`), not inline numbers.

## Working agreements

- Read existing code before writing, and follow the patterns already there.
- Before any database change, propose the migration name and wait for confirmation before running `dotnet ef migrations add`.
- After non-trivial changes, run `dotnet build backend/LMS.sln` and `dotnet test backend/LMS.Tests` for the backend, or `npm run typecheck` for the frontend, and report the result.
- Never commit `.env.Local` or real secrets.
- When a requirement is unclear, ask one specific question instead of guessing.
- Be concise. Skip preambles and closing summaries, and list what changed in one or two lines.
