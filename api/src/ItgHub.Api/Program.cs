using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using ItgHub.Api;
using ItgHub.Application;
using ItgHub.Domain;
using ItgHub.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
// APP_MODE: cloud (real Google sign-in, default) | local (your laptop) | demo (public demo with fake data).
var mode = (config["APP_MODE"] ?? "cloud").ToLowerInvariant();
var localMode = mode is "local" or "demo";   // both use the demo sign-in headers

// Behind a host like Render, the real visitor IP arrives in X-Forwarded-For.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownNetworks.Clear();
    o.KnownProxies.Clear();
});
// Basic abuse protection for a public demo: 120 requests per minute per visitor.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.AddInfrastructure(config);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c => c.SwaggerDoc("v1", new() { Title = "ITG Service Hub API", Version = "v1" }));

// ---- Authentication: fake headers locally, Google tokens in the cloud ----
if (localMode)
{
    builder.Services.AddAuthentication("Dev").AddScheme<AuthenticationSchemeOptions, DevAuthHandler>("Dev", null);
}
else
{
    builder.Services.AddAuthentication("Bearer").AddJwtBearer("Bearer", o =>
    {
        o.Authority = "https://accounts.google.com";
        o.TokenValidationParameters.ValidAudience = config["Auth:GoogleClientId"];
    });
}
builder.Services.AddTransient<IClaimsTransformation, RoleClaimsTransformation>();

// ---- Authorization (RBAC) ----
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Staff", p => p.RequireRole(Roles.Agent, Roles.Admin))
    .AddPolicy("AdminOnly", p => p.RequireRole(Roles.Admin));

var app = builder.Build();

app.UseForwardedHeaders();
app.UseRateLimiter();

// Turn validation errors into clean 400 responses instead of crashes.
app.UseExceptionHandler(h => h.Run(async ctx =>
{
    var ex = ctx.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
    ctx.Response.StatusCode = ex switch
    {
        ArgumentException => StatusCodes.Status400BadRequest,
        UnauthorizedAccessException => StatusCodes.Status403Forbidden,
        _ => StatusCodes.Status500InternalServerError
    };
    await ctx.Response.WriteAsJsonAsync(new { error = ex is ArgumentException or UnauthorizedAccessException ? ex.Message : "Unexpected error." });
}));

app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();

// Create tables on first start (ADR-0002 explains why we move to migrations later).
// Retry because the database container may need a few seconds.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    for (var attempt = 1; ; attempt++)
    {
        try { db.Database.EnsureCreated(); break; }
        catch when (attempt < 10) { Thread.Sleep(2000); }
    }
}

if (mode == "demo")
{
    using var seedScope = app.Services.CreateScope();
    DemoData.Seed(seedScope.ServiceProvider.GetRequiredService<AppDbContext>());
}

app.MapGet("/health", () => Results.Ok(new { status = "ok", mode }));
// Lets the UI show a "demo" banner. No sign-in needed; reveals nothing sensitive.
app.MapGet("/api/config", () => Results.Ok(new { mode })).AllowAnonymous();

var api = app.MapGroup("/api").RequireAuthorization();

api.MapGet("/me", (HttpContext ctx) => Results.Ok(ctx.User.ToCurrentUser()));

api.MapGet("/tickets", async (HttpContext ctx, TicketService svc, TicketStatus? status, int? page, int? pageSize, CancellationToken ct) =>
{
    var (items, total) = await svc.ListAsync(ctx.User.ToCurrentUser(), status, page ?? 1, pageSize ?? 20, ct);
    return Results.Ok(new { items, total });
});

api.MapGet("/tickets/{id:guid}", async (HttpContext ctx, TicketService svc, Guid id, CancellationToken ct) =>
    await svc.GetAsync(ctx.User.ToCurrentUser(), id, ct) is { } t ? Results.Ok(t) : Results.NotFound());

api.MapPost("/tickets", async (HttpContext ctx, TicketService svc, CreateTicketRequest req, CancellationToken ct) =>
{
    var ticket = await svc.CreateAsync(ctx.User.ToCurrentUser(), req, ct);
    return Results.Created($"/api/tickets/{ticket.Id}", ticket);
});

api.MapPatch("/tickets/{id:guid}/status", async (HttpContext ctx, TicketService svc, Guid id, [FromBody] StatusBody body, CancellationToken ct) =>
    await svc.ChangeStatusAsync(ctx.User.ToCurrentUser(), id, body.Status, ct) is { } t ? Results.Ok(t) : Results.NotFound())
    .RequireAuthorization("Staff");

api.MapPost("/chat", async (TicketService svc, ChatBody body, CancellationToken ct) =>
    Results.Ok(await svc.ChatAsync(body.Message, ct)));

api.MapGet("/audit", async (TicketService svc, CancellationToken ct) => Results.Ok(await svc.AuditAsync(ct)))
    .RequireAuthorization("AdminOnly");

// Serve the built React app from the same server (used by the single-container demo deployment).
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapFallbackToFile("index.html");

app.Run();

public record StatusBody(TicketStatus Status);
public record ChatBody(string Message);
