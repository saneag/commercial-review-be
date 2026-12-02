using Intercon.Infrastructure.Services;
using MailKit.Security;

namespace Intercon.Infrastructure.UnitTests;

public class EmailServiceTests
{
    [Theory]
    [InlineData(465, SecureSocketOptions.SslOnConnect)]
    [InlineData(587, SecureSocketOptions.StartTls)]
    public void GetSecureSocketOptions_PicksTlsModeFromPort(int port, SecureSocketOptions expected)
    {
        Assert.Equal(expected, EmailService.GetSecureSocketOptions(port));
    }
}
