using ITStockM.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITStockM.Controllers
{
    [ApiController]
    [Route("api/image-search")]
    public class ImageSearchController : ControllerBase
    {
        private readonly ITStockManagmentContext _context;

        public ImageSearchController(ITStockManagmentContext context)
        {
            _context = context;
        }

        public class ImageSearchRequest
        {
            public string Base64Image { get; set; } = "";
            public string MimeType { get; set; } = "";
            public string FileName { get; set; } = "";
        }

        [HttpPost]
        public async Task<IActionResult> Search([FromBody] ImageSearchRequest request)
        {
            var keywords = ExtractKeywords(request.FileName);
            if (!keywords.Any())
            {
                return Ok(new
                {
                    results = Array.Empty<object>(),
                    message = "No searchable keywords in the file name (use 3+ character words). Rename the file or use text search.",
                    azureReady = false
                });
            }

            var lowered = keywords.Select(k => k.ToLowerInvariant()).Distinct().ToList();
            var all = await _context.Materiels.AsNoTracking().ToListAsync();
            var materiels = all
                .Where(m => lowered.Any(k =>
                    (m.MaterielName != null && m.MaterielName.ToLowerInvariant().Contains(k)) ||
                    (m.Type != null && m.Type.ToLowerInvariant().Contains(k))))
                .Take(8)
                .Select(m => new
                {
                    id = m.Id,
                    title = m.MaterielName,
                    subtitle = $"Type: {m.Type} | IT: {m.QuantityITStock} | PDR: {m.QuantityPDRStock}",
                    badge = (m.QuantityITStock + m.QuantityPDRStock) <= 5 ? "low" : (string?)null,
                    url = $"/materials-view-interface?materialId={m.Id}",
                    category = "Materials"
                })
                .ToList();

            if (!materiels.Any())
            {
                return Ok(new
                {
                    results = Array.Empty<object>(),
                    message = "No materials matched the image. Try searching by name instead.",
                    azureReady = false
                });
            }

            return Ok(new { results = materiels, message = (string?)null, azureReady = false });
        }

        private static List<string> ExtractKeywords(string? fileName)
        {
            var name = Path.GetFileNameWithoutExtension(fileName ?? "");
            return name.ToLowerInvariant()
                .Split(new[] { ' ', '_', '-', '.', ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length >= 3)
                .ToList();
        }
    }
}
