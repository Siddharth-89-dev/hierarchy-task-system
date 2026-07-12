# Hierarchical Daily Reporting & Task Management System

A working scaffold for the system: React SPA + ASP.NET Core Web API + SQL Server,
with an automatic **Department + Designation + Rank** reporting chain.

```
HierarchyTaskSystem/
├── backend/TMS.API/        ASP.NET Core 8 Web API
└── frontend/client/        React (Vite) SPA
```

## How the hierarchy works

- **Rank** is the org-wide seniority scale (`Level`: 1 = most senior, e.g. Director).
- **Designation** is a job title mapped to a Rank (many designations can share a Rank).
- **Employee** belongs to a **Department**, holds a **Designation** (which sets their Rank),
  and has a `ManagerId` pointing at another Employee.
- `HierarchyService.ResolveManagerAsync()` auto-picks the closest more-senior employee
  **in the same department** as an employee's manager. HR can still override it manually.
- Task assignment, daily-report review, and rating submission are all gated by
  `HierarchyService.IsSeniorOfAsync()` — you can only act on people in your own
  subordinate tree.
- Monthly ratings blend an **auto-score** (task completion 50% + on-time delivery 30% +
  daily report consistency 20%) with an optional **manager score** (60/40 blend once submitted).

## Backend setup

Requires .NET 8 SDK and SQL Server (or `sqlserver` Docker image).

```bash
cd backend/TMS.API
dotnet restore
# update appsettings.json connection string + Jwt:Key first
dotnet ef migrations add InitialCreate   # requires dotnet-ef tool: dotnet tool install --global dotnet-ef
dotnet run
```

On first run in the `Development` environment, `Program.cs` auto-applies migrations and
seeds a demo Engineering department (5 employees, ranks Director → Executive) via
`Data/DbInitializer.cs`. All seeded accounts use password `Passw0rd!`
(e.g. `anita.sharma@company.com`).

Swagger UI is available at `/swagger` once running.

## Running the tests

`backend/TMS.API.Tests` is an xUnit project covering the two pieces of logic that matter
most — the hierarchy resolution and the rating formula — against an EF Core in-memory
database (no SQL Server needed to run these):

```bash
cd backend
dotnet test
```

Covers: closest-senior resolution, department-boundary isolation, designation-order
tie-breaks, upward/downward chain walks, `IsSeniorOfAsync`/`CanAssignTaskAsync`
direction checks, hierarchy recalculation when someone new joins mid-chain, and the
auto-score weighting (including the manager-score 60/40 blend).

## Frontend setup

Requires Node.js 18+.

```bash
cd frontend/client
npm install
cp .env.example .env   # point VITE_API_BASE_URL at your backend
npm run dev
```

Visit `http://localhost:5173` and sign in with a seeded account.

## What's implemented vs. what's a starting point

**Implemented and working end-to-end:**
- Department / Rank / Designation reference data + seed
- Employee CRUD with auto-resolved manager chain, org chart endpoint
- Task assignment restricted to your subordinate tree, status updates
- Daily report submission + senior review
- Monthly rating auto-computation + manager override, team rating view
- JWT auth (login only — see below)

**Left for you to extend (intentionally out of scope for a first scaffold):**
- Employee self-service password reset / invite-by-email flow
- Pagination/filtering on list endpoints (fine for demo data volumes as-is)
- Notifications (e.g. task assigned, report overdue)
- Docker Compose for one-command local spin-up
- Integration/controller-level tests (current tests cover the service layer only)

## Tech stack (as specified)
- Frontend: React SPA, Axios for HTTP
- Backend: ASP.NET Core Web API (.NET 8), JWT auth, EF Core
- Database: SQL Server via EF Core migrations
