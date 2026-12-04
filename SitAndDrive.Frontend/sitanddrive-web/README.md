# Sit & Drive – web application

Angular 21 frontend of Sit & Drive, a car rental application (Angular Material, feature modules with lazy loading).

## Run

```bash
npm ci
npx ng serve                          # Development: API at https://localhost:7260
npx ng serve --configuration testing  # Testing: API at http://localhost:5177
```

Open http://localhost:4200. The backend must run first (see the README in the repository root).

## Environments

| File | Used by | API address |
|---|---|---|
| `src/environments/environment.development.ts` | `ng serve` | `https://localhost:7260` |
| `src/environments/environment.testing.ts` | `--configuration testing` | `http://localhost:5177` |
| `src/environments/environment.ts` | `ng build` (production) | set before a real deployment |

The files hold only public values (the API address), never secrets.

## Build and tests

```bash
npx ng build
npx ng test --watch=false
```

## Structure

- `src/app/modules/` – feature modules loaded on demand: `public` (landing page), `auth`, `cars`, `my-reservations`, `reservations`, `dashboard`, `exchange-rates`, `settings`
- `src/app/components/` – shared components (confirmation dialog, invoice panel)
- `src/app/services/` – API calls and app services (auth, notifications, theme)
- `src/app/validators/` – form rules shared by all forms, the same as the backend validators
- `src/app/guards/` – route guards (visitor, customer, admin)
