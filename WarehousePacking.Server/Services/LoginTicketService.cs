using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace WarehousePacking.Server.Services;

/// <summary>
/// Short-lived encrypted proof that the API accepted an operator's password.
///
/// Credentials are checked inside the Blazor circuit, but a cookie can only be
/// set on an HTTP response. The circuit issues a ticket and the browser trades
/// it for the cookie at /auth/session.
/// </summary>
public sealed class LoginTicketService
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(1);

    private readonly ITimeLimitedDataProtector _protector;

    public LoginTicketService(IDataProtectionProvider provider)
    {
        _protector = provider
            .CreateProtector("WarehousePacking.LoginTicket")
            .ToTimeLimitedDataProtector();
    }

    public string Issue(string username) => _protector.Protect(username, Lifetime);

    /// <summary>Returns the username, or null when the ticket is forged or expired.</summary>
    public string? Redeem(string ticket)
    {
        try
        {
            return _protector.Unprotect(ticket);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
