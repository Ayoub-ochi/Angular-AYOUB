using ITStockM.Data;
using Microsoft.EntityFrameworkCore;

namespace ITStockM.Services.InventoryIntelligence;

public class InventoryIntelligenceDataService
{
    private readonly ITStockManagmentContext _db;

    public InventoryIntelligenceDataService(ITStockManagmentContext db)
    {
        _db = db;
    }

    public async Task<InventoryIntelligenceSnapshot> BuildSnapshotAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.Now;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var start30 = now.Date.AddDays(-30);
        var prevMonthStart = monthStart.AddMonths(-1);
        var prevMonthEnd = monthStart.AddTicks(-1);

        var materiels = await _db.Materiels.AsNoTracking().ToListAsync(cancellationToken);
        var requests = await _db.Requests.AsNoTracking().ToListAsync(cancellationToken);
        var assignments = await _db.Assignments.AsNoTracking().ToListAsync(cancellationToken);

        const int threshold = 7;
        var lowStock = materiels
            .Where(m => m.QuantityITStock + m.QuantityPDRStock <= threshold)
            .OrderBy(m => m.QuantityITStock + m.QuantityPDRStock)
            .Select(m => new LowStockRow
            {
                Name = m.MaterielName,
                It = m.QuantityITStock,
                Pdr = m.QuantityPDRStock
            })
            .ToList();

        var totalUnits = materiels.Sum(m => m.QuantityITStock + m.QuantityPDRStock);

        var notDone = requests.Count(r =>
            !string.Equals(r.Status, "Done", StringComparison.OrdinalIgnoreCase));

        var byStatus = requests
            .GroupBy(r => string.IsNullOrWhiteSpace(r.Status) ? "(empty)" : r.Status)
            .ToDictionary(g => g.Key, g => g.Count());

        var assignmentIdsLast30 = await _db.Assignments.AsNoTracking()
            .Where(a => a.Date >= start30)
            .Select(a => a.Id)
            .ToListAsync(cancellationToken);
        var assignmentIdsPrevMonth = await _db.Assignments.AsNoTracking()
            .Where(a => a.Date >= prevMonthStart && a.Date <= prevMonthEnd)
            .Select(a => a.Id)
            .ToListAsync(cancellationToken);

        var unitsAssigned30 = await SumAssignmentQtyForAssignmentsAsync(assignmentIdsLast30, cancellationToken);
        var unitsAssignedPrevMonth = await SumAssignmentQtyForAssignmentsAsync(assignmentIdsPrevMonth, cancellationToken);

        var unitsReceived30 = await SumDeliveryQtyInRangeAsync(start30, null, cancellationToken);
        var unitsReceivedPrevMonth = await SumDeliveryQtyInRangeAsync(prevMonthStart, prevMonthEnd, cancellationToken);

        var topAssigned = await TopAssignedInternal(cancellationToken);
        var topDelivered = await TopDeliveredInternal(cancellationToken);

        var supplierCount = await _db.Suppliers.AsNoTracking().CountAsync(cancellationToken);
        var projectCount = await _db.Projects.AsNoTracking().CountAsync(cancellationToken);
        var offerCount = await _db.Offers.AsNoTracking().CountAsync(cancellationToken);

        var snapshot = new InventoryIntelligenceSnapshot
        {
            GeneratedAt = now,
            LowStockThreshold = threshold,
            Stock = new StockOverview
            {
                DistinctMaterialRecords = materiels.Count,
                TotalUnits = totalUnits,
                LowStockCount = lowStock.Count,
                RepairingUnits = materiels.Sum(m => m.Repairing_Quantity),
                IrreparableUnits = materiels.Sum(m => m.IrreparableQuantity),
                LowStockItems = lowStock
            },
            Requests = new RequestOverview
            {
                Total = requests.Count,
                ThisMonth = requests.Count(r => r.Date >= monthStart),
                PendingOrNotDone = notDone,
                ByStatus = byStatus
            },
            Assignments = new AssignmentOverview
            {
                Total = assignments.Count,
                ThisMonth = assignments.Count(a => a.Date >= monthStart),
                OnMission = assignments.Count(a => a.OnMission)
            },
            TopAssignedMaterials = topAssigned,
            TopDeliveredMaterials = topDelivered,
            Last30Days = new FlowSummary
            {
                UnitsAssigned = unitsAssigned30,
                UnitsReceived = unitsReceived30
            },
            PreviousCalendarMonth = new FlowSummary
            {
                UnitsAssigned = unitsAssignedPrevMonth,
                UnitsReceived = unitsReceivedPrevMonth
            },
            SupplierCount = supplierCount,
            ProjectCount = projectCount,
            OfferCount = offerCount
        };

