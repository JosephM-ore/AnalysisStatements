using System.Globalization;
using FamilyRollup.Web.Interfaces;
using FamilyRollup.Web.Models.Relationship;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace FamilyRollup.Web.Services;

public sealed class RelationshipStatementPdfService : IRelationshipStatementPdfService
{
    private const double PageWidth = 612;
    private const double PageHeight = 792;
    private const double Margin = 36;
    private const double ContentWidth = PageWidth - (Margin * 2);
    private const double LogoLeftShift = 18;
    private const double LogoYOffset = 7;
    private const double LogoWidth = 180;
    private const double LogoHeight = 53.5;
    private const double HeaderBlockHeight = 66;
    private const string FamilyLevelCreditNote =
        "Family-level earned credits and fees may not reflect actual activity due to forfeited excess credits at the account level and per-account billing without full rollup aggregation.";

    private static readonly XColor Blue = XColor.FromArgb(0x0B, 0x4E, 0xA2);
    private static readonly XColor Black = XColors.Black;
    private static readonly XColor White = XColors.White;

    private readonly IWebHostEnvironment _environment;

    static RelationshipStatementPdfService()
    {
        if (GlobalFontSettings.FontResolver is null)
        {
            GlobalFontSettings.FontResolver = new DejaVuFontResolver();
        }
    }

    public RelationshipStatementPdfService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public byte[] Build(AnalysisResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var statement = result.RelationshipStatement;
        var balances = statement.BalanceRequirements;
        var history = statement.AccountHistoryTotals;
        var earnings = statement.NetEarnings;

        using var document = new PdfDocument();
        document.Info.Title = "Family Relationship Roll Up";

        DrawPageOne(document, statement, balances, earnings);
        DrawPageTwo(document, statement, balances, history, earnings);

        using var output = new MemoryStream();
        document.Save(output, closeStream: false);
        return output.ToArray();
    }

