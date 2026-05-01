using ITStockM.Components.Pages.CRUDpages;
using ITStockM.Components.Pages.MaterialsView;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Radzen;
using Radzen.Blazor;
using ITStockM.Models.ITStockManagment;

namespace ITStockM.Components.Pages.MaterialsViewPDR
{
    public partial class MaterialsViewInterfacePDR
    {

        [Inject]
        protected NavigationManager NavigationManager { get; set; }

        [Inject]
        protected DialogService DialogService { get; set; }

        [Inject]
        protected NotificationService NotificationService { get; set; }

        [Inject]
        public ITStockManagmentService ITStockManagmentService { get; set; }

        [Inject]
        protected ProtectedLocalStorage LocalStorage { get; set; }

        protected List<Models.ViewModels.MaterialsListViewModel> materielsList;

       
        protected int pendingDeliveries;
        protected int stockLeft;


        protected string search = "";


        protected RadzenDataGrid<Models.ViewModels.MaterialsListViewModel> grid0;
        protected string userAuth = "";

        [SupplyParameterFromQuery(Name = "materialId")]
        public int? MaterialId { get; set; }

        private int? _openedMaterialDetailFromQuery;

        private Materiel? hoveredMaterial = null;
        private bool showPreview = false;
        private double previewX = 0, previewY = 0;

        protected void OnMaterialsRowRender(RowRenderEventArgs<Models.ViewModels.MaterialsListViewModel> args)
        {
            var mat = args.Data?.Mats?.FirstOrDefault();
            if (mat == null)
                return;
            args.Attributes["onmouseenter"] = EventCallback.Factory.Create<MouseEventArgs>(this, e => OnRowMouseEnter(mat, e));
            args.Attributes["onmousemove"] = EventCallback.Factory.Create<MouseEventArgs>(this, OnRowMouseMove);
            args.Attributes["onmouseleave"] = EventCallback.Factory.Create<MouseEventArgs>(this, _ => OnRowMouseLeave());
        }

        void OnRowMouseEnter(Materiel mat, MouseEventArgs e)
        {
            hoveredMaterial = mat;
            showPreview = true;
            SetPreviewPosition(e);
        }

        void OnRowMouseMove(MouseEventArgs e)
        {
            if (!showPreview)
                return;
            SetPreviewPosition(e);
        }

        void SetPreviewPosition(MouseEventArgs e)
        {
            previewX = e.ClientX + 14;
            previewY = e.ClientY + 14;
        }

        void OnRowMouseLeave()
        {
            showPreview = false;
            hoveredMaterial = null;
        }

        protected override async Task OnParametersSetAsync()
        {
            await base.OnParametersSetAsync();
            if (!MaterialId.HasValue || MaterialId.Value <= 0)
            {
                _openedMaterialDetailFromQuery = null;
                return;
            }

            if (_openedMaterialDetailFromQuery == MaterialId)
                return;
            _openedMaterialDetailFromQuery = MaterialId;

            var id = MaterialId.Value;
            await MaterialsDetails(new List<int> { id });
            NavigationManager.NavigateTo("/materials-view-interface-pdr", replace: true);
        }

        protected override async Task OnInitializedAsync()
        {
            
            userAuth = (await LocalStorage.GetAsync<UserSession>("UserSession")).Value.Role;
            var mats = (await ITStockManagmentService.GetMateriels()).Where(m => m.QuantityPDRStock != 0);
            var deliveryOrders = await ITStockManagmentService.GetDeliveryOrderMateriels(new Query
            {
                
                Expand = "DeliveryOrder, Materiel"
            });

            materielsList = mats.AsEnumerable()
                .GroupBy(dlo => dlo.MaterielName) 
                               .Select( g => new Models.ViewModels.MaterialsListViewModel
                               {
                                   MatName = g.Key,
                                   Qte = g.Sum(dlo => dlo.QuantityPDRStock),
                                   Mats = g.ToList(),
                                   Type = g.First().Type,
                                   DeliveryOrders = deliveryOrders.Where(dlo => dlo.Materiel.MaterielName == g.FirstOrDefault().MaterielName).Select(dlo => dlo.DeliveryOrder).ToList() ////lenenana
                                   
                               }).Where( m => m.Qte !=0).ToList();

            

            stockLeft = materielsList.Sum(m => m.Qte);


            
            pendingDeliveries = (await ITStockManagmentService.GetOffers()).Where ( o =>  o.Selected == true && o.DeliveryDate.CompareTo(DateTime.Today)>0 ).Count() ;


            


        }

        protected async Task MaterialsDetails(List<int> matIds)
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

