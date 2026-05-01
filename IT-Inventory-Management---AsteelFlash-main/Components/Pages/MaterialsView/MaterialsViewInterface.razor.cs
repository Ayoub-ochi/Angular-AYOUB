using ITStockM.Components.Pages.CRUDpages;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.Components.Web;
using Radzen;
using Radzen.Blazor;
using ITStockM.Models.ITStockManagment;
using ITStockM.Services;

namespace ITStockM.Components.Pages.MaterialsView
{
    public partial class MaterialsViewInterface
    {

        [Inject]
        protected NavigationManager NavigationManager { get; set; }

        [Inject]
        protected DialogService DialogService { get; set; }

        [Inject]
        protected NotificationService NotificationService { get; set; }

        [Inject]
        protected ProtectedLocalStorage LocalStorage { get; set; }

        [Inject]
        public ITStockManagmentService ITStockManagmentService { get; set; }

        [Inject]
        public CriticalStockEmailNotifier CriticalStockEmailNotifier { get; set; }

        protected IEnumerable<Models.ViewModels.MaterialsListViewModel> materielsList;

        protected int pendingRequests;
        protected int pendingDeliveries;
        protected int stockLeft;
        protected int runingOutOfStock;

        protected List<string> materialStorage = new List<string> { "All", "IT", "PDR", "Repairing", "Irreparable" };

        protected string selectedStorage = "IT";

        protected string search = "";

        protected string userAuth = "";

        protected RadzenDataGrid<Models.ViewModels.MaterialsListViewModel> grid0;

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
            // Slightly below and to the right of the pointer so the tooltip sits "next to" the cursor.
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
            NavigationManager.NavigateTo("/materials-view-interface", replace: true);
        }

