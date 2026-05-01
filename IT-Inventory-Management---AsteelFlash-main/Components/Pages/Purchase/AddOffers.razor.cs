using ITStockM.Models.ITStockManagment;
using ITStockM.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Radzen;

namespace ITStockM.Components.Pages.Purchase
{
    public partial class AddOffers
    {
        [Inject]
        protected DialogService DialogService { get; set; }

        [Inject]
        public ITStockManagmentService ITStockManagmentService { get; set; }

        [Inject]
        public NewOfferEmailNotifier NewOfferEmailNotifier { get; set; }

        [Inject]
        public NotificationService NotificationService { get; set; }

        [Parameter]
        public int Id { get; set; }

        protected Offer offer;
        protected string requestTitle = "";
        protected IEnumerable<ITStockM.Models.ITStockManagment.Supplier> suppliersForSupplierName;
        protected bool errorVisible;

        protected override async Task OnInitializedAsync()
        {
            var request = await ITStockManagmentService.GetRequestById(Id);
            requestTitle = request?.Title ?? $"Demande #{Id}";

            suppliersForSupplierName = await ITStockManagmentService.GetSuppliers();

            offer = new Offer
            {
                RequestId = Id,
                DeliveryDate = DateTime.Today.AddDays(7),
                Price = 0,
                Selected = false
            };
        }

        protected async Task FormSubmit()
        {
            try
            {
                offer.RequestId = Id;
                var created = await ITStockManagmentService.CreateOffer(offer);
                var emailResult = await NewOfferEmailNotifier.NotifyAsync(created);
                ShowEmailFeedback(emailResult);
                DialogService.Close(created);
            }
            catch
            {
                errorVisible = true;
            }
        }

        private void ShowEmailFeedback(NewOfferEmailNotifyResult emailResult)
        {
            if (emailResult.RecipientCount == 0)
            {
                NotificationService.Notify(new NotificationMessage
                {
                    Severity = NotificationSeverity.Warning,
                    Summary = "E-mail non envoyé",
                    Detail = "Aucun destinataire : ajoutez des e-mails pour les comptes Admin / SuperAdmin ou vérifiez le demandeur.",
                    Duration = 8000
                });
                return;
            }

            if (emailResult.SuccessCount > 0 && emailResult.FailureCount == 0)
            {
                NotificationService.Notify(new NotificationMessage
                {
                    Severity = NotificationSeverity.Success,
                    Summary = "Offre enregistrée",
                    Detail = $"Notification envoyée à {emailResult.SuccessCount} adresse(s).",
                    Duration = 5000
                });
                return;
            }

            if (emailResult.SuccessCount > 0)
            {
                NotificationService.Notify(new NotificationMessage
                {
                    Severity = NotificationSeverity.Warning,
                    Summary = "Offre enregistrée — e-mail partiel",
                    Detail = $"{emailResult.SuccessCount} envoyé(s), {emailResult.FailureCount} échec(s). Dernière erreur : {emailResult.LastError}",
                    Duration = 12000
                });
                return;
            }

            NotificationService.Notify(new NotificationMessage
            {
                Severity = NotificationSeverity.Error,
                Summary = "Échec envoi e-mail",
                Detail = string.IsNullOrEmpty(emailResult.LastError)
                    ? "Vérifiez le compte SMTP (Gmail : mot de passe d’application sans espaces, 2FA activée)."
                    : emailResult.LastError,
                Duration = 15000
            });
        }

        protected void CancelButtonClick()
        {
            DialogService.Close(null);
        }

        protected async Task AddSupplier()
        {
            var options = new DialogOptions
            {
                Style = "min-width: 520px;",
                CloseDialogOnOverlayClick = true,
                Resizable = true,
                Draggable = true
            };

            await DialogService.OpenAsync<ITStockM.Components.Pages.CRUDpages.AddSupplier>(
                "Nouveau fournisseur",
                null,
                options);

            suppliersForSupplierName = await ITStockManagmentService.GetSuppliers();
            StateHasChanged();
        }
    }
}