    private void DrawPageOne(
        PdfDocument document,
        RelationshipStatement statement,
        BalanceRequirements balances,
        NetEarnings earnings)
    {
        var page = AddLetterPage(document);
        using var graphics = XGraphics.FromPdfPage(page);

        var y = DrawPageHeader(graphics, "Page 1 of 2");
        var businessName = string.IsNullOrWhiteSpace(statement.BusinessName)
            ? "Business Name"
            : statement.BusinessName.Trim();
        var contactName = string.IsNullOrWhiteSpace(statement.ContactName)
            ? "N/A"
            : statement.ContactName.Trim();
        var contactPhone = string.IsNullOrWhiteSpace(statement.ContactPhone)
            ? "N/A"
            : statement.ContactPhone.Trim();

        var leftMetaLines = new List<(string Text, double Size)>
        {
            (businessName, 8.0)
        };
        leftMetaLines.AddRange(
            statement.BusinessAddressLines
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Take(4)
                .Select(line => (line.Trim(), 7.5)));

        for (var index = 0; index < leftMetaLines.Count; index++)
        {
            DrawFittedText(
                graphics,
                leftMetaLines[index].Text,
                Margin,
                Margin + ContentWidth - 190,
                y - 2 - (index * 12),
                TextAlignment.Left,
                bold: false,
                fontSize: leftMetaLines[index].Size,
                minFontSize: 5.5,
                padding: 0);
        }

        if (!string.IsNullOrWhiteSpace(statement.PeriodEnd))
        {
            DrawTextRight(
                graphics,
                $"Statement Date: {statement.PeriodEnd}",
                PageWidth - Margin,
                y - 2,
                8,
                bold: false);
        }

        DrawTextRight(graphics, $"Contact: {contactName}", PageWidth - Margin, y - 14, 8, false);
        DrawTextRight(graphics, $"Phone: {contactPhone}", PageWidth - Margin, y - 26, 8, false);

        y -= Math.Max(32, (leftMetaLines.Count * 12) + 8);

        const double titleHeight = 64;
        graphics.DrawRectangle(
            new XPen(Blue, 1),
            Margin,
            PageHeight - y,
            ContentWidth,
            titleHeight);
        DrawTextCenter(graphics, "FAMILY RELATIONSHIP ROLL UP", PageWidth / 2, y - 18, 14, true);

        if (!string.IsNullOrWhiteSpace(statement.PeriodStart) &&
            !string.IsNullOrWhiteSpace(statement.PeriodEnd))
        {
            DrawTextCenter(
                graphics,
                $"FOR THE PERIOD {statement.PeriodStart} THROUGH {statement.PeriodEnd}",
                PageWidth / 2,
                y - 39,
                9,
                false);
        }

        DrawTextCenter(
            graphics,
            "Accounts included in the Family: Relationship Account Summary",
            PageWidth / 2,
            y - 55,
            9,
            false);

        y -= titleHeight + 14;
        const double columnGap = 8;
        var halfWidth = (ContentWidth - columnGap) / 2;

        var leftY = DrawBand(graphics, Margin, y, halfWidth, "Balance Requirements");
        var leftBottom = DrawTwoColumnBox(
            graphics,
            Margin,
            leftY,
            halfWidth,
            new List<(string Label, string Value)>
            {
                ("Average Daily Book Balance", FormatAmount(balances.AverageDailyBookBalance)),
                ("Less Average Daily Float", FormatAmount(balances.LessAverageDailyFloat)),
                ("Average Daily Collected Balance", FormatAmount(balances.AverageDailyCollectedBalance)),
                ($"Less DDA Balance Reserve\nRequirement ({statement.RelationshipReservePercent.ToString("0.00000", CultureInfo.InvariantCulture)})", FormatAmount(balances.DdaBalanceReserve)),
                ("Balance to Support Services", FormatAmount(balances.BalanceToSupportServices))
            },
            new[] { 13.5, 13.5, 13.5, 22.0, 13.5 });

        var rightX = Margin + halfWidth + columnGap;
        var rightY = DrawBand(graphics, rightX, y, halfWidth, "Net Earnings");
        var rightBottom = DrawTwoColumnBox(
            graphics,
            rightX,
            rightY,
            halfWidth,
            new List<(string Label, string Value)>
            {
                ("Current Period Credit", FormatAmount(earnings.CurrentPeriodCredit)),
                ("Current Period Analyzed Charges", FormatAmount(earnings.CurrentPeriodAnalyzedCharges)),
                ("Analyzed Charges Due after Credit*", FormatAmount(earnings.AnalyzedChargesDueAfterCredit)),
                ("Total Fees Now Due", FormatAmount(earnings.TotalFeesNowDue))
            },
            null);

        var noteBottom = DrawFamilyCreditNote(graphics, rightX, rightBottom, halfWidth);
        y = Math.Min(leftBottom, noteBottom) - 10;

        y = DrawBand(graphics, Margin, y, ContentWidth, "Relationship Account Summary");

        var accountRows = statement.AccountSummaryRows
            .Select(row => new[]
            {
                row.AccountId,
                FormatAmount(row.AverageLedgerBalance),
                FormatAmount(row.AverageAvailableBalance),
                FormatAmount(row.EarnedCredit),
                FormatAmount(row.ActivityCharge),
                FormatAmount(row.AnalysisPosition)
            })
            .ToList();

        DrawTable(
            graphics,
            Margin,
            y,
            ContentWidth,
            new[]
            {
                "Account\nNumber",
                "Average\nLedger\nBalance",
                "Average\nAvailable\nBalance",
                "Earned\nCredit",
                "Activity\nCharge",
                "Analysis\nPosition"
            },
            accountRows,
            new[] { 17d, 17d, 17d, 16d, 16d, 17d },
            13,
            28,
            8,
            7.5,
            new[] { TextAlignment.Left, TextAlignment.Right, TextAlignment.Right, TextAlignment.Right, TextAlignment.Right, TextAlignment.Right },
            boldFirstColumn: true,
            emphasizedPrefixes: Array.Empty<string>());

        DrawFooter(graphics);
    }

