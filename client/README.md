# DASHOP client

DASHOP is an Angular client backed by the ASP.NET Core API in `../server`. For local development, install Node.js 24, npm, the .NET 11 SDK, and Docker Desktop. For the full Docker setup, see the [root README](../README.md#run-the-compose-stack).

## First run on a machine

Start the local development MySQL container from the repository root. It has its own volume and exposes port 3307 on your machine.

```powershell
docker compose -p dashop-local-dev -f docker-compose.yml -f docker-compose.dev.yml up -d --wait dashop-db
```

The API also uses Kafka at `localhost:9092` and Redis at `localhost:6379`. If the regular Compose stack is running, those services can supply both dependencies. Otherwise start them from the root with `docker compose up -d kafka redis`.

From `server/`, trust the local HTTPS certificate and configure .NET User Secrets. Generate the signing key once per machine. Replace the password placeholders with your local demo passwords.

```powershell
dotnet dev-certs https --trust

$keyBytes = New-Object byte[] 64
$random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try { $random.GetBytes($keyBytes) } finally { $random.Dispose() }
dotnet user-secrets set 'AppSettings:Token' ([Convert]::ToBase64String($keyBytes))
dotnet user-secrets set 'DemoUsers:Passwords:admin@example.test' '<demo admin password>'
dotnet user-secrets set 'DemoUsers:Passwords:viewer@example.test' '<demo viewer password>'
dotnet user-secrets set 'ConnectionStrings:MySql' 'Server=127.0.0.1;Port=3307;Database=dashop;User ID=dashop;Password=dashop-dev-db'

dotnet run --launch-profile https -- --MigrateDatabase=true --SeedDemoUsers=true
```

The migration command reads legacy JSON in `server/App_Data/` on the first run against this database. It imports users, user activity, and release history, or generates demo accounts if the user file is absent. Existing accounts keep their current passwords. The local development database is separate from the database used by the full Compose application. Use the configured MySQL password in the connection string if you set `DASHOP_MYSQL_PASSWORD`.

## Start both apps

Run the API from `server/`:

```powershell
dotnet run --launch-profile https
```

Run Angular from `client/`. Install dependencies with `npm.cmd ci` on a fresh checkout. If the Compose web container already uses port 4200, run `docker compose stop web` from the root before starting Angular.

```powershell
$env:NODE_USE_SYSTEM_CA = '1'
npm.cmd start
```

Open [DASHOP](http://localhost:4200/login). Angular proxies `/api/` to `https://localhost:7043`. For a `502`, confirm that the API is listening on that address and that the development certificate is trusted by Node.js.

## Verify and build

From `client/`:

```powershell
npm.cmd test -- --watch=false
npm.cmd run build
```

From `server/`, run `dotnet build`. To smoke-test the app, sign in as the demo admin, release a synthetic station from **Blocked Endpoints**, and verify that it appears under **Temporarily Released Endpoints**. The demo viewer can read the station lists.

To verify session persistence, open **Admin** as the demo admin and reload. The Users page should reopen with the same account. Click **Sign out**, then try to open `/admin/users` again. DASHOP should take you to the login page. The browser session expires after 30 minutes.

## Generate Angular files

From `client/`, use the project’s installed CLI:

```powershell
npm.cmd run ng -- generate component features/example
npm.cmd run ng -- generate service features/example/example-api
```
