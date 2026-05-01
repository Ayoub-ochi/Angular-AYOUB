using System.Net;
using ITStockM;
using ITStockM.Models.ITStockManagment;
using Microsoft.Extensions.Logging;

namespace ITStockM.Services;

public sealed class NewOfferEmailNotifyResult
{
    public int RecipientCount { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public string LastError { get; set; }
}

/// <summary>
/// Envoie un e-mail aux Admin / SuperAdmin et au demandeur (Employee.Email) lorsqu'une offre est créée.
/// </summary>
public class NewOfferEmailNotifier
{
    private readonly ITStockManagmentService _stock;
    private readonly EmailService _email;
    private readonly EmployeeRoleResolver _roleResolver;
    private readonly ILogger<NewOfferEmailNotifier> _logger;

    public NewOfferEmailNotifier(
        ITStockManagmentService stock,
        EmailService email,
        EmployeeRoleResolver roleResolver,
        ILogger<NewOfferEmailNotifier> logger)
    {
        _stock = stock;
        _email = email;
        _roleResolver = roleResolver;
        _logger = logger;
    }

    public async Task<NewOfferEmailNotifyResult> NotifyAsync(Offer created)
    {
        var result = new NewOfferEmailNotifyResult();
        if (created == null)
        {
            return result;
        }

        Request request = null;
        try
        {
            request = await _stock.GetRequestById(created.RequestId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Impossible de charger la demande {RequestId} pour la notification d'offre.", created.RequestId);
        }

        var employees = (await _stock.GetEmployees()).ToList();
        var recipients = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var e in employees)
        {
            if (string.IsNullOrWhiteSpace(e.Email))
            {
                continue;
            }

            if (_roleResolver.IsAdminOrSuperAdminPost(e.Post))
            {
                recipients.Add(e.Email.Trim());
            }
        }

        if (request?.Employee != null && !string.IsNullOrWhiteSpace(request.Employee.Email))
        {
            recipients.Add(request.Employee.Email.Trim());
        }

        result.RecipientCount = recipients.Count;
        if (recipients.Count == 0)
        {
            _logger.LogWarning(
                "Notification offre : aucun destinataire (offre {OfferId}, demande {RequestId}). Vérifiez Post=Admin/SuperAdmin et e-mails employés.",
                created.Id,
                created.RequestId);
            return result;
        }

        var title = request?.Title ?? $"Demande #{created.RequestId}";
        var subject = $"[Inventaire IT] Nouvelle offre — {title}";
        var body =
            $@"<p>Bonjour,</p>
<p>Une nouvelle offre a été enregistrée pour la demande <strong>{WebUtility.HtmlEncode(title)}</strong>.</p>
<ul>
<li><strong>Fournisseur :</strong> {WebUtility.HtmlEncode(created.SupplierName ?? "")}</li>
<li><strong>Date de livraison prévue :</strong> {created.DeliveryDate:dd/MM/yyyy}</li>
<li><strong>Prix :</strong> {created.Price:N2}</li>
</ul>
<p>Connectez-vous à l’application Inventaire IT pour la suite du traitement.</p>
<p style=""color:#666;font-size:12px;"">Message automatique — ne pas répondre directement à cet e-mail.</p>";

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
                _logger.LogError(ex, "Échec SMTP pour la notification nouvelle offre vers {To}", to);
            }
        }

        return result;
    }
}
