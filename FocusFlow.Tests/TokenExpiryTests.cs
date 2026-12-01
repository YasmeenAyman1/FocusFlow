using System.IdentityModel.Tokens.Jwt;
using System.Text;
using FocusFlow.BLL.DTOs;
using FocusFlow.BLL.Exceptions;
using FocusFlow.BLL.Options;
using FocusFlow.BLL.Services;
using FocusFlow.DAL.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace FocusFlow.Tests;

public class TokenExpiryTests
{
    private static TokenValidationParameters ValidationParameters(IOptions<JwtOptions> options)
    {
        var value = options.Value;
        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = value.Issuer,
            ValidateAudience = true,
            ValidAudience = value.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(value.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    }

    [Fact]
    public void ExpiredToken_IsRejected()
    {
        var options = TestOptions.Jwt(expiryDays: 7);
        var value = options.Value;
        var now = DateTime.UtcNow;
        var expired = new JwtSecurityToken(
            issuer: value.Issuer,
            audience: value.Audience,
            claims: new[] { new System.Security.Claims.Claim(JwtRegisteredClaimNames.Sub, "7") },
            notBefore: now.AddHours(-2),
            expires: now.AddHours(-1),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(value.Key)),
                SecurityAlgorithms.HmacSha256));

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var token = handler.WriteToken(expired);

        Assert.Throws<SecurityTokenExpiredException>(() =>
            handler.ValidateToken(token, ValidationParameters(options), out _));
    }

    [Fact]
    public void ValidToken_ContainsUserClaimsAndExpiresInConfiguredWindow()
    {
        var options = TestOptions.Jwt(expiryDays: 7);
        var before = DateTime.UtcNow;
        var token = new JwtTokenService(options).CreateAccessToken(7, "alice@example.com", "Alice");

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var principal = handler.ValidateToken(token, ValidationParameters(options), out var validated);

        Assert.Equal("7", principal.FindFirst("sub")?.Value);
        Assert.Equal("alice@example.com", principal.FindFirst("email")?.Value);
        Assert.Equal("Alice", principal.FindFirst("name")?.Value);

        var jwt = Assert.IsType<JwtSecurityToken>(validated);
        Assert.True(jwt.ValidTo >= before.AddDays(7).AddMinutes(-1));
        Assert.True(jwt.ValidTo <= DateTime.UtcNow.AddDays(7).AddMinutes(1));
    }

    [Fact]
    public async Task ExpiredEmailVerificationToken_IsRejected()
    {
        using var db = new TestDatabase();
        var now = new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);
        var user = new User
        {
            FullName = "Alice",
            Email = "alice@example.com",
            PasswordHash = "x",
            EmailVerified = false,
            CreatedAt = now
        };
        db.Context.Users.Add(user);
        db.Context.SaveChanges();

        var tokens = new TokenService();
        const string rawToken = "expired-verification-token";
        db.Context.UserTokens.Add(new UserToken
        {
            UserId = user.UserId,
            TokenHash = tokens.HashToken(rawToken),
            TokenType = TokenType.Verify,
            ExpiresAt = now.AddMinutes(-1),
            IsUsed = false
        });
        db.Context.SaveChanges();

        var auth = new AuthService(
            db.CreateUnitOfWork(),
            new FixedClock(now),
            tokens,
            null!,
            null!,
            TestOptions.App());

        await Assert.ThrowsAsync<ValidationException>(() =>
            auth.VerifyEmailAsync(new VerifyEmailRequest(rawToken)));

        Assert.False(db.Context.Users.Single(u => u.UserId == user.UserId).EmailVerified);
    }

    [Fact]
    public void HashToken_IsStableAndDoesNotExposeRawToken()
    {
        var service = new TokenService();
        var token = service.CreateSecureToken();

        var first = service.HashToken(token);
        var second = service.HashToken(token);

        Assert.Equal(first, second);
        Assert.NotEqual(token, first);
        Assert.Equal(64, first.Length);
        Assert.DoesNotContain('+', token);
        Assert.DoesNotContain('/', token);
        Assert.DoesNotContain('=', token);
    }
}
