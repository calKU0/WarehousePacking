using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace WarehousePacking.Server.Services
{
    /// <summary>
    /// The logged-in operator of this circuit. The source of truth is the login
    /// cookie; page access itself is enforced by [Authorize] (Pages/_Imports.razor).
    /// </summary>
    public class UserSessionService
    {
        private readonly IJSRuntime _js;
        private readonly ClientContext _clientContext;
        private readonly AuthenticationStateProvider _authState;
        private readonly LoginTicketService _tickets;
        private readonly AuthService _authService;
        private readonly NavigationManager _navigation;
        private readonly ILogger<UserSessionService> _logger;

        public string? Username { get; private set; }
        public bool IsLoggedIn => !string.IsNullOrEmpty(Username);

        public UserSessionService(
            IJSRuntime js,
            ClientContext clientContext,
            AuthenticationStateProvider authState,
            LoginTicketService tickets,
            AuthService authService,
            NavigationManager navigation,
            ILogger<UserSessionService> logger)
        {
            _js = js;
            _clientContext = clientContext;
            _authState = authState;
            _tickets = tickets;
            _authService = authService;
            _navigation = navigation;
            _logger = logger;
        }

        public async Task InitializeAsync()
        {
            var state = await _authState.GetAuthenticationStateAsync();
            Username = state.User.Identity?.Name;
            _clientContext.SetUsername(Username);
        }

        /// <summary>Starts the session of an operator whose password was already verified.</summary>
        public async Task LoginAsync(string username)
        {
            if (!await _js.InvokeAsync<bool>("userSession.start", _tickets.Issue(username)))
            {
                throw new InvalidOperationException("Nie udało się utworzyć sesji użytkownika.");
            }

            // The running circuit still carries the anonymous user it connected
            // with. Updating it here avoids a page reload, which would also drop
            // the browser out of fullscreen.
            var state = new AuthenticationState(AuthEndpoints.CreatePrincipal(username));
            ((IHostEnvironmentAuthenticationStateProvider)_authState).SetAuthenticationState(Task.FromResult(state));

            Username = username;
            _clientContext.SetUsername(username);
        }

        /// <summary>Ends the session in the API and the browser, then shows the login page.</summary>
        public async Task LogoutAsync()
        {
            // Not every page with a logout button loads the user (e.g. the dashboard).
            await InitializeAsync();

            if (IsLoggedIn)
            {
                try
                {
                    await _authService.Logout(Username!);
                }
                catch (Exception ex)
                {
                    // An unreachable API must not keep the operator logged in here.
                    _logger.LogWarning(ex, "API logout failed for user {Username}", Username);
                }
            }

            _navigation.NavigateTo("/auth/logout", forceLoad: true);
        }
    }
}
