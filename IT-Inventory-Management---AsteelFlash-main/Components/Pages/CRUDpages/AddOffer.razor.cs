using ITStockM.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Radzen;

namespace ITStockM.Components.Pages.CRUDpages
{
    public partial class AddOffer
    {
        [Inject]
        protected DialogService DialogService { get; set; }

        [Inject]
        public ITStockManagmentService ITStockManagmentService { get; set; }

        [Inject]
        public NewOfferEmailNotifier NewOfferEmailNotifier { get; set; }

        [Inject]
        public NotificationService NotificationService { get; set; }

        protected override async Task OnInitializedAsync()
        {
            offer = new Models.ITStockManagment.Offer
            {
                DeliveryDate = DateTime.Today,
                Selected = false
            };

            requestsForRequestId = await ITStockManagmentService.GetRequests();
            suppliersForSupplierName = await ITStockManagmentService.GetSuppliers();
        }

        protected bool errorVisible;
        protected Models.ITStockManagment.Offer offer;

        protected IEnumerable<Models.ITStockManagment.Request> requestsForRequestId;

        protected IEnumerable<Models.ITStockManagment.Supplier> suppliersForSupplierName;

        protected async Task FormSubmit()
        {
            try
            {
                await ITStockManagmentService.CreateOffer(offer);
                var emailResult = await NewOfferEmailNotifier.NotifyAsync(offer);
                ShowEmailFeedback(emailResult);
                DialogService.Close(offer);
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
                    Detail = "Aucun destinataire : vérifiez les e-mails Admin / SuperAdmin et le demandeur.",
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
                    ? "Vérifiez le compte SMTP (Gmail : mot de passe d’application, 2FA)."
                    : emailResult.LastError,
                Duration = 15000
            });
        }

        protected void CancelButtonClick(MouseEventArgs args)
        {
            DialogService.Close(null);
        }
    }
}
