using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ITStockM.Services.InventoryIntelligence;

public class InventoryIntelligencePdfService
{
    private static readonly Color Navy = Color.FromHex("#0d1b2a");
    private static readonly Color Red = Color.FromHex("#c1121f");
    private static readonly Color AccentLight = Color.FromHex("#e8eef5");
    private static readonly Color White = Colors.White;

    public byte[] BuildReport(InventoryIntelligenceSnapshot s)
    {
        return Document.Create(document =>
        {
            document.Page(page => ComposePage(page, s, includeOverflowSections: false));
            document.Page(page => ComposePage(page, s, includeOverflowSections: true));
        }).GeneratePdf();
    }

    private static void ComposePage(PageDescriptor page, InventoryIntelligenceSnapshot s, bool includeOverflowSections)
    {
        page.Size(PageSizes.A4);
        page.Margin(36);
        page.DefaultTextStyle(x => x.FontSize(10).FontColor(Navy));

        page.Header().Column(col =>
        {
            col.Item().Row(row =>
            {
                row.RelativeItem().Text("AsteelFlash — IT Inventory Intelligence")
                    .FontSize(16).Bold().FontColor(Navy);
                row.AutoItem().Text(s.GeneratedAt.ToString("yyyy-MM-dd HH:mm"))
                    .FontSize(9).FontColor(Red);
            });
            col.Item().PaddingTop(4).LineHorizontal(2).LineColor(Red);
        });

        page.Footer().AlignCenter().DefaultTextStyle(x => x.FontSize(8).FontColor(Navy))
            .Text(t =>
            {
                t.Span("Page ");
                t.CurrentPageNumber();
                t.Span(" / ");
                t.TotalPages();
            });

        page.Content().Column(main =>
        {
            main.Spacing(10);

            if (!includeOverflowSections)
            {
                main.Item().Element(c => SectionTitle(c, "Executive summary"));
                main.Item().Background(AccentLight).Padding(10)
                    .Text(s.ExecutiveSummaryLine).FontSize(10);

                main.Item().Element(c => SectionTitle(c, "Key performance indicators"));
                main.Item().Table(t =>
                {
                    t.ColumnsDefinition(cols =>
                    {
                        cols.RelativeColumn(2);
                        cols.RelativeColumn();
                    });
                    KpiRow(t, "Total on-hand units", s.Stock.TotalUnits.ToString());
                    KpiRow(t, "Distinct material records", s.Stock.DistinctMaterialRecords.ToString());
                    KpiRow(t, "Low-stock SKUs (threshold)", $"{s.Stock.LowStockCount} (≤{s.LowStockThreshold})");
                    KpiRow(t, "Requests (not Done)", s.Requests.PendingOrNotDone.ToString());
                    KpiRow(t, "Requests created this month", s.Requests.ThisMonth.ToString());
                    KpiRow(t, "Assignments this month", s.Assignments.ThisMonth.ToString());
                    KpiRow(t, "On-mission assignments", s.Assignments.OnMission.ToString());
                    KpiRow(t, "Net flow last 30 days (recv − assign)", s.Last30Days.NetFlow.ToString("+#;-#;0"));
                    KpiRow(t, "Suppliers / projects / offers", $"{s.SupplierCount} / {s.ProjectCount} / {s.OfferCount}");
                });

                main.Item().Element(c => SectionTitle(c, "Stock status & low-stock watch"));
                main.Item().Text(
 $"Repairing: {s.Stock.RepairingUnits} units · Irreparable: {s.Stock.IrreparableUnits} units")
                    .FontSize(9).Italic();
                main.Item().Table(t =>
                {
                    t.ColumnsDefinition(cols =>
                    {
                        cols.RelativeColumn(3);
                        cols.RelativeColumn();
                        cols.RelativeColumn();
                        cols.RelativeColumn();
                    });
                    t.Header(h =>
                    {
                        h.Cell().Element(HCell).Text("Material").FontColor(White).Bold();
                        h.Cell().Element(HCell).Text("IT").FontColor(White).Bold();
                        h.Cell().Element(HCell).Text("PDR").FontColor(White).Bold();
                        h.Cell().Element(HCell).Text("Total").FontColor(White).Bold();
                    });
                    foreach (var row in s.Stock.LowStockItems.Take(12))
                    {
                        t.Cell().BorderBottom(1).BorderColor(AccentLight).Padding(4).Text(row.Name).FontSize(9);
                        t.Cell().BorderBottom(1).BorderColor(AccentLight).Padding(4).Text(row.It.ToString());
                        t.Cell().BorderBottom(1).BorderColor(AccentLight).Padding(4).Text(row.Pdr.ToString());
                        t.Cell().BorderBottom(1).BorderColor(AccentLight).Padding(4).Text(row.Total.ToString()).FontColor(Red).Bold();
                    }
                });

                main.Item().Element(c => SectionTitle(c, "Movement chart — top assigned materials"));
                ChartColumn(main, s.TopAssignedMaterials, Navy);

                main.Item().Element(c => SectionTitle(c, "Movement chart — top received materials"));
                ChartColumn(main, s.TopDeliveredMaterials, Red);
            }
            else
            {
                main.Item().Element(c => SectionTitle(c, "Assignment & intake context"));
                main.Item().Text(
                        $"Previous calendar month: {s.PreviousCalendarMonth.UnitsReceived} units received vs " +
                        $"{s.PreviousCalendarMonth.UnitsAssigned} assigned (net {s.PreviousCalendarMonth.NetFlow:+0;-#;0}).")
                    .FontSize(10);
                main.Item().Text(
                        "Low-stock prediction (heuristic): SKUs already at or below threshold with high historical assignment totals " +
                        "are most likely to stock out next if intake does not keep pace.")
                    .FontSize(9).Italic();

                main.Item().Element(c => SectionTitle(c, "Request mix (status)"));
                main.Item().Column(col =>
                {
                    foreach (var kv in s.Requests.ByStatus.OrderByDescending(k => k.Value).Take(10))
                    {
                        col.Item().Row(r =>
                        {
                            r.RelativeItem(2).Text(kv.Key).FontSize(9);
                            r.RelativeItem().Text(kv.Value.ToString()).FontColor(Red).Bold();
                        });
                    }
                });

                main.Item().Element(c => SectionTitle(c, "AI-style analysis (rules-based)"));
                main.Item().Background(AccentLight).Padding(10).Text(s.AiAnalysisParagraph).FontSize(10);

                main.Item().Element(c => SectionTitle(c, "Recommendations"));
                main.Item().Column(col =>
                {
                    foreach (var line in s.Recommendations)
                    {
                        col.Item().Row(r =>
                        {
                            r.ConstantItem(14).Text("•").FontColor(Red).Bold();
                            r.RelativeItem().Text(line).FontSize(10);
                        });
                    }
                });
            }
        });
    }

