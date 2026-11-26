using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Options;
using TaskManagement.API.Configuration;
using TaskManagement.API.Models;
using TaskManagement.API.Services.Implementations;

namespace TaskManagement.Tests.Services;

public class JwtTokenServiceTests
{
    private readonly JwtTokenService _service = new(Options.Create(new JwtOptions
    {
        Issuer = "TaskManagementAPI",
        Audience = "TaskManagementClient",
        AccessTokenExpirationMinutes = 15,
        RefreshTokenExpirationDays = 7,
        SecretKey = "UnitTest_JwtSigningSecretKey_Minimum32Chars!"
    }));

    [Fact]
    public void CreateAccessToken_ContainsExpectedClaimsAndNoSensitiveSecrets()
    {
        var user = new ApplicationUser
        {
            Id = "user-123",
            FullName = "Sagir Ahmed",
            Email = "sagir@example.com",
            SecurityStamp = "stamp-xyz",
            PasswordHash = "AQAAAAEAACcQAAAAESecretHashValue"
        };

        var result = _service.CreateAccessToken(user, "User");

        Assert.Equal(900, result.ExpiresInSeconds);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.AccessToken);
        Assert.Equal("TaskManagementAPI", jwt.Issuer);
        Assert.Contains("TaskManagementClient", jwt.Audiences);
        Assert.Equal("user-123", jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Sub).Value);
        Assert.Equal("sagir@example.com", jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Equal("User", jwt.Claims.First(c => c.Type == "role").Value);
        Assert.Equal("stamp-xyz", jwt.Claims.First(c => c.Type == JwtTokenService.SecurityStampClaimType).Value);
        Assert.DoesNotContain(jwt.Claims, c => c.Value.Contains("SecretHashValue"));
    }

    [Fact]
    public void HashToken_ReturnsDeterministicSha256HexDifferentFromRawToken()
    {
        var raw = _service.GenerateRefreshToken();
        var hash1 = _service.HashToken(raw);
        var hash2 = _service.HashToken(raw);

        Assert.NotEqual(raw, hash1);
        Assert.Equal(64, hash1.Length);
        Assert.Equal(hash1, hash2);
    }

    [Fact]
    public void GenerateRefreshTokenAndCsrfToken_ProduceUniqueValues()
    {
        var r1 = _service.GenerateRefreshToken();
        var r2 = _service.GenerateRefreshToken();
        var c1 = _service.GenerateCsrfToken();
        var c2 = _service.GenerateCsrfToken();

        Assert.NotEqual(r1, r2);
        Assert.NotEqual(c1, c2);
        Assert.True(r1.Length >= 64);
        Assert.True(c1.Length >= 32);
    }
}
