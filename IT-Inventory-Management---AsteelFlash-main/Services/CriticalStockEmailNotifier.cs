using System.Net;
using System.Collections.Concurrent;
using ITStockM.Data;
using ITStockM.Models.ITStockManagment;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ITStockM.Services;

/// <summary>
/// Envoie un e-mail à Professional IT (Hassen Mechergui) quand un stock devient critique.
/// </summary>
public class CriticalStockEmailNotifier
{
    private static readonly ConcurrentDictionary<string, DateTime> LastSummarySentUtcByRecipient = new();

    private readonly ITStockManagmentContext _context;
    private readonly EmailService _email;
    private readonly ILogger<CriticalStockEmailNotifier> _logger;

    public CriticalStockEmailNotifier(
        ITStockManagmentContext context,
        EmailService email,
        ILogger<CriticalStockEmailNotifier> logger)
    {
        _context = context;
        _email = email;
        _logger = logger;
    }

    public async Task NotifyIfCriticalTransitionAsync(Materiel beforeUpdate, Materiel afterUpdate)
    {
        if (beforeUpdate == null || afterUpdate == null)
        {
            return;
        }

        var oldTotal = beforeUpdate.QuantityITStock + beforeUpdate.QuantityPDRStock;
        var newTotal = afterUpdate.QuantityITStock + afterUpdate.QuantityPDRStock;

        // Critical threshold used in dashboard bars.
        if (!(oldTotal > 2 && newTotal <= 2))
        {
            return;
        }

        var recipient = await _context.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.FullName != null && e.FullName.Trim().Equals("Hassen Mechergui", StringComparison.OrdinalIgnoreCase));

        if (recipient == null || string.IsNullOrWhiteSpace(recipient.Email))
        {
            _logger.LogWarning("Aucun e-mail trouvé pour Hassen Mechergui (alerte stock critique matériel #{MaterielId}).", afterUpdate.Id);
            return;
        }

        var subject = $"[Inventaire IT] Alerte stock critique - {afterUpdate.MaterielName}";
        var body =
            $@"<p>Bonjour {WebUtility.HtmlEncode(recipient.FullName)},</p>
<p>Le stock du matériel suivant est passé en niveau <strong>critique</strong>.</p>
<ul>
<li><strong>Matériel :</strong> {WebUtility.HtmlEncode(afterUpdate.MaterielName ?? string.Empty)}</li>
<li><strong>Type :</strong> {WebUtility.HtmlEncode(afterUpdate.Type ?? string.Empty)}</li>
<li><strong>Stock IT :</strong> {afterUpdate.QuantityITStock}</li>
<li><strong>Stock PDR :</strong> {afterUpdate.QuantityPDRStock}</li>
<li><strong>Total restant :</strong> {newTotal}</li>
</ul>
<p>Merci de vous connecter à l'application pour prendre les actions nécessaires.</p>
<p style=""color:#666;font-size:12px;"">Message automatique - ne pas répondre directement à cet e-mail.</p>";

        try
        {
            await Task.Run(() => _email.SendEmail(recipient.Email.Trim(), subject, body)).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Echec SMTP pour l'alerte stock critique vers {To}", recipient.Email);
        }
    }

    public async Task NotifyCurrentCriticalStockForLoggedUserAsync(string recipientEmail, string recipientName)
    {
        if (string.IsNullOrWhiteSpace(recipientEmail))
        {
            return;
        }

        var nowUtc = DateTime.UtcNow;
        var throttleKey = recipientEmail.Trim().ToLowerInvariant();
        if (LastSummarySentUtcByRecipient.TryGetValue(throttleKey, out var lastSentUtc)
            && (nowUtc - lastSentUtc) < TimeSpan.FromHours(6))
        {
            return;
        }

        var criticalGroups = await _context.Materiels
            .AsNoTracking()
            .GroupBy(m => new { m.MaterielName, m.Type })
            .Select(g => new
            {
                Name = g.Key.MaterielName,
                Type = g.Key.Type,
                It = g.Sum(x => x.QuantityITStock),
                Pdr = g.Sum(x => x.QuantityPDRStock)
            })
            .ToListAsync();

        var critical = criticalGroups
            .Where(x => (x.It + x.Pdr) <= 2)
            .OrderBy(x => x.Name)
            .ToList();

        if (critical.Count == 0)
        {
            return;
        }

        var safeRecipientName = string.IsNullOrWhiteSpace(recipientName) ? "Professional IT" : recipientName.Trim();
        var rows = string.Join("", critical.Select(c =>
            $@"<tr>
<td>{WebUtility.HtmlEncode(c.Name ?? string.Empty)}</td>
<td>{WebUtility.HtmlEncode(c.Type ?? string.Empty)}</td>
<td>{c.It}</td>
<td>{c.Pdr}</td>
<td><strong>{c.It + c.Pdr}</strong></td>
</tr>"));

        var subject = $"[Inventaire IT] {critical.Count} matériel(s) en stock critique";
        var body =
            $@"<p>Bonjour {WebUtility.HtmlEncode(safeRecipientName)},</p>
<p>Des matériels sont actuellement en niveau <strong>critique</strong> dans le stock.</p>
<table border=""1"" cellpadding=""6"" cellspacing=""0"" style=""border-collapse:collapse;"">
<thead>
<tr>
<th>Matériel</th>
<th>Type</th>
<th>Stock IT</th>
<th>Stock PDR</th>
<th>Total</th>
</tr>
</thead>
<tbody>
{rows}
</tbody>
</table>
<p>Merci de vous connecter à l'application pour planifier le réapprovisionnement.</p>
<p style=""color:#666;font-size:12px;"">Message automatique - ne pas répondre directement à cet e-mail.</p>";

        try
        {
            await Task.Run(() => _email.SendEmail(recipientEmail.Trim(), subject, body)).ConfigureAwait(false);
            LastSummarySentUtcByRecipient[throttleKey] = nowUtc;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Echec SMTP pour le résumé des stocks critiques vers {To}", recipientEmail);
        }
    }
}
