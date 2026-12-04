# Focus Flow — Assumptions and Conflict Log

This file records every place where the implementation had to choose between the
specification documents, resolve an ambiguity, or accept a deliberate deviation.
The priority order used was: `Requirements.md` §0 → `Database.md`/`schema.sql` →
`API.md` → `Arch.md` → `Design.md`.

## Platform and tooling

1. **.NET 11 is the target runtime.** `global.json` pins SDK `11.0.100`, and all four
   projects target `net11.0`. This matches the version required by the assignment.
2. **Manual mapping and validation.** `BuildPlan.md` marks FluentValidation as
   optional. DTO mapping is done with small static mapper classes and request
   validation is done in BLL validators/services. No AutoMapper or FluentValidation
   package is used.
3. **No controller business logic.** Controllers only read the current user id,
   call a BLL service, and translate the result to HTTP. PL references BLL only;
   it never references DAL types. The EF design-time factory lives in DAL so the
   PL project is not needed to run `dotnet ef` commands.

## API and serialization

4. **Enums are exchanged as strings.** BLL DTOs use `string` for enum-like values
   (`Priority`, `Status`, `Phase`, `Role`, `AccessMode`, etc.) so PL never needs a
   DAL reference. JSON is camelCase and uses `JsonStringEnumConverter` where an
   enum is exposed.
5. **All timestamps are UTC.** The API stores UTC and returns ISO-8601 values with
   a trailing `Z`. SQL Server returns `datetime2` values with `DateTimeKind.Unspecified`;
   the custom `UtcDateTimeJsonConverter` marks them as UTC when serializing and when
   reading. This prevents browsers from treating server times as local time.
6. **`DateOnly` values are calendar dates, not instants.** Task due dates and goal
   dates are compared as dates. Dashboard "today" and "this week" are calculated
   from the UTC clock, with the week start configured by `App:WeekStartsOn`
   (default `Saturday`).
7. **SignalR authentication uses the `access_token` query string** for `/hubs/*`
   requests, because browsers cannot set an `Authorization` header on a WebSocket
   handshake. The token is still validated by the normal JWT bearer handler; REST
   endpoints continue to require the `Authorization: Bearer ...` header.

## Database

8. **`schema.sql` is authoritative for tables, columns, constraints, defaults and
   filtered indexes.** The initial EF migration contains all 14 application tables
   plus `__EFMigrationsHistory`. The database was created from that migration and
   verified against `schema.sql`.
9. **Extra conventional EF Core foreign-key indexes are retained.** EF Core creates
   single-column indexes for foreign keys by convention. These indexes are not in
   `schema.sql`: `IX_FocusSessions_HostUserId`, `IX_FocusSessions_StartedBy`,
   `IX_SessionParticipants_UserId`, `IX_SessionTasks_TaskId`,
   `IX_TeamInvitations_UserId`, `IX_TeamMessages_SenderId`, `IX_Teams_OwnerId`,
   `IX_TeamTasks_TeamId` and `IX_UserTokens_UserId`. They do not change columns,
   constraints, defaults or the filtered unique indexes, and they only improve
   lookup performance. They are documented here rather than suppressed because
   removing convention indexes safely requires a model-finalizing convention and
   would make future EF migrations harder to reason about.
10. **EF sentinel warnings are benign.** `CurrentPhase`, `Status`, `AccessMode` and
    `InvitationStatus` have database defaults that equal their CLR defaults
    (`Focus`, `Active`, `Open`, `Pending`). Inserts therefore get the intended
    value. The warnings are caused by EF's default-value sentinel detection, not
    by a schema mismatch.
11. **MARS is enabled in the local connection string.** This produces EF's
    "savepoints are disabled" warning. The three required multi-step operations
    (close session, delete account, ownership transfer) still use explicit
    transactions and commit/rollback as a unit; they do not rely on savepoints.
12. **The database is recreated with EF migrations, not with `schema.sql`.** This
    keeps the migration history and the model in sync. `schema.sql` is the
    comparison reference.

