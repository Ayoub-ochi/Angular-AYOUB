using System.Net;
using ITStockM.Models.ITStockManagment;
using Microsoft.Extensions.Logging;

namespace ITStockM.Services;

public sealed class NewRequestEmailNotifyResult
{
    public int RecipientCount { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public string LastError { get; set; }
}

/// <summary>
/// Envoie une notification e-mail aux Acheteurs (Purchasing) lorsqu'une demande est créée.
/// </summary>
public class NewRequestEmailNotifier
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

    private readonly ITStockManagmentService _stock;
    private readonly EmailService _email;
    private readonly ILogger<NewRequestEmailNotifier> _logger;

    public NewRequestEmailNotifier(
        ITStockManagmentService stock,
        EmailService email,
        ILogger<NewRequestEmailNotifier> logger)
    {
        _stock = stock;
        _email = email;
        _logger = logger;
    }

    public async Task<NewRequestEmailNotifyResult> NotifyAsync(Request created)
    {
        var result = new NewRequestEmailNotifyResult();
        if (created == null)
        {
            return result;
        }

        var sender = await _stock.GetEmployeeById(created.EmployeeId);
        if (sender == null || !IsProfessionalItPost(sender.Post))
        {
            return result;
        }

        var recipients = new List<string> { AyoubEmail };

        result.RecipientCount = recipients.Count;
        if (recipients.Count == 0)
        {
            _logger.LogWarning(
                "Notification nouvelle demande : destinataire introuvable (demande {RequestId}).",
                created.Id);
            return result;
        }

        var senderName = sender?.FullName;
        if (string.IsNullOrWhiteSpace(senderName))
        {
            senderName = "Professional IT";
        }

        var subject = $"[Inventaire IT] Nouvelle demande de {senderName}";
        var body =
            $@"<p>Bonjour,</p>
<p>Une nouvelle demande a été envoyée par <strong>{WebUtility.HtmlEncode(senderName)}</strong> (Professional IT).</p>
<ul>
<li><strong>ID demande :</strong> #{created.Id}</li>
<li><strong>Titre :</strong> {WebUtility.HtmlEncode(created.Title ?? string.Empty)}</li>
<li><strong>Projet :</strong> {WebUtility.HtmlEncode(created.ProjectName ?? string.Empty)}</li>
<li><strong>Type matériel :</strong> {WebUtility.HtmlEncode(created.MaterialType ?? string.Empty)}</li>
<li><strong>Priorité :</strong> {WebUtility.HtmlEncode(created.Status ?? string.Empty)}</li>
</ul>
<p>Merci de vous connecter à l'application pour traiter cette demande.</p>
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
                _logger.LogError(ex, "Echec SMTP pour la notification nouvelle demande vers {To}", to);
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