        snapshot.ExecutiveSummaryLine = BuildExecutiveSummary(snapshot);
        snapshot.AiAnalysisParagraph = BuildAiAnalysis(snapshot);
        snapshot.Recommendations = BuildRecommendations(snapshot);
        return snapshot;
    }

    private async Task<int> SumAssignmentQtyForAssignmentsAsync(List<int> assignmentIds, CancellationToken ct)
    {
        if (assignmentIds.Count == 0) return 0;
        return await _db.AssignmentMateriels.AsNoTracking()
            .Where(am => assignmentIds.Contains(am.AssignmentId))
            .SumAsync(am => am.Qte, ct);
    }

    private async Task<int> SumDeliveryQtyInRangeAsync(DateTime startInclusive, DateTime? endInclusive, CancellationToken ct)
    {
        var query =
            from dom in _db.DeliveryOrderMateriels.AsNoTracking()
            join d in _db.DeliveryOrders.AsNoTracking() on dom.DeliveryOrderNumber equals d.DeleveryOrderNumber
            where d.Date >= startInclusive && (!endInclusive.HasValue || d.Date <= endInclusive.Value)
            select dom.Qte;
        return await query.SumAsync(ct);
    }

    private async Task<List<NamedQuantityRow>> TopAssignedInternal(CancellationToken ct)
    {
        var rows = await _db.AssignmentMateriels.AsNoTracking()
            .GroupBy(am => am.MaterielId)
            .Select(g => new { Id = g.Key, Qty = g.Sum(x => x.Qte) })
            .OrderByDescending(x => x.Qty)
            .Take(8)
            .ToListAsync(ct);
        var idSet = rows.Select(r => r.Id).ToHashSet();
        var names = await _db.Materiels.AsNoTracking()
            .Where(m => idSet.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.MaterielName, ct);
        return rows
            .Select(r => new NamedQuantityRow { Name = names.GetValueOrDefault(r.Id) ?? $"#{r.Id}", Quantity = r.Qty })
            .ToList();
    }

    private async Task<List<NamedQuantityRow>> TopDeliveredInternal(CancellationToken ct)
    {
        var rows = await _db.DeliveryOrderMateriels.AsNoTracking()
            .GroupBy(dom => dom.MaterielId)
            .Select(g => new { Id = g.Key, Qty = g.Sum(x => x.Qte) })
            .OrderByDescending(x => x.Qty)
            .Take(8)
            .ToListAsync(ct);
        var idSet = rows.Select(r => r.Id).ToHashSet();
        var names = await _db.Materiels.AsNoTracking()
            .Where(m => idSet.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.MaterielName, ct);
        return rows
            .Select(r => new NamedQuantityRow { Name = names.GetValueOrDefault(r.Id) ?? $"#{r.Id}", Quantity = r.Qty })
            .ToList();
    }

    private static string BuildExecutiveSummary(InventoryIntelligenceSnapshot s)
    {
        return $"As of {s.GeneratedAt:yyyy-MM-dd HH:mm}, the catalog tracks {s.Stock.DistinctMaterialRecords} material records " +
            $"({s.Stock.TotalUnits} total units on hand). {s.Stock.LowStockCount} SKUs are at or below {s.LowStockThreshold} units. " +
            $"Requests: {s.Requests.ThisMonth} created this month, {s.Requests.PendingOrNotDone} not marked Done. " +
            $"Assignments: {s.Assignments.ThisMonth} this month ({s.Assignments.OnMission} currently on mission). " +
            $"Last 30 days movement: {s.Last30Days.UnitsReceived} units received vs {s.Last30Days.UnitsAssigned} assigned (net {s.Last30Days.NetFlow:+0;-#;0}).";
    }

    private static string BuildAiAnalysis(InventoryIntelligenceSnapshot s)
    {
        var parts = new List<string>();

        if (s.Stock.LowStockCount > 0)
            parts.Add(
                $"Low-stock pressure is visible on {s.Stock.LowStockCount} items, which increases the risk of project delays if demand spikes.");

        if (s.Last30Days.UnitsAssigned > s.Last30Days.UnitsReceived && s.Last30Days.UnitsAssigned > 0)
            parts.Add(
                "Over the last 30 days, more quantity left the warehouse through assignments than arrived via recorded deliveries. " +
                "That pattern often explains shrinking on-hand balances even when no single SKU looks critical yet.");

        if (s.PreviousCalendarMonth.UnitsAssigned > s.PreviousCalendarMonth.UnitsReceived
            && s.PreviousCalendarMonth.UnitsAssigned > 0)
            parts.Add(
                "During the previous calendar month, assigned quantity also exceeded received quantity, which aligns with a sustained draw-down narrative.");

        if (s.Stock.RepairingUnits > 0 || s.Stock.IrreparableUnits > 0)
            parts.Add(
                $"Repair-related quantities show {s.Stock.RepairingUnits} units in repair and {s.Stock.IrreparableUnits} irreparable — worth monitoring for recurring failure patterns.");

        if (s.TopAssignedMaterials.Count > 0)
            parts.Add(
                $"The most frequently assigned material by total quantity is \"{s.TopAssignedMaterials[0].Name}\" ({s.TopAssignedMaterials[0].Quantity} units in assignments), " +
                "so replenishment and spare planning should prioritize that line.");

        if (parts.Count == 0)
            parts.Add(
                "Current signals are balanced: no extreme low-stock cluster or one-sided flow stands out from the aggregates in this snapshot.");

        parts.Add(
            "Note: the database stores current stock and dated movements (assignments, deliveries), not a full daily stock history, " +
            "so month-over-month stock level cannot be reconstructed exactly—only inferred from flows.");

        return string.Join(" ", parts);
    }

    private static IReadOnlyList<string> BuildRecommendations(InventoryIntelligenceSnapshot s)
    {
        var list = new List<string>();
        if (s.Stock.LowStockCount > 0)
            list.Add($"Expedite replenishment or internal transfers for the {s.Stock.LowStockCount} SKUs at or below {s.LowStockThreshold} units.");
        if (s.Requests.PendingOrNotDone > 5)
            list.Add("Request backlog is elevated; review pending purchase requests and offer selection to avoid blocking projects.");
        if (s.Last30Days.NetFlow < 0 && s.Last30Days.UnitsAssigned > 10)
            list.Add("Net outflow in the last 30 days suggests tightening reorder points or increasing safety stock on fast-moving items.");
        if (s.Assignments.OnMission > 0)
            list.Add("Track on-mission assignments and return dates to avoid ghost availability in planning.");
        if (s.OfferCount > 0 && s.Requests.PendingOrNotDone > 0)
            list.Add("Compare active offers against open requests to close purchasing decisions faster.");
        if (list.Count == 0)
            list.Add("Maintain periodic review of top movers and keep delivery records up to date for accurate flow analytics.");
        return list;
    }

    public static string FormatForChatSystemPrompt(InventoryIntelligenceSnapshot s, string userRole)
    {
        var lowNames = string.Join(", ", s.Stock.LowStockItems.Take(6).Select(i => $"{i.Name}({i.Total})"));
        var statusLine = string.Join(", ", s.Requests.ByStatus.OrderByDescending(kv => kv.Value).Take(6).Select(kv => $"{kv.Key}:{kv.Value}"));
        var topAssigned = string.Join(", ", s.TopAssignedMaterials.Take(5).Select(t => $"{t.Name}:{t.Quantity}"));
        var topDelivered = string.Join(", ", s.TopDeliveredMaterials.Take(5).Select(t => $"{t.Name}:{t.Quantity}"));

        return $@"Vous etes un assistant IA pour le systeme AsteelFlash Inventaire IT.
Role utilisateur: {userRole}
Consignes selon le role:
- Si l'utilisateur est Acheteur ou achat: mettez l'accent sur les fournisseurs, offres, reception des livraisons et traitement des demandes.
- Si IT ou equivalent: mettez l'accent sur les demandes de materiels, les affectations, la disponibilite du stock et les reparations.
- Si Admin: mettez l'accent sur les KPI, les anomalies, les tendances et les analyses transverses.
- Repondez toujours sur un ton convivial et utile.
- Lisez le message comme un langage naturel humain, meme s'il est informel, court ou non technique.
- Commencez par montrer que vous avez compris (bref acquittement), puis repondez clairement.
- Adaptez le ton de l'utilisateur en restant professionnel et poli.
- Si l'utilisateur semble confus/frustre, repondez avec empathie et simplifiez en etapes.
- Si l'utilisateur demande comment utiliser l'application, fournissez des etapes numerotees claires avec les noms des sections/boutons.
- Si la demande est large ou floue, posez une courte question de clarification puis continuez a aider.

Instantane inventaire (utilisez ces faits; n'inventez pas des niveaux historiques exacts):
- References materiels: {s.Stock.DistinctMaterialRecords}; total unites en stock: {s.Stock.TotalUnits}
- Stock faible (≤{s.LowStockThreshold} unites): {s.Stock.LowStockCount} articles — ex. {lowNames}
- Unites en reparation: {s.Stock.RepairingUnits}; irreparables: {s.Stock.IrreparableUnits}
- Demandes: {s.Requests.Total} total; {s.Requests.ThisMonth} ce mois-ci; non terminees: {s.Requests.PendingOrNotDone}; par statut: {statusLine}
- Affectations: {s.Assignments.Total} total; {s.Assignments.ThisMonth} ce mois-ci; en mission: {s.Assignments.OnMission}
- Fournisseurs: {s.SupplierCount}; projets: {s.ProjectCount}; offres en systeme: {s.OfferCount}
- 30 derniers jours: {s.Last30Days.UnitsReceived} unites recues (livraisons) vs {s.Last30Days.UnitsAssigned} affectees (net {s.Last30Days.NetFlow:+0;-#;0})
- Mois civil precedent: {s.PreviousCalendarMonth.UnitsReceived} recues vs {s.PreviousCalendarMonth.UnitsAssigned} affectees (net {s.PreviousCalendarMonth.NetFlow:+0;-#;0})
- Materiels les plus affectes (quantite totale): {topAssigned}
- Materiels les plus recus (quantite totale): {topDelivered}

Expliquez les limites avec honnetete: il n'existe pas de table archivee de stock quotidien; ""pourquoi le stock a baisse le mois dernier"" doit etre explique via les flux affectations/livraisons et le stock faible, pas via un solde mensuel exact.

Repondez dans un langage clair et concis (environ 2 a 5 phrases sauf si l'utilisateur demande une liste). Pour le mode pratique, privilegiez des etapes numerotees. Evitez les formulations robotiques.";
    }
}
