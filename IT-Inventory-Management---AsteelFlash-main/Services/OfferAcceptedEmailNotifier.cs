using System.Net;
using ITStockM.Models.ITStockManagment;
using Microsoft.Extensions.Logging;

namespace ITStockM.Services;

public sealed class OfferAcceptedEmailNotifyResult
{
    public int RecipientCount { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public string LastError { get; set; }
}

/// <summary>
/// Notifie l'acheteur Ayoub quand un Professional IT accepte une offre.
/// </summary>
public class OfferAcceptedEmailNotifier
{
    private const string AyoubEmail = "ayoubgg0909@gmail.com";

    private static readonly string[] ProfessionalItAliases =
    {
        "Professional IT",
        "Professionnel IT",
        "IT Professional",
        "Expert IT",
        "Consultant IT"
    };

    private readonly EmailService _email;
    private readonly ILogger<OfferAcceptedEmailNotifier> _logger;

    public OfferAcceptedEmailNotifier(EmailService email, ILogger<OfferAcceptedEmailNotifier> logger)
    {
        _email = email;
        _logger = logger;
    }

    public async Task<OfferAcceptedEmailNotifyResult> NotifyAsync(Offer offer, Employee approver)
    {
        var result = new OfferAcceptedEmailNotifyResult();
        if (offer == null || approver == null)
        {
            return result;
        }

        if (!IsProfessionalItPost(approver.Post))
        {
            return result;
        }

        var recipients = new[] { AyoubEmail };
        result.RecipientCount = recipients.Length;

        var approverName = string.IsNullOrWhiteSpace(approver.FullName) ? "Professional IT" : approver.FullName;
        var requestTitle = offer.Request?.Title ?? $"Demande #{offer.RequestId}";
        var supplier = offer.Supplier?.SupplierName ?? offer.SupplierName ?? "N/A";

        var subject = $"[Inventaire IT] Offre acceptee - {requestTitle}";
        var body =
            $@"<p>Bonjour Ayoub,</p>
<p>L'offre ci-dessous a ete acceptee par <strong>{WebUtility.HtmlEncode(approverName)}</strong> (Professional IT).</p>
<ul>
<li><strong>Offre ID :</strong> #{offer.Id}</li>
<li><strong>Demande :</strong> {WebUtility.HtmlEncode(requestTitle)}</li>
<li><strong>Fournisseur :</strong> {WebUtility.HtmlEncode(supplier)}</li>
<li><strong>Prix :</strong> {offer.Price:N2}</li>
<li><strong>Date livraison :</strong> {offer.DeliveryDate:dd/MM/yyyy}</li>
<li><strong>Date validation :</strong> {DateTime.Now:dd/MM/yyyy HH:mm}</li>
</ul>
<p>Connectez-vous a l'application Inventaire IT pour la suite du traitement.</p>
<p style=""color:#666;font-size:12px;"">Message automatique - ne pas repondre directement a cet e-mail.</p>";

        foreach (var to in recipients)
        {
            try
            {
                await Task.Run(() => _email.SendEmail(to, subject, body)).ConfigureAwait(false);
                result.SuccessCount++;
            }
            catch (Exception ex)
            {
                result.FailureCount++;
                result.LastError = ex.Message;
                _logger.LogError(ex, "Echec SMTP pour la notification d'offre acceptee vers {To}", to);
            }
        }

        return result;
    }

    private static bool IsProfessionalItPost(string post)
    {
        if (string.IsNullOrWhiteSpace(post))
        {
            return false;
        }

        var trimmed = post.Trim();
        return ProfessionalItAliases.Any(a => string.Equals(a, trimmed, StringComparison.OrdinalIgnoreCase));
    }
}
