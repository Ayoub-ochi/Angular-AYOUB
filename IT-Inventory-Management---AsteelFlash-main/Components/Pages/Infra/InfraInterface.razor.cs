using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Radzen;
using Radzen.Blazor;
using ITStockM.Services;


namespace ITStockM.Components.Pages.Infra
{
    public partial class InfraInterface
    {
        [Inject]
        protected IJSRuntime JSRuntime { get; set; }

        [Inject]
        protected DialogService DialogService { get; set; }

        [Inject]
        protected NotificationService NotificationService { get; set; }

        [Inject]
        protected ProtectedLocalStorage LocalStorage { get; set; }

        [Inject]
        public ITStockManagmentService ITStockManagmentService { get; set; }

        

        [Inject]
        public NewRequestEmailNotifier NewRequestEmailNotifier { get; set; }

        protected bool errorVisible;
        protected List<string> requestOptions = new List<string>() { "Mettre à jour le projet", "Projet existant" };
        protected List<string> materialTypes = new List<string>() { "HardWare", "SoftWare", "Mosue", "KeyBoard", "Laptop", "Mini Pc", "Backpack", "Headphone", "Monitor" };
        protected List<string> status = new List<string>() { "Normal", "Urgent", "Critical" };

        string fileName;
        long? fileSize;
        string filevalue;

        protected List<string> projectNames;




        protected string search = "";



        //Requets list
        protected IEnumerable<Models.ITStockManagment.Request> requests;
   
        protected RadzenDataGrid<Models.ITStockManagment.Request> grid0;


        //Offers
        protected RadzenDataGrid<Models.ViewModels.InfraViewModel> grid1;

        protected Models.ITStockManagment.Request request;
        protected IEnumerable<Models.ITStockManagment.Offer> offers;

        protected IEnumerable<Models.ViewModels.InfraViewModel> groupedOffers;

        RadzenCarousel carousel;
        RadzenCarousel carousel1;

        bool auto = true;
        bool auto1 = true;

        double interval = 4000;
        double interval1 = 4000;





        int selectedIndex;
        int selectedIndex1;
        protected async Task EditRow(DataGridRowMouseEventArgs<Models.ITStockManagment.Request> args)
        {
            var options = new DialogOptions
            {
                Style = "min-width: 600px;", 
                CssClass = "dialog-animation", 
                Width= "900px",
                CloseDialogOnOverlayClick = true,
                Resizable = true,
                Draggable = true,
                CloseDialogOnEsc = true
            };

            await DialogService.OpenAsync<EditRequest>("", new Dictionary<string, object> { { "Id", args.Data.Id } },options);
        }

       
        protected async Task EditCard(int Id)
        {
            var options = new DialogOptions
            {
                Style = "min-width: 600px;", 
                CssClass = "dialog-animation", 
                Width = "900px",
                CloseDialogOnOverlayClick = true,
                Resizable = true,
                Draggable = true,
                CloseDialogOnEsc = true

            };
            await DialogService.OpenAsync<EditRequest>("", new Dictionary<string, object> { { "Id", Id } },options);
        }

        protected async Task GridDeleteButtonClick(MouseEventArgs args, Models.ITStockManagment.Request request)
        {
            try
            {
                if (await DialogService.Confirm("Êtes-vous sûr de vouloir supprimer cet enregistrement ?") == true)
                {
                    var deleteResult = await ITStockManagmentService.DeleteRequest(request.Id);

                    if (deleteResult != null)
                    {
                        await grid0.Reload();
                    }
                }
            }
            catch (Exception ex)
            {
                NotificationService.Notify(new NotificationMessage
                {
                    Severity = NotificationSeverity.Error,
                    Summary = $"Error",
                    Detail = $"Impossible de supprimer la demande"
                });
            }
        }

        protected override async Task OnInitializedAsync()
        {


            var allRequests = await ITStockManagmentService.GetRequests(new Query {Expand = "Employee" });

            offers = await ITStockManagmentService.GetOffers(new Query { Filter = $@"i => i.Request.Status != @0", FilterParameters = new object[] { "Done" }, Expand = "Request,Supplier" });


            var requestIdsWithOffers = offers.Select(o => o.RequestId).Distinct().ToList();


            requests = allRequests.Where(r => !requestIdsWithOffers.Contains(r.Id) && r.Status != "Done").OrderByDescending(r => r.Date);

            groupedOffers = offers
                .GroupBy(o => new { o.RequestId, o.Request.Title })
                .Select(group => new
                {
                    RequestId = group.Key.RequestId,
                    RequestTitle = group.Key.Title,
                    OffreId = group.Select(o => o.Id).ToList(),
                    OffersAvai = group.Select(o => o.Id).ToList().Count,
                    offers = group

                }).Where( o => o.offers.All(o => o.Selected != true))
                .Select(group => new Models.ViewModels.InfraViewModel
                 {
                     RequestId = group.RequestId,
                     RequestTitle = group.RequestTitle,
                     OffreId = group.OffreId,
                     OffersAvai = group.OffreId.Count
                 }); // tw nzyd nchouf kifeh noptimizeha



            request = new Models.ITStockManagment.Request();

          

            projectNames = (await ITStockManagmentService.GetProjects()).Select(p => p.ProjectName).ToList();
        }


