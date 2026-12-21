# Code guide

This guide is for any developer who joins the project. Read it once, then use it as a checklist.

## 1. How the app is organised

```
app/src/app/
  core/               Logic with no screen: API calls, login, cart, live updates, languages
    i18n/             en.ts + hi.ts (all texts), I18nService, `t` pipe
    api.service.ts    Every call to the server lives here, one method per endpoint
    auth.service.ts   Login state (token + user), stored on the phone
    cart.service.ts   Shopping cart
    realtime.service.ts  SignalR live updates
    models.ts         TypeScript shapes of the data the API sends
  pages/<name>/       One folder per screen: <name>.page.ts (logic), .html (markup), .scss (styles)
  shared/<name>/      One folder per small reusable part: <name>.component.ts, .html, .scss
  app.routes.ts       Which URL opens which page (and who may open it)
app/src/theme/        Colours and Ionic theme (variables.scss)
app/src/environments/ Settings: API address, feature switches
api/GaonBazaar.Api/
  Controllers/        HTTP endpoints. Keep them thin.
  Services/           Rules and helpers (OrderRules = who may change an order status, TokenService, ApiError)
  Models/             Database tables as C# classes
  Data/               EF Core database context
  Hubs/               SignalR (live updates)
sql/schema.sql        Database tables
```

## 2. How data flows

```
Page (component)  ->  ApiService  ->  API Controller  ->  SQL Server
      ^                                    |
      +------- signals (state) <-----------+
```

- A page holds its state in **signals** (`loading`, `error`, `shops`, ...). The template reads them, for example `shops()`.
- Values calculated from other values use **computed()** (for example `visibleShops`). Never copy data by hand into a second variable.
- Pages call `ApiService`, never `HttpClient` directly.
- Form fields use `[(ngModel)]` with plain properties. Everything else uses signals.
- Every page follows the same pattern: `loading` + `error` signals, a `load...()` method, and `<app-load-state>` in the template.

## 3. Rules

1. **No text typed into templates or code.** Every text the user sees goes into `core/i18n/en.ts` and `hi.ts` and is shown with the `t` pipe: `{{ 'home.todayShops' | t }}`. Values go in `{braces}`: `{{ 'cart.bar' | t: { count: 3, total: 120 } }}`.
2. **Keys are type-checked.** A typo in a key, or a key missing in `hi.ts`, fails the build.
3. **No colour codes in components.** Use CSS variables from `theme/variables.scss` (`var(--ion-color-primary)`, `var(--gb-text-soft)`). Change a colour once, it changes everywhere.
4. **Money and stock rules live on the server.** The app shows prices but the API recalculates them. Never trust the app.
5. **Order status changes go through `OrderRules.cs`.** The app never decides what is allowed.
6. **Secrets never go in git.** Use Azure app settings (`ConnectionStrings__Default`, `Jwt__Key`).
7. Small files, small functions, a short comment on every class saying what it is for.

## 4. Languages (Hindi and English)

- The chosen language is saved on the phone (`gb_lang`). The first start is Hindi.
- Texts: `core/i18n/en.ts` (the list of keys) and `core/i18n/hi.ts` (same keys in Hindi).
- **Add a new text:** add the key to `en.ts`, then to `hi.ts`. Use it with the `t` pipe.
- **Add a new language** (for example Marathi): create `mr.ts` with type `Translations`, add it to `DICTIONARIES` and the `Lang` type in `i18n.service.ts`, and add a button in `shared/lang-switch/lang-switch.component.html`.
- Dates use the Angular `date` pipe with the current language: `{{ value | date: 'd MMM' : undefined : i18n.lang() }}`.

### Error messages

The API never sends text that the user must read. It sends a code:

```json
{ "code": "SHOP_CLOSED", "error": "This shop is closed right now", "args": null }
```

The app shows `error.SHOP_CLOSED` from the translation files. To add an error:

1. In the API return `ApiError.Of("NEW_CODE", "English message for developers")`.
2. Add `'error.NEW_CODE'` to `en.ts` and `hi.ts`.

## 5. Adding a screen

1. Create a folder `pages/something/` with three files: `something.page.ts` (logic, class name ends with `Page`, uses `templateUrl` and `styleUrl`), `something.page.html` (markup) and `something.page.scss` (styles). Never put HTML or CSS inside the `.ts` file.
2. Add the route in `app.routes.ts` with `loadComponent: () => import('./pages/something/something.page')` (use `authGuard` or `roleGuard`).
3. Add all texts to `en.ts` and `hi.ts`.
4. Load data with `ApiService`, keep state in signals, use `<app-load-state>`.

## 6. Commands

Run these inside `app/`:

| Command | What it does |
|---|---|
| `npm ci` | Install packages |
| `npx ng build` | Build the web app (output in `dist/app/browser`) |
| `npm run lint` | Check code rules (must pass) |
| `npm run format` | Format code with Prettier |
| `npx cap sync android` | Copy the web app into the Android project |

Run these inside `api/GaonBazaar.Api/`:

| Command | What it does |
|---|---|
| `dotnet build` | Build the API |
| `dotnet run` | Run the API (Swagger page at /swagger in development) |

## 7. Not done yet (see README)

Razorpay payment, home delivery with riders, real SMS, photo upload, push notifications, admin web panel, automated tests.
