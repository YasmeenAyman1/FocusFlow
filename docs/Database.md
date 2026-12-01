# Database.md — Focus Flow database design

Engine: **SQL Server**. Database name: `FocusFlowDb`. Access: EF Core in the DAL (code-first entities must match this schema exactly; or run `schema.sql` and scaffold).
Source ERD: `focusflow_erd.drawio` / `focusflow_erd.png` (Chen notation). This file is the relational mapping of that ERD.

## 1. Tables (14)

| Table | Purpose | Key | Foreign keys |
|---|---|---|---|
| Users | Accounts | UserId | none |
| UserTokens | Email verification and password reset tokens | TokenId | UserId |
| Tasks | Personal tasks | TaskId | UserId |
| Goals | Daily / weekly goal (number of tasks), one row per type per user | GoalId | UserId |
| LibraryItems | Uploaded files metadata | ItemId | UserId |
| Teams | Study teams | TeamId | OwnerId |
| TeamMembers | Users in teams (M:N `member_of`), holds cumulative score | TeamMemberId | TeamId, UserId |
| TeamInvitations | Join requests (from search or from a Closed invite link) | InvitationId | TeamId, UserId |
| TeamTasks | Shared team box tasks | TeamTaskId | TeamId |
| TeamMessages | Team chat | MessageId | TeamId, SenderId |
| FocusSessions | Solo and team sessions (`TeamId` NULL = solo) | SessionId | StartedBy, TeamId, HostUserId |
| SessionParticipants | Who joined a session, result of the session | ParticipantId | SessionId, UserId |
| SessionTasks | Tasks in a participant box (M:N `works_on`) | (ParticipantId, TaskId) | ParticipantId, TaskId |
| Notifications | In-app notifications (and email flag) | NotificationId | UserId |

## 2. Relationships

- Users 1—N Tasks, Goals, LibraryItems, Notifications, UserTokens, TeamMessages(sender), SessionParticipants, FocusSessions(started by), Teams(owner).
- Users M—N Teams through TeamMembers.
- Teams 1—N TeamInvitations, TeamTasks, TeamMessages, FocusSessions.
- FocusSessions 1—N SessionParticipants.
- SessionParticipants M—N Tasks through SessionTasks.

## 3. Business rules enforced in data

1. One active team session per team (filtered unique index `UX_FocusSessions_OneActivePerTeam`).
2. A user appears once per team (`UQ_TeamMembers`) and once per session (`UQ_SessionParticipants`).
3. Only one Pending invitation per (team, user).
4. Team names are unique, compared case-insensitively (default SQL Server collation is case-insensitive; keep it).
5. Email is unique.
6. Exactly one Goals row per (user, type).
7. `Teams.OwnerId` must always have a TeamMembers row with `Role = 'Owner'` (enforced in BLL).
8. A **solo** session creates exactly one SessionParticipants row for the starter. Team sessions create a row when each member enters.

## 4. Rules the BLL must implement on writes

| Event | Data changes |
|---|---|
| Sign up | Insert Users (EmailVerified=0), insert UserTokens (Verify, 24h). |
| Verify email | Mark token used, set EmailVerified=1. |
| Forgot / reset password | Insert UserTokens (Reset, 1h). On reset update PasswordHash, mark token used. |
| Tick a task in a session | Set SessionTasks.IsChecked/CheckedAt and Tasks.IsDone/CompletedAt (untick reverses both). |
| Create team | Insert Teams (random JoinToken, AccessMode default Closed) and TeamMembers(Owner). |
| Join via Open link | Insert TeamMembers(Member). |
| Join via Closed link or search | Insert TeamInvitations(Pending) and a Notification (JoinRequest) for the owner. |
| Owner accepts | Invitation Accepted + RespondedAt, insert TeamMembers, Notification RequestAccepted. Reject: Status Rejected + Notification. |
| Start team session | Insert FocusSessions (HostUserId = team owner), insert Notifications (SessionStarted) for every other member, send emails, set IsEmailed. |
| Enter session | Insert SessionParticipants (or clear LeftAt if rejoining). |
| Leave session | Set LeftAt. If leaver is HostUserId, set HostUserId to the earliest-joined participant still present (LeftAt NULL). |
| Close session (Owner or Acting Host) | Status=Closed, EndedAt. For each participant: `TasksCompleted = count(SessionTasks where IsChecked)`; compute `SessionRank` with competition ranking (equal counts share a rank, next rank skips); `TeamMembers.TotalCompleted += TasksCompleted`. All in one transaction. |
| Leave team | Delete TeamMembers row. If leaver is Owner: transfer ownership to the earliest `JoinedAt` remaining member (update Teams.OwnerId and both Roles); if none remain, delete the team. |
| Delete account | In one transaction and this order: SessionTasks and SessionParticipants of the user, TeamMessages by user, TeamInvitations by user, handle owned teams (transfer or delete), TeamMembers, Notifications, LibraryItems (also delete files from disk), Goals, UserTokens, Tasks, then Users. |

