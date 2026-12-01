namespace API_DDD.Application.Services.Notifications;

public sealed record EmailMessage(string To, string Subject, string HtmlBody);
