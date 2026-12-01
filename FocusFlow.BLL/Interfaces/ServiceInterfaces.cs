using FocusFlow.BLL.DTOs;

namespace FocusFlow.BLL.Interfaces;

public interface IAuthService
{
    Task<MessageResponse> SignupAsync(SignupRequest request, CancellationToken cancellationToken = default);
    Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken = default);
    Task<MessageResponse> ResendVerificationAsync(ResendVerificationRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<MessageResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
    Task<MessageResponse> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task<MessageResponse> ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);
}

public interface ITaskService
{
    Task<IReadOnlyList<TaskDto>> GetTasksAsync(int userId, DateOnly? date, string? status, CancellationToken cancellationToken = default);
    Task<TaskDto> CreateTaskAsync(int userId, CreateTaskRequest request, CancellationToken cancellationToken = default);
    Task<TaskDto> UpdateTaskAsync(int userId, int taskId, UpdateTaskRequest request, CancellationToken cancellationToken = default);
    Task<TaskDto> SetDoneAsync(int userId, int taskId, SetTaskDoneRequest request, CancellationToken cancellationToken = default);
    Task DeleteTaskAsync(int userId, int taskId, CancellationToken cancellationToken = default);
}

public interface IGoalService
{
    Task<IReadOnlyList<GoalDto>> GetGoalsAsync(int userId, CancellationToken cancellationToken = default);
    Task<GoalDto> UpdateGoalAsync(int userId, string goalType, UpdateGoalRequest request, CancellationToken cancellationToken = default);
}

public interface IDashboardService
{
    Task<DashboardDto> GetDashboardAsync(int userId, CancellationToken cancellationToken = default);
}

