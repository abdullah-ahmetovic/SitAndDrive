using Market.API.Middleware;

namespace Market.Tests.AuthTests.UnitTests;

public class RequestLogMaskingTests
{
    [Fact]
    public void Login_PasswordIsMasked()
    {
        var masked = RequestResponseLoggingMiddleware.MaskSecrets(
            "{\"email\":\"admin@sitdrive.ba\",\"password\":\"Admin123!\"}");

        Assert.Equal("{\"email\":\"admin@sitdrive.ba\",\"password\":\"***\"}", masked);
    }

    [Fact]
    public void Tokens_AreMaskedWhateverTheLetterCase()
    {
        var masked = RequestResponseLoggingMiddleware.MaskSecrets(
            "{\"AccessToken\": \"eyJhbGciOi.abc\", \"refreshToken\":\"r\\\"x\", \"fullName\":\"Admin User\"}");

        Assert.DoesNotContain("eyJhbGciOi", masked);
        Assert.DoesNotContain("r\\\"x", masked);
        Assert.Contains("\"fullName\":\"Admin User\"", masked);
    }

    [Fact]
    public void Register_BothPasswordsAreMasked()
    {
        var masked = RequestResponseLoggingMiddleware.MaskSecrets(
            "{\"password\":\"Tajna1234\",\"confirmPassword\":\"Tajna1234\",\"phoneNumber\":\"061\"}");

        Assert.DoesNotContain("Tajna1234", masked);
        Assert.Contains("\"phoneNumber\":\"061\"", masked);
    }
}
