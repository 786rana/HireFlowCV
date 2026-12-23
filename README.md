# HireFlow

Web MVP of the HireFlow job and CV platform: ASP.NET Core Web API + SQL Server (`api/`) and an Angular app (`web/`).

## Run

Requires .NET 10 SDK, Node 22 and SQL Server LocalDB.

```powershell
# API: http://localhost:5220 (Swagger at /swagger). Creates the database and an admin on first run.
cd api\HireFlow.Api
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --no-launch-profile --urls http://localhost:5220

# Web: http://localhost:4200
cd web
npm install
npx ng serve
```

AI suggestions in the CV editor need an OpenAI API key. The CV text being improved is sent to OpenAI. Set the key once, then restart the API:

```powershell
dotnet user-secrets set "OpenAI:ApiKey" "<your key>" --project api\HireFlow.Api
```

Development admin login (from `appsettings.Development.json`): `admin@hireflow.local` / `Admin#12345`. Change it before any shared deployment.

## What is in the MVP

- Register and log in as a job seeker or employer; admin is seeded. Roles are enforced on the server.
- CV builder (summary, experience, education, skills), save and edit, server-generated PDF download.
- CV checker: upload a PDF or DOCX (up to 5 MB, read in memory and not stored) or paste text, then get a rule-based keyword match against a job description (no AI cost). Scanned or image-only PDFs are not supported.
- Job search with title, location, type, experience, salary and remote filters; save jobs for later; apply with a saved CV (one application per job); status tracking.
- Employer: company profile, post, publish and close jobs, review applicants, change status, view CV.
- Admin: stats, verify or block employers, remove jobs, block users. Jobs of an unverified employer wait for review.

## Not built yet

Email verification and sending (reset tokens are logged in development), Google sign-in, AI scoring in the CV checker, payments, mobile app.