        protected async Task FormSubmit()
        {
            try
            {
                _ = InvokeAsync(async () =>
                {
                    var session = (await LocalStorage.GetAsync<UserSession>("UserSession")).Value;
                    request.EmployeeId = session.Id;
                    request.Date = DateTime.Now;
                    request = await ITStockManagmentService.CreateRequest(request);
                    _ = await NewRequestEmailNotifier.NotifyAsync(request);
                
                    request = new Models.ITStockManagment.Request();
                    await grid0.Reload();
                   
                    DialogService.Close();

                    
                    await JSRuntime.InvokeVoidAsync("scrollToElement", "scrollback");

                    NotificationService.Notify(new NotificationMessage
                    {
                        Severity = NotificationSeverity.Success,
                        Summary = "Succès",
                        Detail = "Demande envoyée avec succès",
                        Duration = 4000
                    });


                    
                    


                });
                await DialogService.OpenAsync<LoadingScreen>("", null
               , new DialogOptions() { ShowTitle = false, Style = "width:100%;height:100%;", CloseDialogOnEsc = false });

               
                

            }
            catch (Exception ex)
            {
                errorVisible = true;
            }
        }

        
        




        protected async Task EditRowOffer(DataGridRowMouseEventArgs<Models.ViewModels.InfraViewModel> args)
        {
            var requestIdsWithOffers = offers.Select(o => o.RequestId).Distinct().ToList();
            var offersIds = offers
            .Where(o => o.RequestId == args.Data.RequestId)
            .Select(o => o.Id)
            .ToList();
            var options = new DialogOptions
            {
                Style = "min-width: 600px;", 
                CssClass = "dialog-animation", 
                CloseDialogOnOverlayClick = true,
                Resizable = true,
                Draggable = true,
                CloseDialogOnEsc = true
                
            };
            await DialogService.OpenAsync<AvailableOffers>("", new Dictionary<string, object> { { "Id", offersIds } }, options);
            await grid1.Reload();
        }
        protected async Task EditCardOffer(int Id)
        {
            var requestIdsWithOffers = offers.Select(o => o.RequestId).Distinct().ToList();
            var offersIds = offers
            .Where(o => o.RequestId == Id)
            .Select(o => o.Id)
            .ToList();
            var options = new DialogOptions
            {
                Style = "min-width: 600px;", 
                CssClass = "dialog-animation",
                CloseDialogOnOverlayClick = true,
                Resizable = true,
                Draggable = true,
                CloseDialogOnEsc = true
            };
            await DialogService.OpenAsync<AvailableOffers>("", new Dictionary<string, object> { { "Id", offersIds } }, options);
            await grid1.Reload();
        }

        private async Task OnFileUpload(UploadChangeEventArgs args)
        {
            var file = args.Files.FirstOrDefault();
            if (file != null)
            {
                using (var stream = file.OpenReadStream(maxAllowedSize: 10 * 1024 * 1024))
                {
                    var buffer = new byte[stream.Length];
                    await stream.ReadAsync(buffer, 0, buffer.Length);
                    request.File = buffer;

                    request.FileExtension = Path.GetExtension(file.Name);

                    request.FileName = file.Name;

                }
            }
        }


        


        

        BadgeStyle GetStatusStyles(string status)
        {
            return status?.ToLower() switch
            {
                "urgent" => BadgeStyle.Warning,
                "normal" => BadgeStyle.Success,
                "critical" => BadgeStyle.Danger,
                "" => BadgeStyle.Info,
                _ => BadgeStyle.Light
            };
        }
        private BadgeStyle GetStatusStyle(string status)
        {
            return status?.ToLower() switch
            {
                "urgent" => BadgeStyle.Warning,
                "normal" => BadgeStyle.Success,
                "critical" => BadgeStyle.Danger,
                _ => BadgeStyle.Secondary
            };
        }




    }

}