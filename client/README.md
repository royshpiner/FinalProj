# DASHOP client

DASHOP is an Angular client backed by the ASP.NET Core API in `../server`. Install Node.js 24, npm, and the .NET 11 SDK.

## First run on a machine

From `server/`, trust the local HTTPS certificate and configure .NET User Secrets. Generate the signing key once per machine. Replace the password placeholders with your local demo passwords.

```powershell
dotnet dev-certs https --trust

$keyBytes = New-Object byte[] 64
$random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try { $random.GetBytes($keyBytes) } finally { $random.Dispose() }
dotnet user-secrets set 'AppSettings:Token' ([Convert]::ToBase64String($keyBytes))
dotnet user-secrets set 'DemoUsers:Passwords:admin@example.test' '<demo admin password>'
dotnet user-secrets set 'DemoUsers:Passwords:viewer@example.test' '<demo viewer password>'

dotnet run -- --SeedDemoUsers=true
```

The seeder creates missing demo accounts. Existing accounts keep their current passwords. Runtime users and station releases are stored in local JSON files under `server/App_Data/`. Seed examples are tracked in Git.

## Start both apps

Run the API from `server/`:

```powershell
dotnet run
```

Run Angular from `client/`. Install dependencies with `npm.cmd ci` on a fresh checkout.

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
