using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using Radzen;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;


namespace ITStockM.Components.Layout
{
    public partial class SideLayout : IDisposable
    {
      
        [Inject]
        protected NavigationManager NavigationManager { get; set; }

        [Inject]
        protected ProtectedLocalStorage LocalStorage { get; set; }

        [Inject]
        public IJSRuntime JS { get; set; }

        [Inject]
        public ITStockManagmentService ITStockManagmentService { get; set; }

        [Inject]
        public ThemeService ThemeService { get; set; }

        bool sidebarExpanded = true;

        protected string user ;
        protected string userRole;

        protected int orderNumbersNF = 0;

        string theme ;
        protected override async Task OnInitializedAsync()
        {
            var session = (await LocalStorage.GetAsync<UserSession>("UserSession")).Value;
            user = session?.FullName ?? "Utilisateur";
            userRole = session?.PostDisplay ?? session?.Role ?? "Rôle inconnu";
            orderNumbersNF = (await ITStockManagmentService.GetDeliveryOrders()).Where(dlo => dlo.OrderNumber == null).Count();
            NavigationManager.LocationChanged += HandleLocationChanged;

              theme = (await LocalStorage.GetAsync<string>("theme")).Value;
            if (theme != null)
            {
                ThemeService.SetTheme(theme);
                
            }
            else
            {
               await LocalStorage.SetAsync("theme", "humanistic");
                ThemeService.SetTheme("humanistic");
            }
                
        }

        protected string UserInitials
        {
            get
            {
                if (string.IsNullOrWhiteSpace(user))
                {
                    return "U";
                }

                var parts = user
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Take(2)
                    .Select(p => char.ToUpperInvariant(p[0]));

                var initials = string.Concat(parts);
                return string.IsNullOrWhiteSpace(initials) ? "U" : initials;
            }
        }


        void SidebarToggleClick()
        {
            sidebarExpanded = !sidebarExpanded;

        }
        
        async void ChangeTheme()
        {
            if (ThemeService.Theme == "humanistic")
            {
                ThemeService.SetTheme("humanistic-dark");
                theme = "humanistic-dark";
                await LocalStorage.SetAsync("theme", "humanistic-dark");
            }
            else
            {
                ThemeService.SetTheme("humanistic");
                theme = "humanistic";
                await LocalStorage.SetAsync("theme", "humanistic");
            }
            await JS.InvokeVoidAsync("BgAnimation.restart");
            StateHasChanged();
        }

        protected bool IsDeliveryOrderHistoryActive =>
            NavigationManager.Uri.Contains("/delivery-order-history", StringComparison.OrdinalIgnoreCase);

        private async Task RelaunchTutorial()
        {
            try
            {
                var session = (await LocalStorage.GetAsync<UserSession>("UserSession")).Value;
                if (session != null &&
                    !string.Equals(session.Role, "Employee", StringComparison.OrdinalIgnoreCase))
                {
                    await JS.InvokeVoidAsync(
                        "AsteelTutorial.restart",
                        session.Id,
                        session.FullName,
                        session.Role);
                }
            }
            catch { }
        }

        private void HandleLocationChanged(object? sender, LocationChangedEventArgs e)
        {
            InvokeAsync(StateHasChanged);
        }

        public void Dispose()
        {
            NavigationManager.LocationChanged -= HandleLocationChanged;
        }



    }
}