namespace FocusFlow.BLL.DTOs;

public record NotificationDto(int NotificationId, string NotifType, string Message, int? ReferenceId, bool IsRead, DateTime CreatedAt);
public record EmailJob(string To, string Subject, string HtmlBody);
public record EmailMessage(string To, string Subject, string HtmlBody);
