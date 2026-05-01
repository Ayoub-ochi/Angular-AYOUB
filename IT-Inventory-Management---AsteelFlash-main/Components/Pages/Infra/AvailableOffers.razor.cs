using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Radzen;
using Radzen.Blazor;
using ITStockM.Services;

namespace ITStockM.Components.Pages.Infra
{
    public partial class AvailableOffers
    {
        [Inject]
        protected DialogService DialogService { get; set; }

        [Inject]
        public ITStockManagmentService ITStockManagmentService { get; set; }

        [Inject]
        protected ProtectedLocalStorage LocalStorage { get; set; }

        protected RadzenDataGrid<Models.ITStockManagment.Offer> grid;

        protected List<Models.ITStockManagment.Offer> offers = new();

        [Parameter]
        public List<int> Id { get; set; }
        protected bool errorVisible;
        RadzenCarousel carousel;
        bool auto = true;
        double interval = 4000;
        int selectedIndex;

        protected override async Task OnInitializedAsync()
        {
            offers = (await ITStockManagmentService.GetOffersByIds(Id)).ToList();
        }

        [Inject]
        public OfferAcceptedEmailNotifier OfferAcceptedEmailNotifier { get; set; }

        public async Task ChooseOffer(Models.ITStockManagment.Offer offer)
        {


            bool? confirm = await DialogService.Confirm("Êtes-vous sûr de vouloir choisir cette offre ?","Confirmation du choix d'offre");
            if (confirm != true)
            {
                return;
            }
            DialogService.Close(null);
            _ = InvokeAsync(async () =>
            {
                offer.Selected = true;
                await ITStockManagmentService.UpdateOffer(offer.Id, offer);

                foreach (ITStockM.Models.ITStockManagment.Offer item in offers)
                {
                    if (item.Id != offer.Id)
                    {
                        item.Selected = false;
                        await ITStockManagmentService.UpdateOffer(item.Id, item);
                    }
                }
                var session = (await LocalStorage.GetAsync<UserSession>("UserSession")).Value;
                var approver = await ITStockManagmentService.GetEmployeeById(session.Id);
                _ = await OfferAcceptedEmailNotifier.NotifyAsync(offer, approver);
            


                DialogService.Close();
            });

            await DialogService.OpenAsync<LoadingScreen>("", null
                , new DialogOptions() { ShowTitle = false, Style = "width:100%;height:100%;", CloseDialogOnEsc = false });




        }

        public async Task RefuseOffer(Models.ITStockManagment.Offer offer)
        {
            bool? confirm = await DialogService.Confirm(
                "Êtes-vous sûr de vouloir refuser cette offre ?",
                "Confirmation du refus");

            if (confirm != true)
            {
                return;
            }

            offer.Selected = false;
            await ITStockManagmentService.UpdateOffer(offer.Id, offer);

            offers = offers.Where(o => o.Id != offer.Id).ToList();

            if (offers.Count == 0)
            {
                DialogService.Close();
                return;
            }

            if (selectedIndex >= offers.Count)
            {
                selectedIndex = offers.Count - 1;
            }

            StateHasChanged();
        }
       



        

    }


}