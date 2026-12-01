using System.Net;
using API_DDD.Domain.Aggregates.Events;
using API_DDD.Domain.ValueObjects;

namespace API_DDD.Application.Services.Notifications;

public static class VerificationCodeEmailTemplate
{
    private const string Subject = "Seu código de verificação";

    public static EmailMessage Build(VerificationCodeIssuedEvent domainEvent)
    {
        var name = WebUtility.HtmlEncode(domainEvent.Name);
        var code = WebUtility.HtmlEncode(domainEvent.PlainCode);

        var htmlBody = $$"""
            <div style="font-family:Arial,sans-serif;max-width:480px;margin:auto;padding:24px;border:1px solid #e5e5e5;border-radius:8px;">
              <h2 style="color:#333;">Olá, {{name}}!</h2>
              <p>Use o código abaixo para verificar o seu e-mail:</p>
              <p style="font-size:32px;font-weight:bold;letter-spacing:6px;text-align:center;background:#f4f4f4;padding:16px;border-radius:6px;">{{code}}</p>
              <p>Ele expira em {{VerificationCode.ValidityInMinutes}} minutos. Se não foi você, ignore este e-mail.</p>
            </div>
            """;

        return new EmailMessage(domainEvent.Email, Subject, htmlBody);
    }
}
