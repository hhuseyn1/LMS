# LMS

<p align="center">
  <strong>LMS</strong>
  <br>
  <em>A learning management system for running an educational center: students, groups, schedules, grading and payments.</em>
</p>

<p align="center">
  <a href="https://github.com/hhuseyn1/LMS/actions/workflows/deploy-api.yml">
    <img src="https://img.shields.io/github/actions/workflow/status/hhuseyn1/LMS/deploy-api.yml?style=flat-square&label=API%20deploy" alt="API deploy">
  </a>
  <a href="https://github.com/hhuseyn1/LMS/actions/workflows/deploy-frontend.yml">
    <img src="https://img.shields.io/github/actions/workflow/status/hhuseyn1/LMS/deploy-frontend.yml?style=flat-square&label=frontend%20deploy" alt="Frontend deploy">
  </a>
  <a href="https://github.com/hhuseyn1/LMS/commits/master">
    <img src="https://img.shields.io/github/last-commit/hhuseyn1/LMS?style=flat-square" alt="Last commit">
  </a>
  <a href="./LICENSE">
    <img src="https://img.shields.io/github/license/hhuseyn1/LMS?style=flat-square" alt="License">
  </a>
</p>

<p align="center">
  <a href="#about">About</a> •
  <a href="#features">Features</a> •
  <a href="#architecture">Architecture</a> •
  <a href="#technology-stack">Tech Stack</a> •
  <a href="#project-structure">Structure</a> •
  <a href="#getting-started">Getting Started</a> •
  <a href="#testing">Testing</a> •
  <a href="#deployment">Deployment</a> •
  <a href="#license">License</a>
</p>

---

## About

**LMS** is a full-stack web application for managing the day-to-day work of a teaching center. It covers the people (admins, managers, teachers, students), the academic structure (faculties, courses, tracks, groups, rooms, schedules), and the daily workflow around it (attendance, homework, exams, payments, news and support).

It is built for center staff and teachers who need one place to run the academic and financial side of their groups, and for students who need to see their schedule, grades, payments and roadmap.

Engineering points worth noting:

* A layered .NET 10 backend with PostgreSQL, EF Core migrations and role-based authorization.
* Session-bound JWT access tokens that can be revoked server-side.
* Real-time support chat over SignalR, backed by Redis so it works across multiple API instances.
* Installment-based payments with Stripe and a scheduled reminder job guarded by a database advisory lock.
* A single React SPA that renders a different variant of each screen depending on the signed-in role.

---

## Features

### Academic Management

* Faculties, courses, tracks (ordered course roadmaps) and student track enrollments
* Groups with schedule rules, generated lessons, lesson topics and room availability
* Per-lesson attendance for teachers, with attendance history for students
* Academic leave and student freezing
* Group history per student, graduation snapshots and PDF transcripts

### Assessment

* Homework with banners, file submissions and grading
* Exams with attempt numbers, submissions and grade audit
* Scoreboard / student ranking
* Teacher reviews and student comments

### Payments

* Payment plan types with installment schedules
* Stripe checkout and signed webhook handling
* Overdue payment tracking
* Daily payment reminders by email (background service, 08:00 Baku time)

### Communication & Engagement

* News feed with news types
* Support tickets with real-time chat (SignalR), analytics and AI-assisted ticket categorization (OpenAI)
* Student marketplace: items, balance, purchases and order status management

### Security

* JWT access and refresh tokens; every access token is bound to a server-side session that can be revoked
* Role-based authorization (`Admin`, `Manager`, `Teacher`, `Student`) with a fallback policy that requires authentication on every endpoint
* Fixed-window rate limiting with separate policies for login, refresh, uploads, support and expensive endpoints
* Login attempt tracking (Redis, with in-memory fallback)
* FluentValidation request validation, global exception handling, security headers, upload protection
* Content-Security-Policy generated at build time for the SPA

### Frontend

* Role-aware dashboards for staff, teachers and students
* English, Russian and Azerbaijani translations (`i18next`)
* Typed API modules, automatic token refresh, lazy-loaded routes

