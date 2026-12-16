using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace WarehousePacking.Server.Services;

/// <summary>HTTP endpoints that set and clear the login cookie.</summary>
public static class AuthEndpoints
{
    public sealed record SessionRequest(string? Ticket);

    public static void MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/auth/session", async (SessionRequest request, LoginTicketService tickets, HttpContext context) =>
        {
            var username = string.IsNullOrEmpty(request.Ticket) ? null : tickets.Redeem(request.Ticket);
            if (string.IsNullOrEmpty(username))
            {
                return Results.BadRequest();
            }

            await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, CreatePrincipal(username));
            return Results.NoContent();
        });

        endpoints.MapGet("/auth/logout", async (HttpContext context) =>
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Redirect("/login");
        });
    }

    public static ClaimsPrincipal CreatePrincipal(string username) =>
        new(new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, username)],
            CookieAuthenticationDefaults.AuthenticationScheme));
}