## Authentication and email

13. **Password hashing uses ASP.NET Core `PasswordHasher<User>` (PBKDF2).**
    Verification and password-reset tokens are random 256-bit URL-safe strings;
    only their SHA-256 hashes are stored in `UserTokens`.
14. **Token lifetimes:** email verification tokens expire after 24 hours; password
    reset tokens expire after 1 hour; JWTs expire after 7 days. These values are
    implemented in `AuthService`/`JwtOptions` and covered by token-expiry tests.
15. **Development JWT key.** `appsettings.json` deliberately leaves `Jwt:Key`
    empty. In Development the app generates a key once at
    `FocusFlow.PL/uploads/.dev-jwt-key` (ignored by git). Production must supply
    `Jwt__Key` through user-secrets or environment variables.
16. **Development email fallback.** When `Smtp:Host` is empty, verification and
    reset emails are written as HTML files under
    `FocusFlow.PL/uploads/dev-emails/` and the path is logged. Configuring SMTP
    switches to MailKit delivery. No SMTP credentials are stored in source.
17. **MailKit is pinned to 4.16.0 or newer.** Earlier versions fail restore with
    `NU1902`/GHSA-9j88-vvj5-vhgr. The current pin is a security requirement, not
    a feature choice.
18. **Auth rate limiting is per client IP:** 20 requests per minute across
    `/api/auth/*`. This is intentionally simple for a single-instance deployment;
    a distributed deployment should move the limiter to a shared store.

## Sessions and timer

19. **The server is authoritative for the timer.** The browser displays a
    countdown based on `phaseDurationSec`, `elapsedSec` and `serverNowUtc`, but
    every timer action and every read recalculates state on the server from
    `PhaseStartedAt`, `CompletedFocusCycles`, `IsPaused` and `PausedElapsedSeconds`.
    `SessionTimerBackgroundService` advances active Pomodoro sessions once per
    second so phase-change events are emitted even if nobody is polling.
20. **Pomodoro cycle rule:** after each focus phase the session enters `Break`;
    after every fourth completed focus cycle it enters `LongBreak` instead.
    Skipping a break returns to `Focus` without incrementing the focus-cycle count.
21. **Normal mode has no phase transitions.** It reports elapsed time and a
    `phaseDurationSec` of 0, and it is not advanced by the background service.
22. **One active solo session per user and one active team session per team.**
    This is enforced in BLL and by the filtered unique index
    `UX_FocusSessions_OneActivePerTeam`. A solo session is active only while its
    `Status` is `Active`.
23. **Team session task boxes are populated automatically.** When a team session
    starts, each participant receives their open tasks due today or earlier.
    When a solo session starts, the starter receives their open tasks due today or
    earlier unless `taskIds` is supplied explicitly. A participant can add a new
    task or attach an existing owned task later.
