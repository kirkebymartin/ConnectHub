# ConnectHub

A centralized broker for routing data and documents between municipalities and
registered applications. Each municipality, each application, and each
connection between them is configured in a single database. External systems —
whether calling ConnectHub (sources) or receiving forwarded calls (targets) —
authenticate with a `client_id` + `client_secret` and exchange them for a
**PASETO** access token at a single endpoint in ConnectHub.

## Stack

- **.NET 10** Web API, **EF Core 10**, **SQL Server**
- **PASETO v4.local** (`Paseto.Core`) for inter-system tokens
- **OpenIddict** for the admin SPA login (separate auth scheme from the broker)
- **ASP.NET Core Identity** for users and roles
- **React 18** + **Vite** + **TypeScript** + **Mantine** for the admin UI
- Multi-tenant with a single database (`MunicipalityId` discriminator + EF global query filters)

## Solution layout

```
ConnectHub/
├── ConnectHub.slnx
├── src/
│   ├── ConnectHub.Core/            Entities, enums, base types
│   ├── ConnectHub.Application/     Services (broker engine, transforms), DTOs, abstractions
│   ├── ConnectHub.Infrastructure/  EF Core DbContext + migrations, transport HTTP clients
│   └── ConnectHub.Api/             ASP.NET Core host, OpenIddict, controllers
├── tests/ConnectHub.Tests/
└── web/admin-ui/                   React admin SPA
```

## Core concepts

| Entity              | Role                                                                    |
|---------------------|-------------------------------------------------------------------------|
| `Municipality`      | Tenant. Owns connections and API clients.                               |
| `ApplicationSystem` | Catalog of known systems (SBSYS, Acadre, custom).                       |
| `EndpointDefinition`| Named endpoint exposed by an application system.                        |
| `Connection`        | Per-tenant wiring: source app → target app + transport + credentials.   |
| `IntegrationFlow`   | Per-route mapping inside a connection, incl. JSON transform.            |
| `TransferLog`       | Audit trail for every broker forward.                                   |
| `ApiClient`         | Per-tenant OAuth client registration.                                   |

### PASETO auth flow

Every external system (source *or* target) is registered in ConnectHub as an
`ApiClient` and receives a `client_id` + `client_secret`. To call the broker,
the system exchanges its credentials for a PASETO:

```bash
# 1. Exchange credentials for a PASETO (client_credentials grant)
curl -X POST http://localhost:5000/auth/token \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "grant_type=client_credentials&client_id=chub_xxx&client_secret=…"

# -> { "accessToken": "v4.local.…", "tokenType": "Bearer", "expiresIn": 3600, "scope": "api" }

# 2. Call the broker with the PASETO
curl -X POST http://localhost:5000/api/broker/{connectionId}/cases \
  -H "Authorization: Bearer v4.local.…" \
  -H "Content-Type: application/json" \
  -d '{"subject":"Hello"}'

# 3. (Optional) A target that receives a PASETO from ConnectHub can validate it:
curl -X POST http://localhost:5000/auth/introspect -d "token=v4.local.…"
```

Tokens embed these claims: `sub` (client_id), `municipality_id`, `system_id`,
`iss`, `aud`, `iat`, `exp`, and optional `scopes`. The broker verifies that
the caller's `municipality_id` matches the connection's tenant and that the
caller's `system_id` (if present) matches the connection's source system.

When a connection's target `AuthMethod` is `Paseto`, ConnectHub mints a fresh
PASETO on each outbound call with the target's own client_id as subject — so
the target can identify who is calling and validate the token via
`/auth/introspect`.

> **Key management.** The symmetric key lives in `appsettings.*.json` under
> `Paseto:SymmetricKeyHex` (64 hex chars = 32 bytes). The development key in
> the repo is a placeholder — **rotate it before any non-local use**. For
> targets that want to verify tokens *offline* without hitting ConnectHub,
> switch to PASETO v4.public (Ed25519) and publish the public key via a
> JWKS-style endpoint.

### Broker endpoint

```
POST /api/broker/{connectionId}/{anything}   Authorization: Bearer <PASETO>
```

The request is authenticated, looked up against the connection, optionally
transformed, then forwarded using the target transport. A correlation id is
returned in the `X-Correlation-Id` header.

### Supported transports

- `RestJson` — synchronous REST/JSON
- `WebhookReceive` — the broker endpoint accepts webhooks from a source system
- `WebhookSend` — the broker forwards as a webhook to a target URL

### Supported target auth methods

`None`, `ApiKey`, `BasicAuth`, `Bearer`, `OAuth2ClientCredentials`, `Paseto`.

## Running locally

### Prerequisites

- .NET 10 SDK
- Node.js 20+
- SQL Server LocalDB (or update the connection string in `appsettings.Development.json`)

### First run (backend)

```bash
cd C:\ConnectHub

# Applies migrations on startup and seeds demo data:
dotnet run --project src/ConnectHub.Api
```

The API listens on `http://localhost:5000` (set the URL in
`Properties/launchSettings.json` if you need a different port). Swagger UI is at
`/swagger`.

Default admin user (created by the seeder):

- username: `admin@connecthub.local`
- password: `ChangeMe!123`

Two OAuth clients are seeded automatically:

- `connecthub-admin-spa` (public, auth-code + PKCE, used by the React UI)
- `connecthub-demo-service` (confidential, client credentials, secret `demo-secret-change-me`)

### First run (frontend)

```bash
cd C:\ConnectHub\web\admin-ui
cp .env.example .env.local   # optional
npm install
npm run dev
```

Open http://localhost:5173, click **Sign in**, and log in with the seeded
admin credentials.

## Creating your first integration

1. **Application systems** → add the source system (or pick one of the
   built-ins) and the target system (set its default base URL and auth
   method).
2. **Municipalities** → add the tenant that owns the connection.
3. **API clients** → create a PASETO client for the source system (and, if the
   target is configured with `AuthMethod.Paseto`, for the target too). **Copy
   the secret — it's shown only once.**
4. **Connections → New connection** → pick municipality, source system +
   transport, target system + transport + credentials. If the target uses
   PASETO, put its `clientId` in the credentials JSON: `{"clientId":"chub_…"}`.
5. Open the connection, add one or more **Flows** (source path/method →
   target path/method, with optional JSON transform), then **Activate**.
6. Exchange `client_id` + `client_secret` for a PASETO at `/auth/token` and
   POST to `/api/broker/{connectionId}/…` as shown in the PASETO auth flow
   section above.

## Next steps (not scaffolded)

- Client-credentials OAuth flow for reaching the target system (cache + refresh
  access tokens).
- Encryption-at-rest for `Connection.TargetCredentialsJson` (data-protection
  keys or Azure Key Vault).
- Retry/dead-letter queue for failed transfers.
- Richer transform engine (JSONata/JMESPath) behind the existing
  `JsonTransformer` seam.
- Production signing/encryption certificates for OpenIddict (replace the
  dev-only ephemeral ones in `Program.cs`).