        protected override async Task OnInitializedAsync()
        {
            var session = (await LocalStorage.GetAsync<UserSession>("UserSession")).Value;
            userAuth = session.Role;

            var mats = (await ITStockManagmentService.GetMateriels()).Where(m => m.QuantityITStock != 0 || m.QuantityPDRStock !=0);
            var deliveryOrders = await ITStockManagmentService.GetDeliveryOrderMateriels(new Query
            {

                Expand = "DeliveryOrder, Materiel"
            });

            materielsList = mats.AsEnumerable().GroupBy(m => m.MaterielName)
                               .Select(g => new ITStockM.Models.ViewModels.MaterialsListViewModel
                               {
                                   MatName = g.Key,
                                   Qte = g.Sum(m =>  m.QuantityITStock),
                                   Mats = g.ToList(),
                                   Type = g.First().Type,
                                   DeliveryOrders = deliveryOrders.Where(dlo => dlo.Materiel.MaterielName == g.FirstOrDefault().MaterielName).Select(dlo => dlo.DeliveryOrder).ToList() 

                               }).Where(ml => ml.Qte != 0);



            stockLeft = mats.Sum(m => m.QuantityPDRStock + m.QuantityITStock);


            pendingRequests = (await ITStockManagmentService.GetRequests()).Where(r => r.Status != "Done").Count();


            pendingDeliveries = (await ITStockManagmentService.GetOffers()).Where(o => o.Selected == true && o.DeliveryDate.CompareTo(DateTime.Today) > 0).Count();

            runingOutOfStock = mats.Where(m => m.QuantityITStock != 0 || m.QuantityPDRStock != 0).GroupBy(m => m.MaterielName).Select(g => new { nb = g.Sum(m => m.QuantityPDRStock + m.QuantityITStock) }).Where(m => m.nb < 10).Count();

            if (string.Equals(userAuth, "Admin", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(session?.Email))
            {
                await CriticalStockEmailNotifier.NotifyCurrentCriticalStockForLoggedUserAsync(session.Email, session.FullName);
            }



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

            var updated = await DialogService.OpenAsync<MaterialsViewDetails>("", new Dictionary<string, object> { { "deliveryOrderMateriels", dlom.ToList() } ,{ "CurrentCondition", selectedStorage } }, options);

            if (updated != null && updated == true)
            {
                await OnInitializedAsync();
            }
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

            if (selectedStorage == "All")
            {

                materielsList = mats.AsEnumerable().Where(m => m.QuantityPDRStock != 0 || m.QuantityITStock != 0)
                    .GroupBy(m => m.MaterielName)
                                  .Select(g => new ITStockM.Models.ViewModels.MaterialsListViewModel
                                  {
                                      MatName = g.Key,
                                      Qte = g.Sum(dlo => dlo.QuantityPDRStock + dlo.QuantityITStock),
                                      Mats = g.ToList(),
                                      Type = g.First().Type,
                                      DeliveryOrders = deliveryOrderMateriels.Where(dlo => dlo.Materiel.MaterielName == g.FirstOrDefault().MaterielName).Select(dlo => dlo.DeliveryOrder).ToList()
                                  });
            }
            else if (selectedStorage == "PDR")
            {
                materielsList = mats.AsEnumerable().Where(m => m.QuantityPDRStock != 0)
               .GroupBy(dlo => dlo.MaterielName) 
                              .Select(g => new ITStockM.Models.ViewModels.MaterialsListViewModel
                              {
                                  MatName = g.Key,
                                  Qte = g.Sum(dlo => dlo.QuantityPDRStock),
                                  Mats = g.ToList(),
                                  Type = g.First().Type,
                                  DeliveryOrders = deliveryOrderMateriels.Where(dlo => dlo.Materiel.MaterielName == g.FirstOrDefault().MaterielName).Select(dlo => dlo.DeliveryOrder).ToList() 

                              });
            }
            else if (selectedStorage == "IT")
            {
                materielsList = mats.AsEnumerable().Where(m => m.QuantityITStock != 0 )
              .GroupBy(dlo => dlo.MaterielName) 
                             .Select(g => new ITStockM.Models.ViewModels.MaterialsListViewModel
                             {
                                 MatName = g.Key,
                                 Qte = g.Sum(gItem => gItem.QuantityITStock),
                                 Mats = g.ToList(),
                                 Type = g.First().Type,
                                 DeliveryOrders = deliveryOrderMateriels.Where(dlo => dlo.Materiel.MaterielName == g.FirstOrDefault().MaterielName).Select(dlo => dlo.DeliveryOrder).ToList() 

                             });
            }
            else if (selectedStorage == "Irreparable")
            {
                materielsList = mats.AsEnumerable()
               .GroupBy(m => m.MaterielName)
                              .Select(g => new ITStockM.Models.ViewModels.MaterialsListViewModel
                              {
                                  MatName = g.Key,
                                  Qte = g.Sum(m => m.IrreparableQuantity),
                                  Mats = g.ToList(),
                                  Type = g.First().Type,
                                  DeliveryOrders = deliveryOrderMateriels.Where(dlo => dlo.Materiel.MaterielName == g.FirstOrDefault().MaterielName).Select(dlo => dlo.DeliveryOrder).ToList()

                              }).Where(m => m.Qte != 0);
            }
            else if (selectedStorage == "Repairing")
            {
                materielsList = mats.AsEnumerable()
               .GroupBy(m => m.MaterielName)
                              .Select(g => new ITStockM.Models.ViewModels.MaterialsListViewModel
                              {
                                  MatName = g.Key,
                                  Qte = g.Sum(m => m.Repairing_Quantity),
                                  Mats = g.ToList(),
                                  Type = g.First().Type,
                                  DeliveryOrders = deliveryOrderMateriels.Where(dlo => dlo.Materiel.MaterielName == g.FirstOrDefault().MaterielName).Select(dlo => dlo.DeliveryOrder).ToList()

                              }).Where(m => m.Qte != 0);
            }




        }

        protected async Task ExportClick(RadzenSplitButtonItem args)
        {
            if (selectedStorage == "All")
            {
                var query = new Query
                {
                    Filter = "a => a.QuantityITStock != 0 || a.QuantityPDRStock != 0 || a.IrreparableQuantity != 0 || a.Repairing_Quantity != 0",
                    Select = "MaterielName, Type, SerialNumber, QuantityITStock, QuantityPDRStock, Warranty, IrreparableQuantity, Repairing_Quantity"
                };

                if (args?.Value == "csv")
                {
                    await ITStockManagmentService.ExportMaterielsToCSV(query, "All Materials");
                }
                else if (args == null || args.Value == "xlsx")
                {
                    await ITStockManagmentService.ExportMaterielsToExcel(query, "All Materials");
                }
            }

            else if (selectedStorage == "PDR")
            {
                

                if (args?.Value == "csv")
                {
                    await ITStockManagmentService.ExportMaterielsPDRToCSV(new Query{ }, "PDR - Materials");
                }
                else if (args == null || args.Value == "xlsx")
                {
                    await ITStockManagmentService.ExportMaterielsPDRToExcel(new Query { }, "PDR - Materials");
                }
            }
            else
            {

                if (args?.Value == "csv")
                {
                    await ITStockManagmentService.ExportMaterielsITToCSV(new Query { }, "IT - Materials");
                }
                else if (args == null || args.Value == "xlsx")
                {
                    await ITStockManagmentService.ExportMaterielsITToExcel(new Query { }, "IT - Materials");
                }
            }
        }
       

        protected async void NavToRequests()
        {
            
            if (userAuth != "Admin")
            {
                NavigationManager.NavigateTo("/purchase-page");
            }
        }

        protected async void NavToPendingDeliveries()
        {
            
            if (userAuth != "Admin")
            {
                NavigationManager.NavigateTo("/pending-deliveries");
            }
        }

        protected async void MaterialFilter()
        {
            var mats = await ITStockManagmentService.GetMateriels();
            var deliveryOrders = await ITStockManagmentService.GetDeliveryOrderMateriels(new Query
            {

                Expand = "DeliveryOrder, Materiel"
            });
            if (selectedStorage == "All")
            {
                
                materielsList = mats.AsEnumerable().GroupBy(m => m.MaterielName) 
                                   .Select(g => new Models.ViewModels.MaterialsListViewModel
                                   {
                                       MatName = g.Key,
                                       Qte = g.Sum(m => m.QuantityPDRStock + m.QuantityITStock),
                                       Mats = g.ToList(),
                                       Type = g.First().Type,
                                       DeliveryOrders = deliveryOrders.Where(dlo => dlo.Materiel.MaterielName == g.FirstOrDefault().MaterielName).Select(dlo => dlo.DeliveryOrder).ToList() 

                                   }).Where( m => m.Qte != 0);
            }
            else if(selectedStorage == "IT")
            {
                
                materielsList = mats.AsEnumerable()
               .GroupBy(dlo => dlo.MaterielName) 
                              .Select(g => new Models.ViewModels.MaterialsListViewModel
                              {
                                  MatName = g.Key,
                                  Qte =  g.Sum(m => m.QuantityITStock),
                                  Mats = g.ToList(),
                                  Type = g.First().Type,
                                  DeliveryOrders = deliveryOrders.Where(dlo => dlo.Materiel.MaterielName == g.FirstOrDefault().MaterielName).Select(dlo => dlo.DeliveryOrder).ToList() 

                              }).Where(m => m.Qte != 0);
            }
            else if (selectedStorage == "PDR")
            {
                
                materielsList = mats.AsEnumerable()
               .GroupBy(m => m.MaterielName) 
                              .Select(g => new Models.ViewModels.MaterialsListViewModel
                              {
                                  MatName = g.Key,
                                  Qte = g.Sum(m => m.QuantityPDRStock) ,
                                  Mats = g.ToList(),
                                  Type = g.First().Type,
                                  DeliveryOrders = deliveryOrders.Where(dlo => dlo.Materiel.MaterielName == g.FirstOrDefault().MaterielName).Select(dlo => dlo.DeliveryOrder).ToList() 

                              }).Where(m => m.Qte != 0);
            }
            else if(selectedStorage == "Irreparable")
            {
                materielsList = mats.AsEnumerable()
               .GroupBy(m => m.MaterielName)
                              .Select(g => new Models.ViewModels.MaterialsListViewModel
                              {
                                  MatName = g.Key,
                                  Qte = g.Sum(m => m.IrreparableQuantity),
                                  Mats = g.ToList(),
                                  Type = g.First().Type,
                                  DeliveryOrders = deliveryOrders.Where(dlo => dlo.Materiel.MaterielName == g.FirstOrDefault().MaterielName).Select(dlo => dlo.DeliveryOrder).ToList()

                              }).Where(m => m.Qte != 0);
            }
            else if (selectedStorage == "Repairing") {
                materielsList = mats.AsEnumerable()
               .GroupBy(m => m.MaterielName)
                              .Select(g => new Models.ViewModels.MaterialsListViewModel
                              {
                                  MatName = g.Key,
                                  Qte = g.Sum(m => m.Repairing_Quantity),
                                  Mats = g.ToList(),
                                  Type = g.First().Type,
                                  DeliveryOrders = deliveryOrders.Where(dlo => dlo.Materiel.MaterielName == g.FirstOrDefault().MaterielName).Select(dlo => dlo.DeliveryOrder).ToList()

                              }).Where(m => m.Qte != 0);
            }


        }


       

    }

}