    private void DrawPageTwo(
        PdfDocument document,
        RelationshipStatement statement,
        BalanceRequirements balances,
        AccountHistoryTotals history,
        NetEarnings earnings)
    {
        var page = AddLetterPage(document);
        using var graphics = XGraphics.FromPdfPage(page);

        var y = DrawPageHeader(graphics, "Page 2 of 2");
        y = DrawBand(graphics, Margin, y - 4, ContentWidth, "Service Charge Detail");

        var truncated = false;
        const double minimumYForSummary = 210;

        foreach (var group in statement.ServiceDetailGroups)
        {
            if (y < minimumYForSummary)
            {
                truncated = true;
                break;
            }

            var rows = new List<string[]>
            {
                new[] { group.Category, "", "", "" }
            };

            foreach (var row in group.Rows)
            {
                if (y - (12 * (rows.Count + 2)) < minimumYForSummary)
                {
                    truncated = true;
                    break;
                }

                rows.Add(new[]
                {
                    "    " + row.LineItem,
                    row.VolumeDisplay,
                    row.UnitPriceDisplay,
                    FormatAmount(row.Charge)
                });
            }

            rows.Add(new[]
            {
                "Subtotal " + group.Category,
                "",
                "",
                FormatAmount(group.Subtotal)
            });

            y = DrawTable(
                graphics,
                Margin,
                y,
                ContentWidth,
                new[] { "", "VOLUME", "UNIT\nPRICE", "SERVICE\nCHARGE" },
                rows,
                new[] { 56d, 14d, 14d, 16d },
                12,
                16,
                8,
                8,
                new[] { TextAlignment.Left, TextAlignment.Right, TextAlignment.Right, TextAlignment.Right },
                boldFirstColumn: false,
                emphasizedPrefixes: new[] { group.Category, "subtotal", "total" });

            y -= 6;
            if (truncated)
            {
                break;
            }
        }

        if (truncated)
        {
            DrawTextLeft(
                graphics,
                "*Additional service charge rows omitted from PDF export.",
                Margin + 4,
                y - 8,
                8,
                true);
            y -= 16;
        }

        y = DrawBand(graphics, Margin, y - 2, ContentWidth, "Service Summary");
        y = DrawTable(
            graphics,
            Margin,
            y,
            ContentWidth,
            new[] { "", "" },
            new List<string[]>
            {
                new[] { "Total Activity Charges", FormatAmount(statement.ServiceDetailTotalActivityCharges) },
                new[] { "Total Service Fee Savings due to Special", FormatAmount(statement.ServiceSummaryTotalServiceFeeSavingsDueToSpecial) }
            },
            new[] { 75d, 25d },
            12,
            0,
            8,
            8,
            new[] { TextAlignment.Left, TextAlignment.Right },
            boldFirstColumn: true,
            emphasizedPrefixes: new[] { "total" });

        y -= 8;
        y = DrawBand(graphics, Margin, y, ContentWidth, "Account History");

        var ledger = history.AverageLedgerBalance ?? balances.AverageDailyBookBalance ?? 0m;
        var support = history.BalanceSupportingServices ?? balances.BalanceToSupportServices ?? 0m;
        var required = history.ServiceBalanceRequired ?? balances.ServiceBalanceRequired ?? support;
        var excess = history.ExcessDeficitBalance ?? (ledger - required);

        var historyRow = new[]
        {
            statement.StatementMonth,
            FormatWhole(ledger),
            FormatWhole(support),
            FormatWhole(required),
            FormatWhole(excess, true),
            FormatWhole(earnings.CurrentPeriodCredit),
            FormatWhole(earnings.CurrentPeriodAnalyzedCharges),
            FormatWhole(earnings.TotalFeesNowDue)
        };

        DrawTable(
            graphics,
            Margin,
            y,
            ContentWidth,
            new[]
            {
                "MM/YY",
                "Average\nLedger\nBalance",
                "Balance\nSupporting\nServices",
                "Service\nBalance\nRequired",
                "Excess/\nDeficit\nBalance",
                "Earnings\nAllowance",
                "Analyzed\nCharges",
                "Ttl Fees\nDue This\nStatement"
            },
            new List<string[]>
            {
                historyRow,
                new[] { "YTD", historyRow[1], historyRow[2], historyRow[3], historyRow[4], historyRow[5], historyRow[6], historyRow[7] }
            },
            new[] { 8d, 14d, 14d, 14d, 14d, 12d, 12d, 12d },
            13,
            28,
            7.5,
            6.7,
            new[] { TextAlignment.Left, TextAlignment.Right, TextAlignment.Right, TextAlignment.Right, TextAlignment.Right, TextAlignment.Right, TextAlignment.Right, TextAlignment.Right },
            boldFirstColumn: true,
            emphasizedPrefixes: Array.Empty<string>());

        DrawFooter(graphics);
    }

