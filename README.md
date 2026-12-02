# Focus Flow

Focus Flow is a study-productivity web app built around tasks, Pomodoro focus
sessions, study teams, shared session rooms, a personal library and a weekly
dashboard. It is an ASP.NET Core 11 N-tier application with a vanilla
HTML/CSS/JavaScript front end, SQL Server, JWT authentication and SignalR.

## Stack

- **Presentation (PL):** ASP.NET Core 11 MVC controllers, static files in
  `FocusFlow.PL/wwwroot`, SignalR hubs, JWT bearer authentication, Serilog.
- **Business (BLL):** services, DTOs, validation, timer/ranking rules, email
  queue, background timer worker. References DAL only.
- **Data (DAL):** EF Core 11 entities, `AppDbContext`, repositories, UnitOfWork,
  SQL Server migrations. No reference to BLL or PL.
- **Tests:** xUnit + EF Core InMemory.
- **Database:** SQL Server, database `FocusFlowDb`.

The dependency direction is strict: **PL → BLL → DAL**. PL never references DAL
types, and DTOs are the only contracts crossing the PL/BLL boundary.

## Repository layout

```V
FocusFlow.sln
global.json                     # pins .NET SDK 11.0.100
FocusFlow.DAL/                  # entities, DbContext, repositories, migrations
FocusFlow.BLL/                  # services, DTOs, validators, background workers
FocusFlow.PL/                   # controllers, hubs, middleware, wwwroot
FocusFlow.Tests/                # xUnit tests
docs/                           # requirements, API, schema and design documents
ASSUMPTIONS.md                  # decisions, conflicts and deviations
README.md
```

## Prerequisites

- .NET SDK **11.0.100** (or a compatible 11.0 SDK; `global.json` pins 11.0.100).
- SQL Server reachable as `localhost` with Windows authentication, or a modified
  connection string.
- `dotnet-ef` tool if you want to create/apply migrations:
  `dotnet tool install --global dotnet-ef --version 11.*`

The default connection string in `FocusFlow.PL/appsettings.json` is:

```
Server=localhost;Database=FocusFlowDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
```

## Run it

```powershell
# 1. Restore and build
dotnet build FocusFlow.sln

# 2. Create/update the database (run from the repository root)
dotnet ef database update --project FocusFlow.DAL --startup-project FocusFlow.PL

# 3. Start the web app
dotnet run --project FocusFlow.PL --launch-profile http
```

Open <http://localhost:5080>. The `http` launch profile sets
`ASPNETCORE_ENVIRONMENT=Development`.

### First account

1. Sign up at `/signup.html`.
2. In Development, if SMTP is not configured, the verification email is written to
   `FocusFlow.PL/uploads/dev-emails/`. Open the newest `.html` file and follow the
   link (or copy the `token` query value to `/verify.html?token=...`).
3. Log in. The JWT is stored by the front end and sent as
   `Authorization: Bearer ...`.

### Configuration and secrets

`appsettings.json` contains no secrets. In Development:

- An empty `Jwt:Key` causes the app to generate a key once at
  `FocusFlow.PL/uploads/.dev-jwt-key`. The file is git-ignored.
- An empty `Smtp:Host` uses the HTML file fallback described above.
- Uploaded files live under `FocusFlow.PL/uploads/` (also git-ignored).

For production, override at least:

```
Jwt__Key=<at-least-32-random-characters>
Jwt__Issuer=FocusFlow
Jwt__Audience=FocusFlow
ConnectionStrings__Default=<sql-server-connection-string>
Smtp__Host=<smtp-host>
Smtp__Port=587
Smtp__User=<smtp-user>
Smtp__Password=<smtp-password>
Smtp__From=no-reply@your-domain
App__BaseUrl=https://your-domain
```

Use user-secrets or environment variables; do not commit them.

## Tests

```powershell
dotnet test FocusFlow.sln
```

The suite covers:

- Pomodoro timer advance, long break after four cycles, pause/resume, skip break,
  normal mode and multi-phase advancement.
- Competition ranking with ties and gaps.
- Session close cumulative team totals and leaderboard updates.
- Team ownership transfer on leave and on account deletion, plus team deletion
  when the owner is the last member.
- Duplicate join requests and closed-vs-open invite behavior.
- Host transfer when a host leaves a team session.
- Goal progress and the Saturday-based weekly window.
- JWT expiry and email-verification token expiry.
- Duplicate signup, unverified login and wrong-password login.
- Box-edit authorization (only the box owner can check their tasks).

