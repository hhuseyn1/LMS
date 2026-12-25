# LMS

<p align="center">
  <strong>LMS</strong>
  <br>
  <em>A learning management system for running an educational center: students, groups, schedules, grading and payments.</em>
</p>

<p align="center">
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
* Installment-based payments recorded by staff, with a scheduled reminder job guarded by a database advisory lock.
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
* Payments received at the office are recorded by admins/managers (date and optional note); admins can undo a recorded payment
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
                    │  frontend  (React + Vite)   │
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
                 PostgreSQL   Redis   Local disk (uploads)

        External (optional): OpenAI · SMTP · Elasticsearch (logs)

                 LMS.Domain  (entities, enums, models)
                 is referenced by every backend layer
```

| Project | Responsibility |
| --- | --- |
| `LMS.Domain` | Entities, enums, request/response models, domain exceptions |
| `LMS.Application` | Service interfaces, FluentValidation validators, helpers (deadlines, installment math, Baku time) |
| `LMS.Infrastructure` | Service implementations, `ApplicationDbContext`, entity configurations, migrations, email/PDF/OpenAI integrations, local file storage, background service |
| `LMS.API` | Controllers, SignalR hubs (support chat, live quizzes), authentication, rate limiting, CORS, Swagger, middleware, startup wiring |
| `frontend` | React SPA |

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
* OpenAI SDK, MailKit, QuestPDF
* Serilog (console, plus an optional Elasticsearch sink)

### Frontend

* React 19, TypeScript, Vite
* Tailwind CSS 4
* React Router 7, TanStack Query, React Hook Form
* `@microsoft/signalr`, i18next, lucide-react

### Data & Infrastructure

* PostgreSQL (Docker image `postgres:18`)
* Redis (distributed cache, SignalR backplane, login attempt tracking)
* Elasticsearch 9.1 and Kibana 9.1 for centralized logs (optional)
* Uploads stored on local disk (public files in `backend/LMS.API/wwwroot/uploads`, private files in `backend/LMS.API/App_Data/private`)

### Testing

* xUnit, EF Core InMemory provider

### DevOps

* Docker and Docker Compose

---

## Project Structure

```text
LMS/
├── backend/                 # .NET solution
│   ├── LMS.API/             # Web API host: Controllers, Hubs, Configs, Middlewares
│   ├── LMS.Application/     # Interfaces, validators, helpers
│   ├── LMS.Domain/          # Entities, enums, models, exceptions
│   ├── LMS.Infrastructure/  # Services, DbContext, configurations, migrations
│   ├── LMS.Tests/           # xUnit tests
│   ├── Dockerfile           # "shared" base image used by the API image build
│   └── LMS.sln
├── frontend/                # React + TypeScript SPA, see frontend/README.md
│   └── .env.Example         # template for frontend/.env.Local
├── compose.yaml             # PostgreSQL, Redis, Elasticsearch, Kibana, API, frontend
├── .env.Example             # template for .env.Local (backend + Docker)
├── LICENSE
└── README.md
```

Frontend layout (`frontend/src`): `api/` (one typed module per API area), `app/` (router, providers, navigation), `components/ui` (component library), `features/` (one folder per domain area), `hooks/`, `i18n/`, `lib/`.

---

## Getting Started

### Prerequisites

* [.NET 10 SDK](https://dotnet.microsoft.com/)
* [Node.js](https://nodejs.org/) 22 (same version as the frontend Dockerfile)
* [Docker](https://www.docker.com/) with Compose, for the local PostgreSQL / Redis / Elasticsearch services
* Git

### Clone

```bash
git clone https://github.com/hhuseyn1/LMS.git
cd LMS
```

### 1. Create your local environment files

Only the templates (`.env.Example`) are committed. Real values live in `.env.Local`, which is git-ignored, so each developer creates their own copy:

```bash
cp .env.Example .env.Local
cp frontend/.env.Example frontend/.env.Local
```

Then open both files and fill in the values. In the root `.env.Local` set `APP_ENV=Local`, which names the containers and images. Compose reads the file through `--env-file`.

| Variable | What to put there |
| --- | --- |
| `POSTGRES_TCP_PORT`, `REDIS_TCP_PORT`, `ELASTIC_TCP_PORT`, `KIBANA_HTTP_PORT`, `API_HTTP_PORT`, `ADMIN_HTTP_PORT` | Free ports on your machine, for example `5432`, `6379`, `9200`, `5601`, `8080`, `8081` |
| `POSTGRES_DIRECTORY`, `ELASTICSEARCH_DIRECTORY` | Local folders for the container data, for example `./.data/postgres` |
| `POSTGRES_PASSWORD`, `REDIS_PASSWORD` | Any strong passwords of your own |
| `ELASTIC_PASSWORD`, `KIBANA_SYSTEM_PASSWORD` | Required by `compose.yaml` for the `db` profile |
| `AuthenticationSettings__Issuer`, `__Audience` | Any value, for example `lms-local` |
| `AuthenticationSettings__SigningKey` | Random string, at least 32 characters (`openssl rand -base64 48`) |
| `AuthenticationSettings__AccessTokenExpiresInMinutes`, `__RefreshTokenExpiresInDays` | `15` and `7` |
| `ApiSettings__PostgresConnectionString` | `Host=localhost;Port=<POSTGRES_TCP_PORT>;Database=lms;Username=postgres;Password=<POSTGRES_PASSWORD>` (use `Host=postgres;Port=5432` when the API runs in Docker) |
| `RedisSettings__ConnectionString` | `localhost:<REDIS_TCP_PORT>,password=<REDIS_PASSWORD>`; optional when the API runs in Development |
| `ApiSettings__ElasticsearchBaseAddress` | Optional. Leave empty to log to the console only |
| `ApiSettings__AllowedOrigins__0`, `__1` | Frontend origins allowed by CORS outside Development, for example `http://localhost:5173` |
| `AllowedHosts` | Optional. Host names the API answers to, separated by `;`, for example `api.example.com` |
| `ApiSettings__KnownProxies__0`, `ApiSettings__KnownNetworks__0` | Address or CIDR range of the HTTPS proxy in front of the API, see [Docker](#docker) |
| `PUBLIC_API_URL` | API address browsers use, built into the frontend image. Defaults to `http://localhost:<API_HTTP_PORT>` |
| `OpenAISettings__*`, `EmailSettings__*` | Optional. Only needed for AI ticket categorization and email reminders |
| `VITE_API_BASE_URL` (in `frontend/.env.Local`) | API address, for example `http://localhost:5001` |

Never commit `.env.Local`.

### 2. Start the data services

```bash
docker compose --env-file .env.Local --profile db up -d
```

The `db` profile starts PostgreSQL, Redis, Elasticsearch, Kibana and a one-shot job that sets the Kibana service password. Ports are bound to `127.0.0.1`. If you only need the database, start just `postgres` (and optionally `redis`):

```bash
docker compose --env-file .env.Local --profile db up -d postgres redis
```

### 3. Run the API

`dotnet run` does not read `.env` files by itself, so export the variables into the shell first (wrap values that contain spaces in quotes, for example `EmailSettings__SenderName="LMS Center"`):

```bash
set -a; source .env.Local; set +a
dotnet restore backend/LMS.sln
dotnet run --project backend/LMS.API --launch-profile http
```

The API listens on `http://localhost:5001`, runs in the `Development` environment, and applies EF Core migrations automatically on startup. Swagger is available at `http://localhost:5001/swagger`. To seed demo data on first start, also export `ApiSettings__SeedDemoData=true`.

Demo accounts created by the seed (Development only, empty database only; never use them on a real server):

| Role | Email | Password |
| --- | --- | --- |
| Admin | `admin@lms.net` | `Admin12345!` |
| Manager | `manager1@lms.net`, `manager2@lms.net` | `Manager123!` |
| Teacher | `teacher1@lms.net` … `teacher4@lms.net` | `Teacher123!` |
| Student | `student1@lms.net` … `student9@lms.net`, plus named students such as `name.surname@lms.net` | `Student123!` |

### 4. Run the frontend

```bash
cd frontend
npm install
npm run dev -- --mode Local
```

`--mode Local` makes Vite read `frontend/.env.Local`. The dev server runs on `http://localhost:5173`. In Development the API allows any origin; elsewhere only origins in `ApiSettings:AllowedOrigins` are accepted. `npm run typecheck` runs the TypeScript check.

### Configuration reference

`backend/LMS.API/appsettings.json` only holds empty placeholders; every value comes from environment variables (`Section__Key`, array items as `Section__Key__0`).

| Setting | Notes |
| --- | --- |
| `ApiSettings:PostgresConnectionString` | Required |
| `AuthenticationSettings:Issuer`, `Audience`, `SigningKey` | Required; signing key must be at least 32 characters |
| `RedisSettings:ConnectionString` | Optional in Development, required otherwise |
| `ApiSettings:ElasticsearchBaseAddress` | Optional; logs go to the console when empty |
| `ApiSettings:AllowedOrigins` | CORS origins outside Development |
| `ApiSettings:KnownProxies`, `KnownNetworks` | Proxies whose `X-Forwarded-*` headers are trusted. The API logs a warning when both are empty outside Development |
| `AllowedHosts` | Host names the API answers to; any when empty |
| `EmailSettings`, `OpenAISettings` | Needed for the corresponding features |
| `ApiSettings:SeedDemoData` | When `true` in Development, seeds demo data on startup |

---

## API

* Swagger UI is enabled in **Development** only (`SetupSwagger` / `EnableSwagger` in `backend/LMS.API/Configs`).
* Every endpoint requires authentication unless explicitly marked otherwise; access is restricted per role through `[Authorize(Roles = ...)]`.
* Rate limiting returns `429` with a `Retry-After` header.
* SignalR hubs: `/hubs/support`, `/hubs/quiz`.

Controller groups include authentication, users, students, teachers, managers, faculties, courses, tracks, groups, group schedules, lessons, attendance, homework, exams, payments, payment plan types, academic leave, news, marketplace, support, teacher reviews, student comments and dashboard.

---

## Docker

`compose.yaml` defines these services:

| Service | Profile | Notes |
| --- | --- | --- |
| `postgres` | `db` | PostgreSQL 18 |
| `redis` | `db` | Password-protected (`REDIS_PASSWORD` required) |
| `elasticsearch` / `kibana` / `elasticsearch-setup` | `db` | Elastic 9.1, security enabled |
| `api` | `backend` | Built from `backend/LMS.API/Dockerfile`, uses the `shared:<APP_ENV>` base image built from `backend/Dockerfile` |
| `admin` | `frontend` | Frontend built from `frontend/Dockerfile`, served by nginx as a normal user, with SPA fallback |

The API image is built on top of a locally built base image, so build that first:

```bash
docker build -t shared:Local backend
docker compose --env-file .env.Local --profile backend --profile frontend build
```

The API container also needs the application settings above in the same `.env.Local` file. It receives only the variables listed under `api` → `environment` in `compose.yaml`, so add a line there for any other setting, for example a third `ApiSettings__AllowedOrigins__2`. This path has not been exercised end to end for this README; the `--profile db` workflow is the one to start with.

### HTTPS proxy

The API and frontend ports listen on `127.0.0.1` only, so put an HTTPS proxy (such as Caddy or nginx) on the same host. For the API it must:

* set `X-Forwarded-For` and `X-Forwarded-Proto`, replacing any value the client sent;
* pass WebSocket upgrades for `/hubs`;
* be listed in `ApiSettings__KnownProxies__0`. Requests from the Docker host reach the container from the gateway of its network, which this prints:

```bash
docker inspect -f '{{range .NetworkSettings.Networks}}{{.Gateway}}{{end}}' Local-lms.api
```

The gateway can change when the network is recreated. `ApiSettings__KnownNetworks__0` accepts a range such as `172.20.0.0/16` instead.

---

## Testing

Tests use xUnit and live in `backend/LMS.Tests` (attempt tracking, upload/image helpers, local file storage, password rules, payment validation, queryable extensions).

```bash
dotnet test backend/LMS.Tests
```

There are no frontend tests and no CI workflow.

NuGet versions are locked in `packages.lock.json` files. Restoring updates them when a package changes, so commit them together with the project file.

---

## Development Notes

* **Role-free routes.** Frontend URLs such as `/students` or `/groups/:id` are shared by all roles; each page picks its staff, teacher or student variant. Legacy `/Admin/...` and `/Teacher/...` URLs redirect to them.
* **Baku time.** Schedules, deadlines and the reminder job use Baku time through dedicated helpers rather than server-local time.
* **Safe background jobs.** The payment reminder service takes a PostgreSQL advisory lock so scaled-out instances do not send duplicate reminders.
* **Fail-fast configuration.** Missing or weak settings (signing key, Redis outside Development) stop startup instead of degrading silently.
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
