using System.Net;

namespace FocusFlow.BLL.Services.Implementation;

public static class EmailTemplates
{
    /// <summary>
    /// Builds the email HTML that asks the user to verify their email address.
    /// </summary>
    public static string Verification(string fullName, string link)
    {
        try
        {
            return Layout(
                "Verify your email",
                $"<p>Hi {WebUtility.HtmlEncode(fullName)},</p><p>Confirm your Focus Flow account to start studying.</p>" +
                $"<p><a class=\"button\" href=\"{WebUtility.HtmlEncode(link)}\">Verify my email</a></p>" +
                "<p>The link is valid for 24 hours and can be used once.</p>");
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Builds the email HTML that asks the user to choose a new password.
    /// </summary>
    public static string ResetPassword(string fullName, string link)
    {
        try
        {
            return Layout(
                "Reset your password",
                $"<p>Hi {WebUtility.HtmlEncode(fullName)},</p><p>We received a request to reset your Focus Flow password.</p>" +
                $"<p><a class=\"button\" href=\"{WebUtility.HtmlEncode(link)}\">Choose a new password</a></p>" +
                "<p>The link is valid for 1 hour. If you did not ask for this, you can ignore the email.</p>");
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Builds the email HTML that tells a team member a focus session has started.
    /// </summary>
    public static string SessionStarted(string fullName, string starterName, string teamName, string link)
    {
        try
        {
            return Layout(
                "A team session started",
                $"<p>Hi {WebUtility.HtmlEncode(fullName)},</p>" +
                $"<p><strong>{WebUtility.HtmlEncode(starterName)}</strong> started a study session in <strong>{WebUtility.HtmlEncode(teamName)}</strong>.</p>" +
                $"<p><a class=\"button\" href=\"{WebUtility.HtmlEncode(link)}\">Enter session</a></p>");
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    private static string Layout(string title, string body) => $$"""
        <!doctype html>
        <html><head><meta charset="utf-8"><title>{{WebUtility.HtmlEncode(title)}}</title>
        <style>
        body{font-family:Inter,system-ui,sans-serif;background:#F7F7FB;color:#1F2033;padding:24px}
        .card{max-width:560px;margin:0 auto;background:#fff;border:1px solid #E4E4EE;border-radius:12px;padding:28px}
        h1{font-size:22px;margin:0 0 16px} .button{display:inline-block;background:#5B5BD6;color:#fff;padding:11px 18px;border-radius:8px;text-decoration:none}
        p{line-height:1.6} .brand{color:#5B5BD6;font-weight:700;margin-bottom:18px}
        </style></head><body><div class="card"><div class="brand">Focus Flow</div><h1>{{WebUtility.HtmlEncode(title)}}</h1>{{body}}</div></body></html>
        """;
}
