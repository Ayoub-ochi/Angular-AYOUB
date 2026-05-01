namespace ITStockM.Services.InventoryIntelligence;

public sealed class InventoryIntelligenceSnapshot
{
    public DateTime GeneratedAt { get; init; }
    public int LowStockThreshold { get; init; } = 7;

    public StockOverview Stock { get; init; } = new();
    public RequestOverview Requests { get; init; } = new();
    public AssignmentOverview Assignments { get; init; } = new();
    public List<NamedQuantityRow> TopAssignedMaterials { get; init; } = new();
    public List<NamedQuantityRow> TopDeliveredMaterials { get; init; } = new();
    public FlowSummary Last30Days { get; init; } = new();
    public FlowSummary PreviousCalendarMonth { get; init; } = new();
    public int SupplierCount { get; init; }
    public int ProjectCount { get; init; }
    public int OfferCount { get; init; }

    public string ExecutiveSummaryLine { get; set; } = "";
    public string AiAnalysisParagraph { get; set; } = "";
    public IReadOnlyList<string> Recommendations { get; set; } = Array.Empty<string>();
}

public sealed class StockOverview
{
    public int DistinctMaterialRecords { get; set; }
    public int TotalUnits { get; set; }
    public int LowStockCount { get; set; }
    public int RepairingUnits { get; set; }
    public int IrreparableUnits { get; set; }
    public List<LowStockRow> LowStockItems { get; set; } = new();
}

public sealed class LowStockRow
{
    public string Name { get; set; } = "";
    public int It { get; set; }
    public int Pdr { get; set; }
    public int Total => It + Pdr;
}

public sealed class RequestOverview
{
    public int Total { get; set; }
    public int ThisMonth { get; set; }
    public int PendingOrNotDone { get; set; }
    public Dictionary<string, int> ByStatus { get; set; } = new();
}

public sealed class AssignmentOverview
{
    public int Total { get; set; }
    public int ThisMonth { get; set; }
    public int OnMission { get; set; }
}

public sealed class NamedQuantityRow
{
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
}

public sealed class FlowSummary
{
    public int UnitsAssigned { get; set; }
    public int UnitsReceived { get; set; }
    public int NetFlow => UnitsReceived - UnitsAssigned;
}
