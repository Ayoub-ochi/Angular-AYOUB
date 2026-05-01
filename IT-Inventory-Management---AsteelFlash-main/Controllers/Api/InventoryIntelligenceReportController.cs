using ITStockM.Services.InventoryIntelligence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITStockM.Controllers;

/// <summary>
/// PDF report is <see cref="AllowAnonymous"/> because app auth is Blazor/local-storage based (no cookie principal on API).
/// The chatbot is only shown to signed-in users in the UI; tighten this if you add server-side cookie sign-in.
/// </summary>
[ApiController]
[Route("api/inventory-intelligence")]
public class InventoryIntelligenceReportController : ControllerBase
{
    private readonly InventoryIntelligenceDataService _data;
    private readonly InventoryIntelligencePdfService _pdf;

    public InventoryIntelligenceReportController(
        InventoryIntelligenceDataService data,
        InventoryIntelligencePdfService pdf)
    {
        _data = data;
        _pdf = pdf;
    }

    /// <summary>Full intelligence PDF: stock, KPIs, movement charts, analysis, recommendations (navy/red theme).</summary>
    [HttpGet("report")]
    [AllowAnonymous]
    public async Task<IActionResult> GetReport(CancellationToken cancellationToken)
    {
        var snapshot = await _data.BuildSnapshotAsync(cancellationToken);
        var bytes = _pdf.BuildReport(snapshot);
        var fileName = $"inventory-intelligence-{snapshot.GeneratedAt:yyyyMMdd-HHmm}.pdf";
        return File(bytes, "application/pdf", fileName);
    }
}
