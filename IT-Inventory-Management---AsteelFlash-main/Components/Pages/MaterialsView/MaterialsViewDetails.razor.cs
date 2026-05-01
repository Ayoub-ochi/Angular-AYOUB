using ITStockM.Components.Pages.CRUDpages;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Radzen;
using Radzen.Blazor;
using ITStockM.Models.ITStockManagment;

namespace ITStockM.Components.Pages.MaterialsView
{
    public partial class MaterialsViewDetails
    {
        [Inject]
        protected DialogService DialogService { get; set; }

        [Inject]
        protected ProtectedLocalStorage LocalStorage { get; set; }

        [Inject]
        public ITStockManagmentService ITStockManagmentService { get; set; }

        [Inject]
        protected IJSRuntime JS { get; set; }

        [Inject]
        protected NavigationManager NavManager { get; set; }

        [Parameter]
        public List<DeliveryOrderMateriel> deliveryOrderMateriels { get; set; }

        [Parameter]
        public string CurrentCondition { get; set; }

        protected RadzenDataGrid<DeliveryOrderMateriel> grid0;

        protected string Role;

        private int activeTab = 0;

        private List<Materiel> loadedMateriels = new();

        private Materiel? HeaderMateriel =>
            loadedMateriels.FirstOrDefault()
            ?? deliveryOrderMateriels?.FirstOrDefault()?.Materiel;

        private int DonutIt => SumStock(m => m.QuantityITStock);
        private int DonutPdr => SumStock(m => m.QuantityPDRStock);
        private int DonutRepair => SumStock(m => m.Repairing_Quantity);
        private int DonutIrrep => SumStock(m => m.IrreparableQuantity);

        private int SumStock(Func<Materiel, int> selector)
        {
            if (loadedMateriels.Count > 0)
                return loadedMateriels.Sum(selector);
            if (deliveryOrderMateriels == null || deliveryOrderMateriels.Count == 0)
                return 0;
            return deliveryOrderMateriels
                .GroupBy(d => d.MaterielId)
                .Select(g => g.First().Materiel)
                .Sum(selector);
        }

        protected IEnumerable<AssignmentMateriel> AssignmentHistory =>
            loadedMateriels
                .SelectMany(m => m.AssignmentMateriels ?? Enumerable.Empty<AssignmentMateriel>())
                .OrderByDescending(am => am.Assignment?.Date ?? DateTime.MinValue)
                .ToList();

        protected static string AssigneeDisplayName(AssignmentMateriel am)
        {
            if (am?.Assignment == null)
                return "—";
            return am.Assignment.AssignedEmployee?.FullName
                ?? am.Assignment.Employee?.FullName
                ?? (am.Assignment.AssignedTo.HasValue ? $"ID {am.Assignment.AssignedTo}" : "—");
        }

        protected override async Task OnInitializedAsync()
        {
            Role = (await LocalStorage.GetAsync<UserSession>("UserSession")).Value.Role;
            await LoadMaterielsExpandedAsync();
        }

        private async Task LoadMaterielsExpandedAsync()
        {
            if (deliveryOrderMateriels == null || deliveryOrderMateriels.Count == 0)
                return;
            var ids = deliveryOrderMateriels.Select(d => d.MaterielId).Distinct().ToList();
            if (ids.Count == 0)
                return;
            var filter = $"i => {string.Join(" || ", ids.Select(id => $"i.Id == {id}"))}";
            var query = new Query
            {
                Filter = filter,
                Expand = "AssignmentMateriels.Assignment.AssignedEmployee, AssignmentMateriels.Assignment.Employee, DeliveryOrderMateriels.DeliveryOrder"
            };
            loadedMateriels = (await ITStockManagmentService.GetMateriels(query)).ToList();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (activeTab == 0 && HeaderMateriel != null)
            {
                await JS.InvokeVoidAsync("AfCharts.renderStockDonut", "af-stock-donut",
                    DonutIt, DonutPdr, DonutRepair, DonutIrrep);
            }
        }

        protected async Task ExportPdf()
        {
            await ITStockManagmentService.ExportMaterielsToExcel();
        }

        protected async void ChangeCondition()
        {
            var options = new DialogOptions
            {
                Style = "min-width: 600px;",
                CssClass = "dialog-animation",
                CloseDialogOnOverlayClick = true,
                Resizable = true,
                Draggable = true,
                CloseDialogOnEsc = true
            };
            var updated = await DialogService.OpenAsync<ConfirmConditionChange>("", new Dictionary<string, object> { { "MaxQte", deliveryOrderMateriels.FirstOrDefault().Materiel.QuantityITStock }, { "HasSN", deliveryOrderMateriels.FirstOrDefault().Materiel.SerialNumber != null }, { "materiels", deliveryOrderMateriels.Select(dlm => dlm.Materiel).Where(m => m.QuantityITStock != 0).ToList() }, { "CurrentCondition", CurrentCondition } }, options);
            if (updated != null && updated == true)
            {
                DialogService.Close(true);
            }
        }
    }
}