24. **Only the box owner can edit their box.** `AddTask`, `CheckTask` and
    `RemoveTask` resolve the participant from the authenticated user id; any
    `userId` supplied by a client is ignored. Editing another participant's task
    returns `404` (the task is not in the caller's box), which avoids leaking
    whether another user's task exists.
25. **Host transfer on leave, host repair on enter and auto-close.** When the host
    leaves a team session, the next participant who has not left (ordered by
    `JoinedAt`, then `ParticipantId`) becomes host. When the last participant
    leaves, the session is auto-closed in the same transaction with the normal
    ranking and cumulative-total rules, so it no longer blocks the team's active
    session slot. On enter, if `HostUserId` is null or the host participant had
    already left, the team owner becomes host when the owner is the one entering;
    otherwise the earliest present participant becomes host. A team session can be
    closed by the Team Owner or by the current host.
26. **Session results include every participant who joined, including users who
    left before close.** Their checked tasks are counted. This preserves the
    contribution they made before leaving. Ranks use competition ranking
    (`1, 1, 3` for a tie at the top), ordered by checked-task count, then join time,
    then participant id.
27. **Cumulative totals are updated on close.** For each participant who is still
    a team member, `TeamMembers.TotalCompleted` is incremented by that participant's
    checked-task count in the closing session. A participant who left the team
    before close does not add to the team total.
28. **Results are returned and broadcast in one transaction.** `CloseSessionAsync`
    computes ranks, updates totals, marks the session closed and commits before
    broadcasting `SessionClosed` and `LeaderboardUpdated`.

## Teams and real-time behavior

29. **Team ownership transfer happens through account deletion.** There is no
    separate "transfer ownership" endpoint in `API.md`. When an owner deletes their
    account, ownership passes to the earliest remaining member (by `JoinedAt`, then
    `TeamMemberId`); if no members remain, the team and its dependent rows are
    deleted. The same operation reassigns active-session hosts where possible.
30. **Team-room shared tasks poll every 15 seconds.** Shared team tasks changed
    from a session room are broadcast to `SessionHub`, but `API.md` does not define
    a team-room shared-task event. The team room therefore refreshes its shared
    task list on a 15-second interval in addition to reacting to TeamHub events.
    This keeps the team room current without adding an undocumented event.
31. **`TeamHub` joins the caller to all their team groups on connect.** The team
    room also calls `JoinTeam(teamId)` after loading a team, so a user who joins a
    team while the page is open starts receiving that team's events without a
    reconnect.
32. **Chat is REST for history and SignalR for live delivery.** `GET` history is
    paginated by message id; live messages are pushed through `MessageReceived`.
    Voice chat is explicitly out of scope and was not built.

## Files and account deletion

33. **Library files are private.** Downloads require authentication and ownership;
    the front end fetches them with an `Authorization` header and displays them via
    a blob URL because a plain `<img src>`/anchor cannot attach the JWT header.
    The same approach is used for avatars.
34. **Upload limits and types:** library files may be PDF, DOCX, PPTX, XLSX, TXT,
    PNG, JPG or JPEG, up to `App:MaxUploadMb` (20 MB by default); the MVC request
    limit is 25 MB to allow multipart overhead. Avatars must be PNG or JPG/JPEG and
    are limited to 3 MB. Stored file names are generated by the server; user input
    is never used as a path.
35. **Account deletion is a deliberate cascade.** It removes the user's tasks,
    goals, library rows and files, notifications, tokens, team invitations and
    chat messages; removes team memberships; transfers or deletes owned teams;
    deletes solo sessions; reassigns or deletes team sessions and hosted sessions;
    and removes session participants. The password must be re-entered and verified.
    This follows the ordered-delete rules in `Database.md` §4 while satisfying all
    foreign keys.
36. **The avatar file is deleted after the database transaction commits.** If file
    deletion fails, the account is still deleted and a warning is logged; orphaned
    files are preferable to a half-deleted account.

## Front end and UX

37. **Static pages, no SPA framework.** Every page under `FocusFlow.PL/wwwroot` is
    plain HTML/CSS/JS and uses the shared `Api`, `UI`, `App` and `Auth` globals.
    Page scripts are loaded with `defer` after `app.js`.
38. **No user data is inserted with `innerHTML`.** Dynamic text uses `textContent`
    or DOM creation; `innerHTML` is only used for fixed, trusted markup/templates.
39. **Authenticated downloads use `cache: "no-store"`.** This prevents a stale
    avatar or library file from being shown after an upload/rename.
40. **Accessibility and empty states are implemented per page.** Forms have labels,
    errors are announced with `aria-live`, dialogs restore focus, and every list
    has loading, empty and error states. The responsive layout collapses the
    sidebar and stacks cards on narrow screens.

## Scope

41. **Out-of-scope features were not built.** No voice chat, AI assistant, guardian
    roles, badges, points, or other features mentioned only in the old deleted
    project are part of this implementation. The delivered feature set is the one
    described by `Requirements.md`, `API.md`, `Database.md`, `Arch.md` and
    `Design.md`.