---

## Architecture

The repository is a monorepo with a **layered (clean-architecture style) backend** and a separate **single-page frontend** that talks to it over REST and SignalR.

```text
                    ┌─────────────────────────────┐
                    │   LMS.Web  (React + Vite)   │
                    └──────────────┬──────────────┘
                                   │  REST / SignalR (JWT)
                                   ▼
                    ┌─────────────────────────────┐
                    │   LMS.API  (ASP.NET Core)   │
                    │  controllers · hubs · auth  │
                    │  rate limiting · middleware │
                    └──────────────┬──────────────┘
                                   │
                    ┌──────────────▼──────────────┐
                    │        LMS.Application      │
                    │  interfaces · validators    │
                    └──────────────┬──────────────┘
                                   │
                    ┌──────────────▼──────────────┐
                    │      LMS.Infrastructure     │
                    │ services · EF Core · jobs   │
                    └──┬────────┬────────┬────────┘
                       │        │        │
                       ▼        ▼        ▼
                 PostgreSQL   Redis   Azure Blob / local disk

        External: Stripe · OpenAI · SMTP · Elasticsearch (logs)

                 LMS.Domain  (entities, enums, models)
                 is referenced by every backend layer
```

| Project | Responsibility |
| --- | --- |
| `LMS.Domain` | Entities, enums, request/response models, domain exceptions |
| `LMS.Application` | Service interfaces, FluentValidation validators, helpers (deadlines, installment math, Baku time) |
| `LMS.Infrastructure` | Service implementations, `ApplicationDbContext`, entity configurations, migrations, email/PDF/Stripe/OpenAI/blob integrations, background service |
| `LMS.API` | Controllers, SignalR hub, authentication, rate limiting, CORS, Swagger, middleware, startup wiring |
| `LMS.Web` | React SPA |

### Real-time support chat

`SupportHub` (`/hubs/support`) is authenticated with the same JWT as the REST API; browsers pass the token as an `access_token` query parameter, which is only honoured for `/hubs` paths. When `RedisSettings:ConnectionString` is set, SignalR uses the Redis backplane so messages reach clients connected to any API instance. Outside Development, startup fails without Redis.

### Sessions and token revocation

Each access token carries a session id. On every request the API checks that the session still exists, using the distributed cache first (Redis, or in-memory when Redis is not configured) and PostgreSQL on a miss. Deleting a session therefore invalidates its tokens.

---

## Technology Stack

### Backend

* .NET 10, ASP.NET Core Web API (controllers, Newtonsoft.Json)
* Entity Framework Core 10 with Npgsql
* SignalR (+ Redis backplane)
* FluentValidation
* Swashbuckle (Swagger, Development only)
* Stripe.net, OpenAI SDK, MailKit, QuestPDF, Azure.Storage.Blobs
* Serilog with an Elasticsearch sink

### Frontend

* React 19, TypeScript, Vite
* Tailwind CSS 4
* React Router 7, TanStack Query, React Hook Form
* `@microsoft/signalr`, i18next, lucide-react

### Data & Infrastructure

* PostgreSQL (Docker image `postgres:18`)
* Redis (distributed cache, SignalR backplane, login attempt tracking)
* Elasticsearch 9.1 and Kibana 9.1 for centralized logs
* Azure Blob Storage for uploads (local disk in Development)
* Azure Key Vault for production configuration (managed identity)

### Testing

* xUnit, EF Core InMemory provider

### DevOps

* Docker and Docker Compose
* GitHub Actions
* Azure App Service (API), AWS S3 + CloudFront (frontend)

---

## Project Structure