    private static PdfPage AddLetterPage(PdfDocument document)
    {
        var page = document.AddPage();
        page.Width = XUnit.FromPoint(PageWidth);
        page.Height = XUnit.FromPoint(PageHeight);
        return page;
    }

    private double DrawPageHeader(XGraphics graphics, string pageNumber)
    {
        var yTop = PageHeight - Margin;
        var logoPath = Path.Combine(_environment.WebRootPath, "images", "sunwest-logo.png");

        if (File.Exists(logoPath))
        {
            using var image = XImage.FromFile(logoPath);
            graphics.DrawImage(
                image,
                Margin - LogoLeftShift,
                PageHeight - yTop - LogoYOffset,
                LogoWidth,
                LogoHeight);
        }
        else
        {
            DrawTextLeft(graphics, "Sunwest Bank", Margin, yTop - 18, 16, true, Blue);
        }

        DrawTextRight(graphics, pageNumber, PageWidth - Margin, yTop - 8, 10, true);
        return yTop - HeaderBlockHeight;
    }

    private static double DrawBand(XGraphics graphics, double x, double y, double width, string title)
    {
        const double bandHeight = 14;
        graphics.DrawRectangle(
            new XSolidBrush(Blue),
            x,
            PageHeight - y,
            width,
            bandHeight);
        DrawTextCenter(graphics, title.ToUpperInvariant(), x + (width / 2), y - 10.5, 9, true, White);
        return y - bandHeight;
    }

    private static double DrawFamilyCreditNote(XGraphics graphics, double x, double y, double width)
    {
        const double fontSize = 6.7;
        const double leading = 7.2;
        var noteX = x + 18;
        var noteY = y - 8;
        var lines = WrapText(graphics, "*" + FamilyLevelCreditNote, fontSize, width - 24, true);

        for (var index = 0; index < lines.Count; index++)
        {
            DrawTextLeft(graphics, lines[index], noteX, noteY - (index * leading), fontSize, true);
        }

        return noteY - (lines.Count * leading) - 1;
    }

    private static double DrawTwoColumnBox(
        XGraphics graphics,
        double x,
        double y,
        double width,
        IReadOnlyList<(string Label, string Value)> rows,
        IReadOnlyList<double>? rowHeights)
    {
        var labelWidth = width * 0.72;
        var heights = rowHeights ?? Enumerable.Repeat(13d, rows.Count).ToArray();
        var totalHeight = heights.Sum();
        graphics.DrawRectangle(
            new XPen(Blue, 1),
            x,
            PageHeight - y,
            width,
            totalHeight);

        var rowTop = y;
        for (var index = 0; index < rows.Count; index++)
        {
            var height = heights[index];
            var rowBottom = rowTop - height;
            var labelLines = rows[index].Label.Split('\n');
            var firstBaseline = labelLines.Length > 1 ? rowTop - 10 : rowBottom + 3.5;

            for (var lineIndex = 0; lineIndex < Math.Min(labelLines.Length, 2); lineIndex++)
            {
                DrawFittedText(
                    graphics,
                    labelLines[lineIndex],
                    x,
                    x + labelWidth,
                    firstBaseline - (lineIndex * 8.4),
                    TextAlignment.Left,
                    true,
                    labelLines.Length > 1 ? 8.4 : 8.7,
                    5.5,
                    4);
            }

            DrawFittedText(
                graphics,
                rows[index].Value,
                x + labelWidth,
                x + width,
                firstBaseline,
                TextAlignment.Right,
                true,
                8.7,
                5.5,
                4);

            rowTop -= height;
        }

        return y - totalHeight;
    }

