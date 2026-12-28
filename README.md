![](frontend/public/android-chrome-192x192.png)

# Canallas x Madrid

Map of sticker photographs from Rosario Central supporters in Madrid, with an administrator moderation workflow. The live site is [canallasxmadrid.com](https://www.canallasxmadrid.com).

## Architecture

- **Vue 3** is the only browser client.
- **ASP.NET Core 10** is the only application that reads or writes **Cloud Firestore** and **Cloud Storage**.
- **Firebase Authentication** is used so administrators can sign in and obtain ID tokens; the API validates those tokens.
- The Vue app does not import Firestore or Cloud Storage SDKs, and it does not call Google data APIs directly.
- Firestore and Storage security rules deny all client reads and writes.

## Repository layout

| Path | Purpose |
|------|---------|
| `frontend/` | Vue 3, TypeScript, Vite, Tailwind CSS |
| `backend/` | .NET 10 solution (`Canallas.sln`), API, tests |
| `firestore.rules` / `storage.rules` | Deny-all client access rules |

## Prerequisites

- **Node.js** (LTS) and **npm** for the frontend
- **.NET 10 SDK** for the backend (`net10.0`)
- A Firebase / Google Cloud project for local runs

## Local setup

Copy the public frontend example and fill in your own values:

```bash
cp frontend/.env.example frontend/.env
```

Replace the `REPLACE_ME` placeholders in `backend/src/Canallas.Api/appsettings.Development.json`. Keep the reCAPTCHA secret on the server only, for example with [.NET user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets):

```bash
dotnet user-secrets set "Recaptcha:SecretKey" "<your-secret>" --project backend/src/Canallas.Api
```

The API uses Google Application Default Credentials. Set `GOOGLE_APPLICATION_CREDENTIALS` to a local service-account file that is never committed.

## Verify locally

```bash
dotnet build backend/Canallas.sln
dotnet test backend/Canallas.sln
cd frontend && npm install && npm run build
cd frontend && npm run test
```

Frontend dev server:

```bash
cd frontend && npm run dev
```

Backend API:

```bash
dotnet run --project backend/src/Canallas.Api
```

## License

See [LICENSE](LICENSE).