```text
LMS/
├── LMS.API/             # Web API host: Controllers, Hubs, Configs, Middlewares
├── LMS.Application/     # Interfaces, validators, helpers
├── LMS.Domain/          # Entities, enums, models, exceptions
├── LMS.Infrastructure/  # Services, DbContext, configurations, migrations
├── LMS.Tests/           # xUnit tests
├── LMS.Web/             # React + TypeScript frontend (src/api, features, components)
├── .github/workflows/   # deploy-api.yml, deploy-frontend.yml
├── compose.yaml         # PostgreSQL, Redis, Elasticsearch, Kibana, API, frontend
├── Dockerfile           # "shared" base image used by the API image build
├── migration.sql        # SQL script of the EF Core migrations
└── Logbook.sln
```

Frontend layout (`LMS.Web/src`): `api/` (one typed module per API area), `app/` (router, providers, navigation), `components/ui` (component library), `features/` (one folder per domain area), `hooks/`, `i18n/`, `lib/`.

---

## Getting Started

### Prerequisites

* [.NET 10 SDK](https://dotnet.microsoft.com/)
* [Node.js](https://nodejs.org/) 22 (used by CI and the frontend Dockerfile)
* [Docker](https://www.docker.com/) with Compose, for the local PostgreSQL / Redis / Elasticsearch services
* Git

### Clone

```bash
git clone https://github.com/hhuseyn1/LMS.git
cd LMS
```

### Backend services

`compose.yaml` loads variables from `.env.<APP_ENV>`, and `.env*` files are git-ignored, so you create this file yourself. Based on the variables the compose file references, it needs at least:

```text
APP_ENV=Development
POSTGRES_TCP_PORT=
POSTGRES_DIRECTORY=
POSTGRES_PASSWORD=
REDIS_TCP_PORT=
REDIS_PASSWORD=
ELASTIC_TCP_PORT=
ELASTIC_PASSWORD=
ELASTICSEARCH_DIRECTORY=
KIBANA_HTTP_PORT=
KIBANA_SYSTEM_PASSWORD=
```

Fill in values of your own (`POSTGRES_PASSWORD` is read by the official Postgres image). Then start the data services:

```bash
docker compose --env-file .env.Development --profile db up -d
```

The `db` profile starts PostgreSQL, Redis, Elasticsearch, Kibana and a one-shot job that sets the Kibana service password. Ports are bound to `127.0.0.1`.

### Backend configuration

Settings live in `LMS.API/appsettings.json` (empty placeholders) and `appsettings.Development.json`. Do not commit real values; supply them with environment variables (`Section__Key`) or a local override.

| Setting | Notes |
| --- | --- |
| `ApiSettings:PostgresConnectionString` | Required |
| `ApiSettings:ElasticsearchBaseAddress` | Required at startup (Serilog sink); `http://localhost:9200` in Development settings |
| `ApiSettings:AllowedOrigins` | CORS origins outside Development |
| `AuthenticationSettings:Issuer`, `Audience`, `SigningKey` | Required; signing key must be at least 32 characters |
| `RedisSettings:ConnectionString` | Optional in Development, required otherwise |
| `BlobStorageSettings:ConnectionString` | Required outside Development; Development stores files on local disk |
| `StripeSettings`, `EmailSettings`, `OpenAISettings` | Needed for the corresponding features |
| `ApiSettings:SeedDemoData` | When `true` in Development, seeds demo data on startup |

Elasticsearch is configured with a password in `compose.yaml`; if you point the API at it, make sure the address you use is reachable with those credentials.

### Run the API

```bash
dotnet restore Logbook.sln
dotnet run --project LMS.API --launch-profile http
```

The API listens on `http://localhost:5001` and applies EF Core migrations automatically on startup.

### Run the frontend

```bash
cd LMS.Web
npm install
echo "VITE_API_BASE_URL=http://localhost:5001" > .env.development
npm run dev
```

The dev server runs on `http://localhost:5173`. In Development the API allows any origin; elsewhere only origins in `ApiSettings:AllowedOrigins` are accepted. `npm run typecheck` runs the TypeScript check and `npm run build` produces `dist/`.

---

## API

* Swagger UI is enabled in **Development** only (`SetupSwagger` / `EnableSwagger` in `LMS.API/Configs`).
* Every endpoint requires authentication unless explicitly marked otherwise; access is restricted per role through `[Authorize(Roles = ...)]`.
* Rate limiting returns `429` with a `Retry-After` header.
* SignalR hub: `/hubs/support`.

Controller groups include authentication, users, students, teachers, managers, faculties, courses, tracks, groups, group schedules, lessons, attendance, homework, exams, payments, payment plan types, academic leave, news, marketplace, support, teacher reviews, student comments and dashboard.

---

## Docker

`compose.yaml` defines these services:

| Service | Profile | Notes |
| --- | --- | --- |
| `postgres` | `db` | PostgreSQL 18 |
| `redis` | `db` | Password-protected (`REDIS_PASSWORD` required) |
| `elasticsearch` / `kibana` / `elasticsearch-setup` | `db` | Elastic 9.1, security enabled |
| `api` | `backend` | Built from `LMS.API/Dockerfile`, uses the `shared:<APP_ENV>` base image built from the root `Dockerfile` |
| `admin` | `frontend` | Frontend built from `LMS.Web/Dockerfile`, served by nginx with SPA fallback |

The API image is built on top of a locally built base image, so build that first:

```bash
docker build -t shared:Development .
docker compose --env-file .env.Development --profile backend --profile frontend build
```

The API and frontend containers also need the application settings above in the same `.env.<APP_ENV>` file. This path has not been exercised end to end for this README; the `--profile db` workflow is the one to start with.

---

## Testing

Tests use xUnit and live in `LMS.Tests` (attempt tracking, upload/image helpers, local file storage, password rules, payment validation, queryable extensions).

```bash
dotnet test LMS.Tests
```

There are no frontend tests, and the CI workflows only build and deploy; they do not run the test suite.

---

## Deployment

Two GitHub Actions workflows deploy on pushes to `master` (and manually via `workflow_dispatch`), each triggered only by changes to its own paths.

```text
              push to master
                    │
       ┌────────────┴─────────────┐
       ▼                          ▼
 deploy-api.yml            deploy-frontend.yml
 dotnet publish            npm ci · npm run build
       │                          │
       ▼                          ▼
 Azure App Service         S3 sync (hashed assets cached
 (OIDC login)               immutably, index.html no-cache)
                                  │
                                  ▼
                           CloudFront invalidation
                           (if configured)
```

* The API is published with `dotnet publish` and deployed to an Azure Web App named `lms-api` using OIDC login.
* The frontend is built with Vite (`--mode Production`, API URL from `LMS.Web/.env.Production`), synced to an S3 bucket in `eu-central-1`, and `index.html` is uploaded last so it never references missing bundles.
* In Production the API reads secrets from Azure Key Vault via managed identity when `KeyVaultConfig:KeyVaultUrl` is set, and requires Redis and Blob Storage configuration.

---

## Development Notes

* **Role-free routes.** Frontend URLs such as `/students` or `/groups/:id` are shared by all roles; each page picks its staff, teacher or student variant. Legacy `/Admin/...` and `/Teacher/...` URLs redirect to them.
* **Baku time.** Schedules, deadlines and the reminder job use Baku time through dedicated helpers rather than server-local time.
* **Safe background jobs.** The payment reminder service takes a PostgreSQL advisory lock so scaled-out instances do not send duplicate reminders.
* **Fail-fast configuration.** Missing or weak settings (signing key, Redis or Blob storage outside Development) stop startup instead of degrading silently.
* **Forwarded headers.** `X-Forwarded-*` headers are trusted only from proxies listed in `ApiSettings:KnownProxies` / `KnownNetworks`.

---

## Contact

**Huseyn Hamidov**

* GitHub: [@hhuseyn1](https://github.com/hhuseyn1)
* Project: [hhuseyn1/LMS](https://github.com/hhuseyn1/LMS)

---

## License

LMS is licensed under the **MIT License**.

See the [LICENSE](./LICENSE) file for the full license text.

Copyright (c) 2026 Huseyn Hamidov