    private static double DrawTable(
        XGraphics graphics,
        double x,
        double y,
        double width,
        IReadOnlyList<string> headers,
        IReadOnlyList<string[]> rows,
        IReadOnlyList<double> columnWidths,
        double rowHeight,
        double headerHeight,
        double fontSize,
        double headerFontSize,
        IReadOnlyList<TextAlignment> headerAlignments,
        bool boldFirstColumn,
        IReadOnlyList<string> emphasizedPrefixes)
    {
        var scale = width / columnWidths.Sum();
        var scaledColumns = columnWidths.Select(value => value * scale).ToArray();
        var tableHeight = headerHeight + (rowHeight * rows.Count);
        graphics.DrawRectangle(
            new XPen(Blue, 1),
            x,
            PageHeight - y,
            width,
            tableHeight);

        var currentX = x;
        if (headerHeight > 0)
        {
            for (var index = 0; index < headers.Count; index++)
            {
                var lines = headers[index].Split('\n');
                var lineGap = Math.Max(5.7, headerFontSize + 0.2);
                var blockHeight = lineGap * lines.Length;
                var firstBaseline = y - ((headerHeight - blockHeight) / 2) - headerFontSize;

                for (var lineIndex = 0; lineIndex < lines.Length; lineIndex++)
                {
                    DrawFittedText(
                        graphics,
                        lines[lineIndex],
                        currentX,
                        currentX + scaledColumns[index],
                        firstBaseline - (lineIndex * lineGap),
                        headerAlignments[index],
                        true,
                        headerFontSize,
                        5,
                        headerAlignments[index] == TextAlignment.Right ? 4 : 2);
                }

                currentX += scaledColumns[index];
            }
        }

        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var rowBottom = y - headerHeight - ((rowIndex + 1) * rowHeight);
            currentX = x;
            var emphasized = emphasizedPrefixes.Any(prefix =>
                rows[rowIndex].Length > 0 &&
                rows[rowIndex][0].StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

            for (var columnIndex = 0; columnIndex < rows[rowIndex].Length; columnIndex++)
            {
                DrawFittedText(
                    graphics,
                    rows[rowIndex][columnIndex],
                    currentX,
                    currentX + scaledColumns[columnIndex],
                    rowBottom + 3.5,
                    columnIndex == 0 ? TextAlignment.Left : TextAlignment.Right,
                    emphasized || (boldFirstColumn && columnIndex == 0),
                    fontSize,
                    5.5,
                    columnIndex == 0 ? 4 : 3.5);

                currentX += scaledColumns[columnIndex];
            }
        }

        return y - tableHeight;
    }

    private static void DrawFittedText(
        XGraphics graphics,
        string? value,
        double left,
        double right,
        double baseline,
        TextAlignment alignment,
        bool bold,
        double fontSize,
        double minFontSize,
        double padding)
    {
        var available = Math.Max(0, (right - left) - (padding * 2));
        var text = value ?? "";
        var size = fontSize;
        var font = CreateFont(size, bold);

        while (size > minFontSize && graphics.MeasureString(text, font).Width > available)
        {
            size -= 0.25;
            font = CreateFont(size, bold);
        }

        if (graphics.MeasureString(text, font).Width > available)
        {
            const string ellipsis = "...";
            while (text.Length > 0 &&
                   graphics.MeasureString(text + ellipsis, font).Width > available)
            {
                text = text[..^1];
            }
            text = text.Length > 0 ? text + ellipsis : ellipsis;
        }

        var width = graphics.MeasureString(text, font).Width;
        var x = alignment switch
        {
            TextAlignment.Right => right - padding - width,
            TextAlignment.Center => left + ((right - left - width) / 2),
            _ => left + padding
        };

        graphics.DrawString(
            text,
            font,
            new XSolidBrush(Black),
            new XPoint(
                x,
                PageHeight - baseline),
            XStringFormats.BaseLineLeft);
    }

