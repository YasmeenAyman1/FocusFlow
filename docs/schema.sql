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
