using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace SuperShopManagement.Helpers
{
    // Reusable exporters: give them headers and rows of text, get a file back.
    public static class ExportHelper
    {
        public const string ExcelContentType =
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        public static byte[] ToExcel(string sheetName, string[] headers, List<string?[]> rows)
        {
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add(sheetName);

            for (var c = 0; c < headers.Length; c++)
            {
                var cell = ws.Cell(1, c + 1);
                cell.Value = headers[c];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#059669");
            }

            for (var r = 0; r < rows.Count; r++)
                for (var c = 0; c < headers.Length; c++)
                    ws.Cell(r + 2, c + 1).Value = rows[r][c] ?? "";

            ws.SheetView.FreezeRows(1);
            ws.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        public static byte[] ToPdf(string title, string[] headers, List<string?[]> rows)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(25);
                    page.DefaultTextStyle(x => x.FontSize(9));

                    page.Header().Column(col =>
                    {
                        col.Item().Text(title).FontSize(16).Bold();
                        col.Item().Text($"Generated {DateTime.Now:yyyy-MM-dd HH:mm}  |  {rows.Count} rows")
                            .FontSize(8).FontColor(Colors.Grey.Darken1);
                    });

                    page.Content().PaddingVertical(10).Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            foreach (var item in headers) cols.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            foreach (var text in headers)
                                header.Cell().Background(Colors.Green.Darken2).Padding(4)
                                      .Text(text).FontColor(Colors.White).Bold();
                        });

                        foreach (var row in rows)
                            foreach (var value in row)
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                     .Padding(4).Text(value ?? "");
                    });

                    page.Footer().AlignCenter().Text(t =>
                    {
                        t.Span("Page ");
                        t.CurrentPageNumber();
                        t.Span(" of ");
                        t.TotalPages();
                    });
                });
            }).GeneratePdf();
        }
    }
}