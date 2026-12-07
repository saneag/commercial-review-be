using Intercon.Infrastructure.Services;
using Intercon.Infrastructure.Services.Emails;
using MailKit.Security;

namespace Intercon.Infrastructure.UnitTests;

public class EmailServiceTests
{
    [Fact]
    public void ResetCodeEmail_HasButtonLogoPreheaderAndTextLink()
    {
        var mail = EmailTemplates.BuildPasswordResetCode("Ana", "a@b.com", "123456", "https://app.example.com/");

        Assert.Contains("href=\"https://app.example.com/auth/reset-password-confirm?email=a%40b.com\"", mail.Html);
        Assert.Contains("https://app.example.com/assets/images/intercon-logo-no-text.png", mail.Html);
        Assert.Contains("display:none;max-height:0", mail.Html);
        Assert.Contains("123456", mail.Html);
        Assert.Contains("https://app.example.com/auth/reset-password-confirm?email=a%40b.com", mail.Text);
    }

    [Fact]
    public void Emails_EscapeUserInputInHtmlOnly()
    {
        var mail = EmailTemplates.BuildPasswordResetSuccess("<script>x</script>", null);

        Assert.DoesNotContain("<script>", mail.Html);
        Assert.Contains("&lt;script&gt;", mail.Html);
        Assert.Contains("<script>x</script>", mail.Text);
    }

    [Theory]
    [InlineData(465, SecureSocketOptions.SslOnConnect)]
    [InlineData(587, SecureSocketOptions.StartTls)]
    public void GetSecureSocketOptions_PicksTlsModeFromPort(int port, SecureSocketOptions expected)
    {
        Assert.Equal(expected, EmailService.GetSecureSocketOptions(port));
    }
}