public interface ITeamService
{
    Task<IReadOnlyList<TeamSummaryDto>> GetTeamsAsync(int userId, CancellationToken cancellationToken = default);
    Task<TeamRoomDto> CreateTeamAsync(int userId, CreateTeamRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeamSearchResultDto>> SearchTeamsAsync(string name, CancellationToken cancellationToken = default);
    Task<MessageResponse> RequestJoinAsync(int userId, int teamId, CancellationToken cancellationToken = default);
    Task<InvitePreviewDto> PreviewInviteAsync(string joinToken, CancellationToken cancellationToken = default);
    Task<JoinResultDto> JoinByInviteAsync(int userId, string joinToken, CancellationToken cancellationToken = default);
    Task<TeamRoomDto> GetTeamRoomAsync(int userId, int teamId, CancellationToken cancellationToken = default);
    Task SetAccessAsync(int userId, int teamId, AccessModeRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeamInvitationDto>> GetPendingRequestsAsync(int userId, int teamId, CancellationToken cancellationToken = default);
    Task<TeamMemberDto> AcceptRequestAsync(int userId, int teamId, int invitationId, CancellationToken cancellationToken = default);
    Task RejectRequestAsync(int userId, int teamId, int invitationId, CancellationToken cancellationToken = default);
    Task<MessageResponse> LeaveTeamAsync(int userId, int teamId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MessageDto>> GetMessagesAsync(int userId, int teamId, int? before, int limit, CancellationToken cancellationToken = default);
    Task<MessageDto> SendMessageAsync(int userId, int teamId, SendMessageRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeamTaskDto>> GetTeamTasksAsync(int userId, int teamId, CancellationToken cancellationToken = default);
    Task<TeamTaskDto> CreateTeamTaskAsync(int userId, int teamId, CreateTeamTaskRequest request, CancellationToken cancellationToken = default);
    Task<TeamTaskDto> UpdateTeamTaskAsync(int userId, int teamId, int teamTaskId, UpdateTeamTaskRequest request, CancellationToken cancellationToken = default);
    Task DeleteTeamTaskAsync(int userId, int teamId, int teamTaskId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardAsync(int userId, int teamId, CancellationToken cancellationToken = default);
}

public interface ISessionService
{
    Task<SessionDto> CreateSessionAsync(int userId, CreateSessionRequest request, CancellationToken cancellationToken = default);
    Task<SessionDto> GetSessionAsync(int userId, int sessionId, CancellationToken cancellationToken = default);
    Task<SessionDto> JoinSessionAsync(int userId, int sessionId, CancellationToken cancellationToken = default);
    Task LeaveSessionAsync(int userId, int sessionId, CancellationToken cancellationToken = default);
    Task<SessionCloseResultDto> CloseSessionAsync(int userId, int sessionId, CancellationToken cancellationToken = default);
    Task<TimerStateDto> GetTimerAsync(int userId, int sessionId, CancellationToken cancellationToken = default);
    Task<TimerStateDto> TimerActionAsync(int userId, int sessionId, TimerActionRequest request, CancellationToken cancellationToken = default);
    Task<SessionTaskDto> AddTaskAsync(int userId, int sessionId, AddSessionTaskRequest request, CancellationToken cancellationToken = default);
    Task<SessionTaskDto> CheckTaskAsync(int userId, int sessionId, int taskId, CheckSessionTaskRequest request, CancellationToken cancellationToken = default);
    Task RemoveTaskAsync(int userId, int sessionId, int taskId, CancellationToken cancellationToken = default);
    Task<ActiveSessionDto?> GetActiveSessionAsync(int userId, CancellationToken cancellationToken = default);
    Task AdvanceActiveTimersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeamTaskDto>> GetSharedTasksAsync(int userId, int sessionId, CancellationToken cancellationToken = default);
    Task<TeamTaskDto> AddSharedTaskAsync(int userId, int sessionId, CreateTeamTaskRequest request, CancellationToken cancellationToken = default);
    Task<TeamTaskDto> UpdateSharedTaskAsync(int userId, int sessionId, int teamTaskId, UpdateTeamTaskRequest request, CancellationToken cancellationToken = default);
    Task DeleteSharedTaskAsync(int userId, int sessionId, int teamTaskId, CancellationToken cancellationToken = default);
    Task<MessageDto> SendMessageAsync(int userId, int sessionId, SendMessageRequest request, CancellationToken cancellationToken = default);
    Task<SessionDto> GetRoomForConnectionAsync(int userId, int sessionId, CancellationToken cancellationToken = default);
}

public interface ILibraryService
{
    Task<IReadOnlyList<LibraryItemDto>> GetItemsAsync(int userId, CancellationToken cancellationToken = default);
    Task<LibraryItemDto> UploadAsync(int userId, string name, FileUpload file, CancellationToken cancellationToken = default);
    Task<LibraryItemDto> RenameAsync(int userId, int itemId, RenameLibraryItemRequest request, CancellationToken cancellationToken = default);
    Task<FileDownloadResult> DownloadAsync(int userId, int itemId, CancellationToken cancellationToken = default);
    Task DeleteAsync(int userId, int itemId, CancellationToken cancellationToken = default);
}

public interface IProfileService
{
    Task<ProfileDto> GetProfileAsync(int userId, CancellationToken cancellationToken = default);
    Task<ProfileDto> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
    Task<ProfileDto> UploadPictureAsync(int userId, FileUpload file, CancellationToken cancellationToken = default);
    Task<FileDownloadResult> GetPictureAsync(int userId, CancellationToken cancellationToken = default);
    Task DeleteAccountAsync(int userId, DeleteAccountRequest request, CancellationToken cancellationToken = default);
}

public interface INotificationService
{
    Task<IReadOnlyList<NotificationDto>> GetNotificationsAsync(int userId, bool unreadOnly, CancellationToken cancellationToken = default);
    Task MarkReadAsync(int userId, int notificationId, CancellationToken cancellationToken = default);
    Task MarkAllReadAsync(int userId, CancellationToken cancellationToken = default);
    Task<NotificationDto> CreateAsync(int userId, string notifType, string message, int? referenceId, CancellationToken cancellationToken = default);
    Task NotifySessionStartedAsync(int teamId, string teamName, int sessionId, int starterId, string starterName, IReadOnlyList<int> memberIds, CancellationToken cancellationToken = default);
    Task NotifyJoinRequestAsync(int ownerId, int teamId, string teamName, string requesterName, CancellationToken cancellationToken = default);
    Task NotifyRequestDecisionAsync(int userId, int teamId, string teamName, bool accepted, CancellationToken cancellationToken = default);
}
