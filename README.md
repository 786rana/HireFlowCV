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

Development admin login (from `appsettings.Development.json`): `admin@hireflow.local` / `Admin#12345`. Change it before any shared deployment.

## What is in the MVP

- Register and log in as a job seeker or employer; admin is seeded. Roles are enforced on the server.
- CV builder (summary, experience, education, skills), save and edit, print or save as PDF from the browser.
- CV checker: rule-based keyword match against a job description (no AI cost).
- Job search with title, location, type, experience, salary and remote filters; apply with a saved CV (one application per job); status tracking.
- Employer: company profile, post, publish and close jobs, review applicants, change status, view CV.
- Admin: stats, verify or block employers, remove jobs, block users. Jobs of an unverified employer wait for review.

## Not built yet

Email verification and sending (reset tokens are logged in development), Google sign-in, server-side PDF, CV file upload (PDF or DOCX), saved jobs, AI features, payments, mobile app.