## 5. Derived data (no extra tables)

- **Dashboard chart**: `SELECT CAST(CompletedAt AS DATE) AS Day, COUNT(*) FROM Tasks WHERE UserId=@u AND IsDone=1 AND CompletedAt >= @weekStart GROUP BY CAST(CompletedAt AS DATE)`.
- **Goal progress**: completed tasks today / daily target; completed tasks this week / weekly target (week starts Saturday; make it a config value).
- **Cumulative leaderboard**: `TeamMembers ORDER BY TotalCompleted DESC`, rank computed with `DENSE_RANK`-style competition ranking in the BLL (equal totals share rank).
- **Last session winner**: participant with max `TasksCompleted` in the most recent Closed session of the team.
- **Progress per team (dashboard column chart)**: `TeamMembers.TotalCompleted` of the user for each team.

## 6. Seed data

None required. Optional dev seed: one verified user, five tasks across priorities, one team.

## 7. Full SQL (`schema.sql`)

```sql
-- Focus Flow - SQL Server schema (run once on an empty database "FocusFlowDb")
-- Conventions: PascalCase, INT IDENTITY keys, UTC datetimes (DATETIME2), soft rules enforced by CHECK/UNIQUE.

CREATE TABLE Users (
    UserId          INT IDENTITY(1,1) PRIMARY KEY,
    FullName        NVARCHAR(100)  NOT NULL,
    Email           NVARCHAR(256)  NOT NULL,
    PasswordHash    NVARCHAR(512)  NOT NULL,
    EmailVerified   BIT            NOT NULL DEFAULT 0,
    ProfileImage    NVARCHAR(500)  NULL,
    EmailNotificationsEnabled BIT  NOT NULL DEFAULT 1,
    CreatedAt       DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_Users_Email UNIQUE (Email)
);

CREATE TABLE UserTokens (
    TokenId     INT IDENTITY(1,1) PRIMARY KEY,
    UserId      INT           NOT NULL REFERENCES Users(UserId) ON DELETE CASCADE,
    TokenHash   NVARCHAR(128) NOT NULL,
    TokenType   NVARCHAR(10)  NOT NULL CHECK (TokenType IN ('Verify','Reset')),
    ExpiresAt   DATETIME2     NOT NULL,
    IsUsed      BIT           NOT NULL DEFAULT 0
);
CREATE INDEX IX_UserTokens_Hash ON UserTokens(TokenHash);

CREATE TABLE Tasks (
    TaskId       INT IDENTITY(1,1) PRIMARY KEY,
    UserId       INT           NOT NULL REFERENCES Users(UserId) ON DELETE CASCADE,
    Title        NVARCHAR(200) NOT NULL,
    Priority     NVARCHAR(6)   NOT NULL CHECK (Priority IN ('High','Medium','Low')),
    DueDate      DATE          NOT NULL,
    IsDone       BIT           NOT NULL DEFAULT 0,
    CompletedAt  DATETIME2     NULL,
    CreatedAt    DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_Tasks_User_Due ON Tasks(UserId, DueDate);
CREATE INDEX IX_Tasks_User_Completed ON Tasks(UserId, CompletedAt);

CREATE TABLE Goals (
    GoalId       INT IDENTITY(1,1) PRIMARY KEY,
    UserId       INT NOT NULL REFERENCES Users(UserId) ON DELETE CASCADE,
    GoalType     NVARCHAR(6) NOT NULL CHECK (GoalType IN ('Daily','Weekly')),
    TargetTasks  INT NOT NULL CHECK (TargetTasks > 0),
    StartDate    DATE NOT NULL DEFAULT CAST(SYSUTCDATETIME() AS DATE),
    CONSTRAINT UQ_Goals_User_Type UNIQUE (UserId, GoalType)
);

CREATE TABLE LibraryItems (
    ItemId      INT IDENTITY(1,1) PRIMARY KEY,
    UserId      INT NOT NULL REFERENCES Users(UserId) ON DELETE CASCADE,
    ItemName    NVARCHAR(150) NOT NULL,
    FilePath    NVARCHAR(500) NOT NULL,
    FileType    NVARCHAR(20)  NOT NULL,
    FileSize    BIGINT        NOT NULL,
    UploadedAt  DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_Library_User ON LibraryItems(UserId);

CREATE TABLE Teams (
    TeamId      INT IDENTITY(1,1) PRIMARY KEY,
    TeamName    NVARCHAR(80)  NOT NULL,
    OwnerId     INT           NOT NULL REFERENCES Users(UserId),
    StudyMode   NVARCHAR(10)  NOT NULL CHECK (StudyMode IN ('Pomodoro','Normal')),
    JoinToken   NVARCHAR(64)  NOT NULL,
    AccessMode  NVARCHAR(6)   NOT NULL DEFAULT 'Closed' CHECK (AccessMode IN ('Open','Closed')),
    CreatedAt   DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_Teams_Name  UNIQUE (TeamName),
    CONSTRAINT UQ_Teams_Token UNIQUE (JoinToken)
);

CREATE TABLE TeamMembers (
    TeamMemberId   INT IDENTITY(1,1) PRIMARY KEY,
    TeamId         INT NOT NULL REFERENCES Teams(TeamId) ON DELETE CASCADE,
    UserId         INT NOT NULL REFERENCES Users(UserId),
    Role           NVARCHAR(6) NOT NULL CHECK (Role IN ('Owner','Member')),
    JoinedAt       DATETIME2   NOT NULL DEFAULT SYSUTCDATETIME(),
    TotalCompleted INT         NOT NULL DEFAULT 0,
    CONSTRAINT UQ_TeamMembers UNIQUE (TeamId, UserId)
);
CREATE INDEX IX_TeamMembers_User ON TeamMembers(UserId);

CREATE TABLE TeamInvitations (
    InvitationId INT IDENTITY(1,1) PRIMARY KEY,
    TeamId       INT NOT NULL REFERENCES Teams(TeamId) ON DELETE CASCADE,
    UserId       INT NOT NULL REFERENCES Users(UserId),
    Source       NVARCHAR(6) NOT NULL CHECK (Source IN ('Search','Link')),
    Status       NVARCHAR(8) NOT NULL DEFAULT 'Pending' CHECK (Status IN ('Pending','Accepted','Rejected')),
    RequestedAt  DATETIME2   NOT NULL DEFAULT SYSUTCDATETIME(),
    RespondedAt  DATETIME2   NULL
);
CREATE UNIQUE INDEX UX_TeamInvitations_Pending ON TeamInvitations(TeamId, UserId) WHERE Status = 'Pending';

CREATE TABLE TeamTasks (
    TeamTaskId  INT IDENTITY(1,1) PRIMARY KEY,
    TeamId      INT NOT NULL REFERENCES Teams(TeamId) ON DELETE CASCADE,
    Title       NVARCHAR(200) NOT NULL,
    Priority    NVARCHAR(6)   NOT NULL CHECK (Priority IN ('High','Medium','Low')),
    IsDone      BIT           NOT NULL DEFAULT 0,
    CreatedAt   DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
    CompletedAt DATETIME2     NULL
);

CREATE TABLE TeamMessages (
    MessageId  INT IDENTITY(1,1) PRIMARY KEY,
    TeamId     INT NOT NULL REFERENCES Teams(TeamId) ON DELETE CASCADE,
    SenderId   INT NOT NULL REFERENCES Users(UserId),
    Content    NVARCHAR(1000) NOT NULL,
    SentAt     DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_TeamMessages_Team_Sent ON TeamMessages(TeamId, SentAt);

CREATE TABLE FocusSessions (
    SessionId          INT IDENTITY(1,1) PRIMARY KEY,
    StartedBy          INT NOT NULL REFERENCES Users(UserId),
    TeamId             INT NULL REFERENCES Teams(TeamId) ON DELETE CASCADE,   -- NULL = solo session
    TimerMode          NVARCHAR(10) NOT NULL CHECK (TimerMode IN ('Pomodoro','Normal')),
    FocusMinutes       INT NOT NULL DEFAULT 25,
    BreakMinutes       INT NOT NULL DEFAULT 5,
    LongBreakMinutes   INT NOT NULL DEFAULT 15,
    Status             NVARCHAR(10) NOT NULL DEFAULT 'Active' CHECK (Status IN ('Active','Closed')),
    CurrentPhase       NVARCHAR(10) NOT NULL DEFAULT 'Focus' CHECK (CurrentPhase IN ('Focus','Break','LongBreak')),
    PhaseStartedAt     DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CompletedFocusCycles INT NOT NULL DEFAULT 0,
    IsPaused           BIT NOT NULL DEFAULT 0,
    PausedElapsedSeconds INT NOT NULL DEFAULT 0,
    HostUserId         INT NULL REFERENCES Users(UserId),                     -- Team Owner or Acting Host
    StartedAt          DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    EndedAt            DATETIME2 NULL
);
CREATE UNIQUE INDEX UX_FocusSessions_OneActivePerTeam ON FocusSessions(TeamId) WHERE Status = 'Active' AND TeamId IS NOT NULL;

CREATE TABLE SessionParticipants (
    ParticipantId  INT IDENTITY(1,1) PRIMARY KEY,
    SessionId      INT NOT NULL REFERENCES FocusSessions(SessionId) ON DELETE CASCADE,
    UserId         INT NOT NULL REFERENCES Users(UserId),
    JoinedAt       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    LeftAt         DATETIME2 NULL,
    TasksCompleted INT NOT NULL DEFAULT 0,
    SessionRank    INT NULL,
    CONSTRAINT UQ_SessionParticipants UNIQUE (SessionId, UserId)
);

CREATE TABLE SessionTasks (
    ParticipantId INT NOT NULL REFERENCES SessionParticipants(ParticipantId) ON DELETE CASCADE,
    TaskId        INT NOT NULL REFERENCES Tasks(TaskId),
    IsChecked     BIT NOT NULL DEFAULT 0,
    CheckedAt     DATETIME2 NULL,
    CONSTRAINT PK_SessionTasks PRIMARY KEY (ParticipantId, TaskId)
);

CREATE TABLE Notifications (
    NotificationId INT IDENTITY(1,1) PRIMARY KEY,
    UserId         INT NOT NULL REFERENCES Users(UserId) ON DELETE CASCADE,
    NotifType      NVARCHAR(20) NOT NULL CHECK (NotifType IN ('SessionStarted','JoinRequest','RequestAccepted','RequestRejected')),
    Message        NVARCHAR(300) NOT NULL,
    ReferenceId    INT NULL,          -- SessionId or TeamId depending on NotifType
    IsRead         BIT NOT NULL DEFAULT 0,
    IsEmailed      BIT NOT NULL DEFAULT 0,
    CreatedAt      DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_Notifications_User ON Notifications(UserId, IsRead);
```