    private static void SectionTitle(IContainer container, string title)
    {
        container.Background(Navy).Padding(8).Text(title).FontColor(White).Bold().FontSize(11);
    }

    private static IContainer HCell(IContainer c) => c.Background(Navy).Padding(4);

    private static void KpiRow(TableDescriptor t, string label, string value)
    {
        t.Cell().BorderBottom(1).BorderColor(AccentLight).Padding(5).Text(label);
        t.Cell().BorderBottom(1).BorderColor(AccentLight).Padding(5).AlignRight().Text(value).FontColor(Red).Bold();
    }

    private static void ChartColumn(ColumnDescriptor column, List<NamedQuantityRow> rows, Color barColor)
    {
        if (rows.Count == 0)
        {
            column.Item().Text("No data.").Italic();
            return;
        }

        var max = rows.Max(r => r.Quantity);
        if (max <= 0) max = 1;

        foreach (var row in rows)
        {
            column.Item().Column(block =>
            {
                block.Item().Row(r =>
                {
                    r.RelativeItem(2).Text(Truncate(row.Name, 36)).FontSize(9);
                    r.RelativeItem().AlignRight().Text(row.Quantity.ToString()).FontColor(Red).Bold();
                });
                block.Item().PaddingTop(2).Height(12).Row(r =>
                {
                    var ratio = (float)row.Quantity / max;
                    r.RelativeItem(ratio).Height(10).Background(barColor);
                    r.RelativeItem(1 - ratio).Height(10).Background(AccentLight);
                });
            });
        }
    }

    private static string Truncate(string s, int max)
    {
        if (string.IsNullOrEmpty(s) || s.Length <= max) return s;
        return s[..(max - 1)] + "…";
    }
}
