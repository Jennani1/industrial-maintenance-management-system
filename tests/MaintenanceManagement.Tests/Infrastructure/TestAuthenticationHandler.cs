using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MaintenanceManagement.Tests.Infrastructure;

public class TestAuthenticationHandler
    : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "TestAuthentication";

    public TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult>
        HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(
                "X-Test-UserId", out var userId) ||
            !Request.Headers.TryGetValue(
                "X-Test-Email", out var email) ||
            !Request.Headers.TryGetValue(
                "X-Test-Role", out var role))
        {
            return Task.FromResult(
                AuthenticateResult.NoResult());
        }

        if (string.IsNullOrWhiteSpace(userId.ToString()) ||
            string.IsNullOrWhiteSpace(email.ToString()) ||
            string.IsNullOrWhiteSpace(role.ToString()))
        {
            return Task.FromResult(
                AuthenticateResult.Fail(
                    "Invalid test authentication headers."));
        }

        var claims = new[]
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                userId.ToString()),

            new Claim(
                ClaimTypes.Name,
                email.ToString()),

            new Claim(
                ClaimTypes.Email,
                email.ToString()),

            new Claim(
                ClaimTypes.Role,
                role.ToString())
        };

        var identity = new ClaimsIdentity(
            claims,
            SchemeName);

        var principal = new ClaimsPrincipal(identity);

        var ticket = new AuthenticationTicket(
            principal,
            SchemeName);

        return Task.FromResult(
            AuthenticateResult.Success(ticket));
    }
}