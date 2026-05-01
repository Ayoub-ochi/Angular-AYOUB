using ITStockM.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.WebUtilities;

namespace ITStockM.Components.Pages.auth

{
    public partial class Login  
    {
        [Inject]
        protected IAuthService authService { get; set; }

        [Inject]
        protected EmployeeRoleResolver RoleResolver { get; set; }

        [Inject]
        protected CustomAuthenticationStateProvider authStateProvider { get; set; }
        [Inject]
        protected NavigationManager navigationManager { get; set; }
        [Inject]
        protected CustomAuthenticationStateProvider AuthStateProvider { get; set; }

        private Models.ViewModels.LoginModel loginModel = new();
        private string errorMessage = string.Empty;
        private bool isChecking = true;
        private bool isAlreadyAuthenticated = false;

        protected override async Task OnInitializedAsync()
        {
            var authState = await authStateProvider.GetAuthenticationStateAsync();
            isAlreadyAuthenticated = authState.User.Identity?.IsAuthenticated ?? false;

            if (isAlreadyAuthenticated)
            {
                if (TryGetReturnUrlFromUri(navigationManager.Uri, out var safeReturn))
                    navigationManager.NavigateTo(safeReturn, forceLoad: true);
                else
                    navigationManager.NavigateTo(GetDefaultLandingForCurrentUser(authState), forceLoad: true);
            }
            else
            {
                isChecking = false;
            }
        }

        private async Task HandleLogin()
        {
            var user = await authService.Authenticate(loginModel.Email, loginModel.Password);

            if (user != null)
            {
                await AuthStateProvider.UpdateAuthenticationState(new UserSession
                {
                    Email = user.Email,
                    Role = RoleResolver.ToPolicyRole(user.Post),
                    PostDisplay = user.Post?.Trim(),
                    Id = user.Id,
                    FullName = user.FullName
                });

                navigationManager.NavigateTo(GetDefaultLandingForRole(RoleResolver.ToPolicyRole(user.Post)), forceLoad: true);
            }
            else
            {
                errorMessage = "E-mail ou mot de passe invalide.";
            }
        }

        private static string GetDefaultLandingForRole(string? role)
        {
            return string.Equals(role, "PDR", StringComparison.OrdinalIgnoreCase)
                ? "/materials-view-interface-pdr"
                : "/";
        }

        private static string GetDefaultLandingForCurrentUser(Microsoft.AspNetCore.Components.Authorization.AuthenticationState authState)
        {
            return authState.User.IsInRole("PDR")
                ? "/materials-view-interface-pdr"
                : "/";
        }

        /// <summary>Only same-site relative paths; avoids open redirects and broken API ReturnUrl → access-denied loops.</summary>
        private static bool TryGetReturnUrlFromUri(string uriString, out string path)
        {
            path = "";
            if (string.IsNullOrEmpty(uriString) || !uriString.Contains("ReturnUrl", StringComparison.OrdinalIgnoreCase))
                return false;
            if (!Uri.TryCreate(uriString, UriKind.Absolute, out var uri))
                return false;
            var query = QueryHelpers.ParseQuery(uri.Query);
            if (!query.TryGetValue("ReturnUrl", out var values))
                return false;
            var raw = values.FirstOrDefault();
            if (string.IsNullOrEmpty(raw))
                return false;
            var decoded = Uri.UnescapeDataString(raw);
            if (decoded.StartsWith("//", StringComparison.Ordinal) || decoded.Contains("://", StringComparison.Ordinal))
                return false;
            if (!decoded.StartsWith('/'))
                return false;
            path = decoded;
            return true;
        }
    }
}