            var filter = $"i => {string.Join(" || ", matIds.Select(id => $"i.MaterielId == {id}"))}";

            var dlom = await ITStockManagmentService.GetDeliveryOrderMateriels(new Query
            {
                Filter = filter,
                Expand = "DeliveryOrder, Materiel"
            });

            await DialogService.OpenAsync<MaterialsViewDetails>(
                "",
                new Dictionary<string, object>
                {
                    { "deliveryOrderMateriels", dlom.ToList() },
                    { "CurrentCondition", "PDR" }
                },
                options);
        }

        protected async Task AssignToIT()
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
            var mats  = await DialogService.OpenAsync<AddMaterialsAssignmentsPDR>("", new Dictionary<string, object> {}, options);

            await OnInitializedAsync();
            search = "";




        }

        protected async Task AddMaterial()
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

            var added = await DialogService.OpenAsync<AddMateriel>("Add Material", null, options);
            if (added != null)
            {
                await OnInitializedAsync();
                search = "";
            }
        }

        protected async Task EditMaterialRow(DataGridRowMouseEventArgs<Models.ViewModels.MaterialsListViewModel> args)
        {
            var materialId = args?.Data?.Mats?.FirstOrDefault()?.Id;
            if (!materialId.HasValue)
            {
                return;
            }

            var options = new DialogOptions
            {
                Style = "min-width: 600px;",
                CssClass = "dialog-animation",
                CloseDialogOnOverlayClick = true,
                Resizable = true,
                Draggable = true,
                CloseDialogOnEsc = true
            };

            var updated = await DialogService.OpenAsync<EditMateriel>("Edit Material", new Dictionary<string, object> { { "Id", materialId.Value } }, options);
            if (updated != null)
            {
                await OnInitializedAsync();
                search = "";
            }
        }

        protected async Task DeleteMaterialGroup(Models.ViewModels.MaterialsListViewModel materialGroup)
        {
            if (materialGroup?.Mats == null || materialGroup.Mats.Count == 0)
            {
                return;
            }

            var confirmed = await DialogService.Confirm($"Supprimer tous les enregistrements pour '{materialGroup.MatName}'?", "Confirmer la suppression");
            if (confirmed != true)
            {
                return;
            }

            try
            {
                foreach (var material in materialGroup.Mats)
                {
                    await ITStockManagmentService.DeleteMateriel(material.Id);
                }

                await OnInitializedAsync();
                search = "";
            }
            catch
            {
                NotificationService.Notify(new NotificationMessage
                {
                    Severity = NotificationSeverity.Error,
                    Summary = "Erreur",
                    Detail = "Impossible de supprimer le groupe de matériels."
                });
            }
        }


        protected async Task Search(ChangeEventArgs args)
        {
            search = $"{args.Value}";

            await grid0.GoToPage(0);

            var mats = await ITStockManagmentService.GetMateriels(new Query { Filter = $@"i => i.MaterielName.Contains(@0) || i.Type.Contains(@0) || i.SerialNumber.Contains(@0)  ", FilterParameters = new object[] { search } });
            var deliveryOrderMateriels = await ITStockManagmentService.GetDeliveryOrderMateriels(new Query
            {
                Expand = "DeliveryOrder, Materiel"
            });
            materielsList = mats
                .AsEnumerable()
                .GroupBy(dlo => dlo.MaterielName) 
                               .Select(g => new ITStockM.Models.ViewModels.MaterialsListViewModel
                               {
                                   MatName = g.Key,
                                   Qte = g.Sum(dlo => dlo.QuantityPDRStock),
                                   Mats = g.ToList(),
                                   Type = g.First().Type,
                                   DeliveryOrders = deliveryOrderMateriels.Where(dlo => dlo.Materiel.MaterielName == g.FirstOrDefault().MaterielName).Select(dlo => dlo.DeliveryOrder).ToList() ////lenenana

                               }).Where(m => m.Qte != 0).ToList();

        }

        protected async Task ExportClick(RadzenSplitButtonItem args)
        {

            if (args?.Value == "csv")
            {
                await ITStockManagmentService.ExportMaterielsPDRToCSV(new Query { }, "PDR - Materials");
            }
            else if (args == null || args.Value == "xlsx")
            {
                await ITStockManagmentService.ExportMaterielsPDRToExcel(new Query { }, "PDR - Materials");
            }
        }

        protected void NavToPendingDeliveries()
        {
            if (userAuth != "Admin")
            {
                NavigationManager.NavigateTo("/pending-deliveries");

            }
            
        }

    }

}