    private static List<string> WrapText(
        XGraphics graphics,
        string text,
        double fontSize,
        double maximumWidth,
        bool bold)
    {
        var font = CreateFont(fontSize, bold);
        var lines = new List<string>();
        var current = "";

        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = string.IsNullOrEmpty(current) ? word : current + " " + word;
            if (string.IsNullOrEmpty(current) || graphics.MeasureString(candidate, font).Width <= maximumWidth)
            {
                current = candidate;
            }
            else
            {
                lines.Add(current);
                current = word;
            }
        }

        if (!string.IsNullOrEmpty(current))
        {
            lines.Add(current);
        }

        return lines.Count == 0 ? new List<string> { "" } : lines;
    }

    private static void DrawFooter(XGraphics graphics)
    {
        DrawTextCenter(graphics, "sunwestbank.com | Member FDIC", PageWidth / 2, Margin - 6, 10, true);
    }

    private static void DrawTextLeft(XGraphics graphics, string text, double x, double baseline, double size, bool bold, XColor? color = null)
    {
        graphics.DrawString(
            text,
            CreateFont(size, bold),
            new XSolidBrush(color ?? Black),
            new XPoint(
                x,
                PageHeight - baseline),
            XStringFormats.BaseLineLeft);
    }

    private static void DrawTextRight(XGraphics graphics, string text, double right, double baseline, double size, bool bold)
    {
        var font = CreateFont(size, bold);
        var width = graphics.MeasureString(text, font).Width;
        graphics.DrawString(
            text,
            font,
            new XSolidBrush(Black),
            new XPoint(
                right - width,
                PageHeight - baseline),
            XStringFormats.BaseLineLeft);
    }

    private static void DrawTextCenter(XGraphics graphics, string text, double center, double baseline, double size, bool bold, XColor? color = null)
    {
        var font = CreateFont(size, bold);
        var width = graphics.MeasureString(text, font).Width;
        graphics.DrawString(
            text,
            font,
            new XSolidBrush(color ?? Black),
            new XPoint(
                center - (width / 2),
                PageHeight - baseline),
            XStringFormats.BaseLineLeft);
    }

    private static XFont CreateFont(double size, bool bold)
    {
        return new XFont("DejaVu Sans", size, bold ? XFontStyleEx.Bold : XFontStyleEx.Regular);
    }

    private static string FormatAmount(decimal? value)
    {
        return (value ?? 0m).ToString("#,0.00;(#,0.00)", CultureInfo.InvariantCulture);
    }

    private static string FormatWhole(decimal? value, bool negativeParentheses = false)
    {
        var rounded = decimal.Round(value ?? 0m, 0, MidpointRounding.AwayFromZero);
        var format = negativeParentheses ? "#,0;(#,0)" : "#,0;-#,0";
        return rounded.ToString(format, CultureInfo.InvariantCulture);
    }

    private enum TextAlignment
    {
        Left,
        Center,
        Right
    }

    private sealed class DejaVuFontResolver : IFontResolver
    {
        private const string RegularFace = "DejaVuSans";
        private const string BoldFace = "DejaVuSans-Bold";

        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
        {
            return new FontResolverInfo(isBold ? BoldFace : RegularFace);
        }

        public byte[] GetFont(string faceName)
        {
            var path = faceName == BoldFace
                ? "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
                : "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf";

            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    "Required DejaVu font was not found. Install fonts-dejavu-core.",
                    path);
            }

            return File.ReadAllBytes(path);
        }
    }
}