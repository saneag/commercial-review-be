using System.Net;
using System.Text;

namespace Intercon.Infrastructure.Services.Emails;

public static class EmailTemplates
{
    private const string Brand = "#2d3a90";
    private const string Accent = "#a12c92";
    private const string Font = "Nunito, -apple-system, 'Segoe UI', Helvetica, Arial, sans-serif";

    public static string EscapeHtml(string value) => WebUtility.HtmlEncode(value);

    public static EmailContent BuildPasswordResetCode(string name, string email, string code, string? webUrl)
    {
        var url = string.IsNullOrWhiteSpace(webUrl)
            ? null
            : $"{webUrl.TrimEnd('/')}/auth/reset-password-confirm?email={Uri.EscapeDataString(email)}";
        const string footnote = "If you did not request a password reset, you can ignore this email.";

        var text = $"Hi {name},\n\nYour password reset code is: {code}\n\n" +
                   "Enter it on the reset password page to choose a new password." +
                   (url is null ? string.Empty : $"\n{url}") +
                   $"\n\n{footnote}";

        var html = RenderActionEmail(new ActionEmailModel(
            "Use this code to reset your Intercon Review password.",
            "Reset your password",
            [$"Hi {name},", "Enter this code on the reset password page to choose a new password."],
            code,
            url is null ? null : "Reset password",
            url,
            footnote,
            webUrl));

        return new EmailContent("Reset Password", text, html);
    }

    public static EmailContent BuildPasswordResetSuccess(string name, string? webUrl)
    {
        const string footnote = "If this was not you, reset your password again and contact support.";
        var text = $"Hi {name},\n\nYour password was successfully reset.\n\n{footnote}";
        var html = RenderActionEmail(new ActionEmailModel(
            "Your password was changed.",
            "Password changed",
            [$"Hi {name},", "Your password was successfully reset. You can now sign in with the new password."],
            null,
            null,
            null,
            footnote,
            webUrl));

        return new EmailContent("Reset password success", text, html);
    }

    public static string RenderActionEmail(ActionEmailModel model)
    {
        var sb = new StringBuilder();
        var logo = string.IsNullOrWhiteSpace(model.WebUrl)
            ? string.Empty
            : $"<img src=\"{EscapeHtml(model.WebUrl.TrimEnd('/'))}/assets/images/intercon-logo-no-text.png\" alt=\"Intercon Review\" height=\"56\" style=\"display:block;height:56px;width:auto;border:0;margin:0 0 20px;\">";

        foreach (var p in model.Paragraphs)
        {
            sb.Append($"<p style=\"margin:0 0 16px;font-size:16px;line-height:26px;color:#5b6472;\">{EscapeHtml(p)}</p>");
        }

        if (model.Code is not null)
        {
            sb.Append($"<p style=\"margin:0 0 24px;padding:16px;background:#f1f3fa;border-radius:10px;text-align:center;font-family:Menlo,Consolas,monospace;font-size:28px;letter-spacing:6px;font-weight:bold;color:{Brand};word-break:break-all;\">{EscapeHtml(model.Code)}</p>");
        }

        if (model.ButtonLabel is not null && model.Url is not null)
        {
            var url = EscapeHtml(model.Url);
            sb.Append($"<table role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"margin:8px 0 24px;\"><tr><td align=\"center\" bgcolor=\"{Brand}\" style=\"border-radius:10px;background:{Brand};\"><a href=\"{url}\" style=\"display:inline-block;padding:14px 28px;font-family:{Font};font-size:16px;font-weight:bold;color:#ffffff;text-decoration:none;border-radius:10px;\">{EscapeHtml(model.ButtonLabel)}</a></td></tr></table>");
            sb.Append("<p style=\"margin:0 0 4px;font-size:13px;line-height:20px;color:#7a8494;\">Button not working? Copy and paste this link</p>");
            sb.Append($"<p style=\"margin:0 0 24px;font-size:13px;line-height:20px;word-break:break-all;\"><a href=\"{url}\" style=\"color:{Brand};\">{url}</a></p>");
        }

        if (model.Footnote is not null)
        {
            sb.Append($"<hr style=\"border:0;border-top:1px solid #e6e9ef;margin:0 0 16px;\"><p style=\"margin:0;font-size:13px;line-height:20px;color:#7a8494;\">{EscapeHtml(model.Footnote)}</p>");
        }

        return $"""
<!DOCTYPE html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><meta name="color-scheme" content="light"><meta name="supported-color-schemes" content="light"><title>{EscapeHtml(model.Heading)}</title></head>
<body style="margin:0;padding:0;background:#eff1fa;font-family:{Font};">
<div style="display:none;max-height:0;overflow:hidden;opacity:0;color:transparent;">{EscapeHtml(model.Preheader)}</div>
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background:#eff1fa;"><tr><td align="center" style="padding:32px 16px;">
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="max-width:560px;background:#ffffff;border-radius:16px;box-shadow:0 4px 24px rgba(45,58,144,0.08);"><tr><td style="padding:36px 36px 32px;font-family:{Font};">
{logo}<table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin:0 0 16px;"><tr><td width="48" height="4" bgcolor="{Accent}" style="width:48px;height:4px;line-height:4px;font-size:0;background:{Accent};border-radius:2px;">&nbsp;</td></tr></table>
<h1 style="margin:0 0 16px;font-size:26px;line-height:32px;font-weight:bold;color:#111827;">{EscapeHtml(model.Heading)}</h1>
{sb}
</td></tr></table>
<p style="margin:16px 0 0;font-size:12px;line-height:18px;color:#7a8494;font-family:{Font};">Intercon Review</p>
</td></tr></table>
</body></html>
""";
    }
}
