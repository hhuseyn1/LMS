# LMS frontend

React 19 + TypeScript + Vite + Tailwind CSS 4 single-page app for the LMS API. See the [root README](../README.md) for the full local setup.

## Run locally

```bash
cp .env.Example .env.Local   # then set VITE_API_BASE_URL, e.g. http://localhost:5001
npm install
npm run dev -- --mode Local  # http://localhost:5173, reads .env.Local
```

| Command | What it does |
| --- | --- |
| `npm run dev -- --mode Local` | Dev server with hot reload, API address from `.env.Local` |
| `npm run typecheck` | TypeScript check |
| `npm run build` | Type check and production build into `dist/` |
| `npm run preview` | Serves the built `dist/` locally |

`VITE_API_BASE_URL` selects the API. The dev server defaults to `http://localhost:5001`; a build stops with an error when it is not set, so pass it as an environment variable: `VITE_API_BASE_URL=https://api.example.com npm run build`.

## Docker

```bash
docker build --build-arg VITE_API_BASE_URL=https://api.example.com -t lms-frontend .
```

The image serves `dist/` with nginx as a normal user on port 8080 (SPA fallback and security headers from `nginx.conf` and `security-headers.conf`). `compose.yaml` builds it as the `admin` service under the `frontend` profile.

## Structure

- `src/app`: router, providers, navigation config, legacy URL redirects
- `src/api`: one typed module per API area; all HTTP goes through `lib/http.ts`
- `src/lib`: HTTP client (token refresh, camelCase), dates (Baku time), formatting
- `src/components/ui`: design system; `src/components/layout`: app shell
- `src/features`: auth, dashboard, students, groups, attendance, homework, exams, quizzes,
  payments, support (SignalR chat), news, catalog, ...
- `src/hooks`: `useAppMutation`, `useTableState`, `useTabParam`, `useDebouncedValue`
- `src/i18n`: English, Russian and Azerbaijani translations
- `src/styles`: Tailwind theme tokens (light and dark)
- `src/types`: shared API model types

Routes are role-free (`/students`, `/groups/:id`); each screen picks the variant for the
signed-in role. Old `/Admin/...` and `/Teacher/...` URLs redirect to the new ones.
