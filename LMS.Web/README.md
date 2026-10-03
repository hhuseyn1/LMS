# LMS.Web

React + TypeScript + Vite + Tailwind frontend for the LMS API. Replaces the Blazor `LMS.Admin` app (deployed to S3/CloudFront by `.github/workflows/deploy-frontend.yml`).

    npm install
    npm run dev        # http://localhost:5173, API from .env.development
    npm run typecheck
    npm run build      # outputs dist/, API from .env.production

`VITE_API_BASE_URL` selects the API. Docker: `docker build -t lms-web .` (nginx with SPA fallback).

## Structure

- `src/app` router, providers, navigation config, legacy URL redirects
- `src/api` one typed module per API area; all HTTP goes through `lib/http.ts`
- `src/lib` http client (token refresh, camelCase), dates (Baku time), formatting
- `src/components/ui` design system; `components/layout` app shell
- `src/features` auth, dashboard, students, groups, attendance, homework, exams,
  payments, support (SignalR chat), news, catalog, ...
- `src/hooks` useAppMutation, useTableState, useTabParam

Routes are role-free (`/students`, `/groups/:id`); each screen picks the variant for the
signed-in role. Old `/Admin/...`, `/Teacher/...` URLs redirect to the new ones.
