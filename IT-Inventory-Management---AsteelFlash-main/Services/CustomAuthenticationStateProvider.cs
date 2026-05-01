using System.Security.Claims;
using ITStockM.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

public class CustomAuthenticationStateProvider : AuthenticationStateProvider
{
    private readonly ProtectedLocalStorage _localStorage;
    private readonly IAuthService _authService;
    private readonly EmployeeRoleResolver _roleResolver;

    public CustomAuthenticationStateProvider(
        ProtectedLocalStorage localStorage,
        IAuthService authService,
        EmployeeRoleResolver roleResolver)
    {
        _localStorage = localStorage;
        _authService = authService;
        _roleResolver = roleResolver;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        try
        {
            var userSessionStorageResult = await  _localStorage.GetAsync<UserSession>("UserSession");
            var userSession = userSessionStorageResult.Success ? userSessionStorageResult.Value : null;

            if (userSession == null)
                return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));

            
            var user = await _authService.GetUserByEmail(userSession.Email);
            if (user == null)
                return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));

            var policyRole = _roleResolver.ToPolicyRole(user.Post);
            var postDisplay = user.Post?.Trim() ?? string.Empty;
            if (!string.Equals(userSession.Role, policyRole, StringComparison.Ordinal)
                || !string.Equals(userSession.PostDisplay, postDisplay, StringComparison.Ordinal))
            {
                userSession.Role = policyRole;
                userSession.PostDisplay = postDisplay;
                try
                {
                    await _localStorage.SetAsync("UserSession", userSession);
                }
                catch
                {
                    /* stockage indisponible (prérendu, etc.) */
                }
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Email),
                new Claim(ClaimTypes.Role, policyRole),
                new Claim("FullName", user.FullName)
            };

            var identity = new ClaimsIdentity(claims, "CustomAuth");
            return new AuthenticationState(new ClaimsPrincipal(identity));
        }
        catch
        {
            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
        }
    }

    public async Task UpdateAuthenticationState(UserSession userSession)
    {
        ClaimsPrincipal claimsPrincipal;

        if (userSession != null)
        {
            await  _localStorage.SetAsync("UserSession", userSession);
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, userSession.Email),
                new Claim(ClaimTypes.Role, userSession.Role),
                new Claim("FullName", userSession.FullName)

            };
            claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims, "CustomAuth"));
        }
        else
        {
            await  _localStorage.DeleteAsync("UserSession");
            claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity());
        }

        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(claimsPrincipal)));
    }
}

public class UserSession
{
    public int Id { get; set; }
    public string Email { get; set; }
    /// <summary>Rôle canonique (SuperAdmin, Admin, Purchasing, PDR) pour l’autorisation.</summary>
    public string Role { get; set; }

    /// <summary>Libellé affiché (valeur <c>Employee.Post</c> en base).</summary>
    public string PostDisplay { get; set; }

    public string FullName { get; set; }

    public DateTime ExpiryTime { get; set; } = DateTime.UtcNow.AddDays(7);
}