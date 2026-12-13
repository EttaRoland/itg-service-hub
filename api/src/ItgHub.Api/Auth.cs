using System.Security.Claims;
using System.Text.Encodings.Web;
using ItgHub.Application;
using ItgHub.Domain;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace ItgHub.Api;

/// <summary>
/// LOCAL MODE ONLY. Lets you "sign in" by sending X-Demo-User and X-Demo-Role headers,
/// so you can try every role without a Google account. Never registered in cloud mode.
/// </summary>
public class DevAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public DevAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> o, ILoggerFactory l, UrlEncoder e)
        : base(o, l, e) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var email = Request.Headers["X-Demo-User"].FirstOrDefault() ?? "demo.user@itg.local";
        var role = Request.Headers["X-Demo-Role"].FirstOrDefault() ?? Roles.Requester;
        if (role is not (Roles.Requester or Roles.Agent or Roles.Admin))
            return Task.FromResult(AuthenticateResult.Fail("Unknown role."));

        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Email, email), new Claim(ClaimTypes.Name, email), new Claim(ClaimTypes.Role, role)
        }, Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }
}

/// <summary>
/// CLOUD MODE. Google sign-in tokens carry an email but no role, so roles come from configuration
/// (Auth:Admins / Auth:Agents, comma-separated emails). Everyone else is a Requester.
/// </summary>
public class RoleClaimsTransformation : IClaimsTransformation
{
    private readonly HashSet<string> _admins, _agents;

    public RoleClaimsTransformation(IConfiguration config)
    {
        static HashSet<string> Parse(string? v) => (v ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        _admins = Parse(config["Auth:Admins"]);
        _agents = Parse(config["Auth:Agents"]);
    }

    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity is not ClaimsIdentity id || !id.IsAuthenticated || principal.IsInRole(Roles.Requester)
            || principal.IsInRole(Roles.Agent) || principal.IsInRole(Roles.Admin))
            return Task.FromResult(principal);

        var email = principal.FindFirstValue(ClaimTypes.Email) ?? principal.FindFirstValue("email") ?? "";
        var role = _admins.Contains(email) ? Roles.Admin : _agents.Contains(email) ? Roles.Agent : Roles.Requester;
        id.AddClaim(new Claim(ClaimTypes.Role, role));
        if (principal.FindFirst(ClaimTypes.Email) is null) id.AddClaim(new Claim(ClaimTypes.Email, email));
        return Task.FromResult(principal);
    }
}

public static class UserExtensions
{
    public static CurrentUser ToCurrentUser(this ClaimsPrincipal p)
    {
        var email = p.FindFirstValue(ClaimTypes.Email) ?? "unknown";
        var role = p.IsInRole(Roles.Admin) ? Roles.Admin : p.IsInRole(Roles.Agent) ? Roles.Agent : Roles.Requester;
        return new CurrentUser(email, role);
    }
}