All tests use EF Core InMemory and a no-op transaction wrapper so the same BLL
services run without a SQL Server instance.

## Main features

| Area | What is implemented |
|---|---|
| Auth | Signup, email verification, resend, login, forgot/reset password, change password, JWT, rate limiting |
| Tasks | CRUD, priority, due date, done toggle, filters, grouping on the client |
| Solo focus | Start/continue a session, authoritative Pomodoro/normal timer, personal focus box, results |
| Dashboard | Daily/weekly goal rings, weekly chart, open-task count, library count, team progress |
| Teams | Create, search, open/closed access, invite links, join requests, accept/reject, leave, owner controls |
| Team room | Members, leaderboard, chat history, live chat via TeamHub, shared team tasks |
| Team session | One active session per team, notifications, participant boxes, shared box, host controls, host transfer, close results, live leaderboard |
| Library | Upload with progress, list, download, rename, delete, ownership checks |
| Profile | Account details, avatar upload, password change, account deletion |
| Notifications | In-app notification list, unread badge, mark one/all read, real-time notification events |

## API and real-time contracts

The REST routes, request/response shapes, SignalR method names and event names are
implemented from `docs/API.md`. In summary:

- REST under `/api/auth`, `/api/tasks`, `/api/goals`, `/api/dashboard`,
  `/api/sessions`, `/api/teams`, `/api/library`, `/api/profile`,
  `/api/notifications`.
- SignalR hubs: `/hubs/session` and `/hubs/team`.
- Session events: `RoomState`, `ParticipantJoined`, `ParticipantLeft`,
  `BoxChanged`, `SharedBoxChanged`, `TimerState`, `PhaseChanged`, `HostChanged`,
  `SessionClosed`, `MessageReceived`.
- Team events: `MessageReceived`, `MemberJoined`, `MemberLeft`,
  `JoinRequestReceived`, `LeaderboardUpdated`, `SessionStarted`,
  `SessionClosed`, `NotificationReceived`.
- Hub methods return `{ ok, error? }`; hub authorization uses the JWT
  `access_token` query string.

## Database

- 14 application tables: `Users`, `UserTokens`, `Tasks`, `Goals`, `LibraryItems`,
  `Teams`, `TeamMembers`, `TeamInvitations`, `TeamTasks`, `TeamMessages`,
  `FocusSessions`, `SessionParticipants`, `SessionTasks`, `Notifications`.
- `docs/schema.sql` is the reference for columns, defaults, check constraints and
  filtered unique indexes.
- The initial migration is
  `FocusFlow.DAL/Migrations/20261130183340_InitialCreate.cs`.
- EF also creates conventional foreign-key indexes that are not listed in
  `schema.sql`; see `ASSUMPTIONS.md` §9.

### Recreate a clean database

```powershell
dotnet ef database drop --force --project FocusFlow.DAL --startup-project FocusFlow.PL
dotnet ef database update --project FocusFlow.DAL --startup-project FocusFlow.PL
```

## Security notes

- Ownership checks are enforced in BLL, not only in the UI.
- Passwords are PBKDF2-hashed with `PasswordHasher<User>`.
- Verification/reset tokens are stored only as SHA-256 hashes.
- Auth endpoints are rate-limited (20 requests/minute per IP).
- Uploads are extension/content-type checked, size-limited and stored under
  server-generated names.
- Security headers include CSP, `X-Content-Type-Options`, `X-Frame-Options`,
  `Referrer-Policy` and `Permissions-Policy`.
- User-controlled text is rendered with `textContent`/DOM APIs, not `innerHTML`.
- Library and avatar downloads require the bearer token and are fetched as blobs
  by the front end.

## Known assumptions and deviations

See `ASSUMPTIONS.md` for the full list. The most relevant ones:

- Extra EF foreign-key indexes beyond `schema.sql` are retained and documented.
- Development email/JWT fallbacks are used when SMTP/JWT key are not configured.
- Team-room shared tasks poll every 15 seconds because no team-room shared-task
  SignalR event is defined in `API.md`.
- Session results include participants who left before close.
- Team ownership transfers to the earliest remaining member when an owner
  deletes their account.

## Build plan traceability

`docs/BuildPlan.md` is completed with the phase checklist and a requirement
traceability table mapping each group to implementation files and tests.
