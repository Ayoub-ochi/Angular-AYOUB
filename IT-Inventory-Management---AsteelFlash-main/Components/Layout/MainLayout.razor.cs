using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.JSInterop;
using Radzen;

namespace ITStockM.Components.Layout
{
    public partial class MainLayout
    {
        
        [Inject]
        protected NavigationManager NavigationManager { get; set; }

        [Inject]
        protected ProtectedLocalStorage LocalStorage { get; set; }

        [Inject]
        protected ITStockManagmentService ITStockManagmentService { get; set; }

        private bool sidebarExpanded = true;

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                try { await JS.InvokeVoidAsync("BgAnimation.init"); } catch { }

                try
                {
                    var session = (await LocalStorage.GetAsync<UserSession>("UserSession")).Value;
                    if (session != null &&
                        !string.Equals(session.Role, "Employee", StringComparison.OrdinalIgnoreCase))
                    {
                        await JS.InvokeVoidAsync(
                            "AsteelTutorial.init",
                            session.Id,
                            session.FullName,
                            session.Role,
                            false);
                    }
                }
                catch { }
            }
        }

        public async ValueTask DisposeAsync()
        {
            await JS.InvokeVoidAsync("BgAnimation.restart");
        }
    }
}
