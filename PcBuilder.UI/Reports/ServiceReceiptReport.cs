using System.Drawing.Printing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using PcBuilder.Entities.Entities;
using PcBuilder.UI.Helpers;

namespace PcBuilder.UI.Reports;

/// <summary>
/// Pure-C# DevExpress <see cref="XtraReport"/> printable Technical Service Acceptance / Delivery Receipt
/// (<c>Servis Kabul / Teslim Fişi</c>) supporting print preview and 1-click PDF export.
/// </summary>
public sealed class ServiceReceiptReport : XtraReport
{
    private const float PageContentWidth = 690f;

    public ServiceReceiptReport(RepairTicket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);

        PaperKind = DXPaperKind.A4;
        ReportUnit = ReportUnit.HundredthsOfAnInch;
        Margins = new Margins(65, 65, 60, 60);
        DisplayName = $"Servis_Fisi_{ticket.Id}";

        var topMargin = new TopMarginBand { HeightF = 60f };
        var bottomMargin = new BottomMarginBand { HeightF = 60f };
        var reportHeader = BuildReportHeader(ticket);
        var detailBand = BuildDetailBand(ticket);
        var reportFooter = BuildReportFooter();

        Bands.AddRange(new Band[]
        {
            topMargin,
            reportHeader,
            detailBand,
            reportFooter,
            bottomMargin
        });
    }

    private static ReportHeaderBand BuildReportHeader(RepairTicket ticket)
    {
        var band = new ReportHeaderBand { HeightF = 115f };

        var lblCompany = new XRLabel
        {
            Text = "PcBuilder Teknik Servis",
            BoundsF = new RectangleF(0f, 0f, 420f, 34f),
            Font = new Font("Segoe UI", 17F, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 58, 138),
            TextAlignment = TextAlignment.MiddleLeft
        };

        var lblDocTitle = new XRLabel
        {
            Text = "SERVİS KABUL / TESLİM FİŞİ",
            BoundsF = new RectangleF(0f, 36f, 420f, 24f),
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105),
            TextAlignment = TextAlignment.MiddleLeft
        };

        var lblTicketMeta = new XRLabel
        {
            Text =
                $"Fiş / Kayıt No: #{ticket.Id}\n" +
                $"Kayıt Tarihi: {ticket.CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm}\n" +
                $"Basım Tarihi: {DateTime.Now:dd.MM.yyyy HH:mm}",
            BoundsF = new RectangleF(420f, 0f, PageContentWidth - 420f, 72f),
            Multiline = true,
            Font = new Font("Segoe UI", 9.25F, FontStyle.Regular),
            ForeColor = Color.FromArgb(51, 65, 85),
            TextAlignment = TextAlignment.TopRight
        };

        var divider = new XRLine
        {
            BoundsF = new RectangleF(0f, 84f, PageContentWidth, 12f),
            LineWidth = 2f,
            ForeColor = Color.FromArgb(37, 99, 235)
        };

        band.Controls.AddRange(new XRControl[] { lblCompany, lblDocTitle, lblTicketMeta, divider });
        return band;
    }

    private static DetailBand BuildDetailBand(RepairTicket ticket)
    {
        var band = new DetailBand();
        float y = 6f;

        var customer = ticket.Device?.Customer;
        var device = ticket.Device;
        var statusText = UiDisplayHelper.GetTicketStatusLabel(ticket.Status);

        // 1. Customer & Device Two-Column Info Table
        var infoTable = new XRTable
        {
            BoundsF = new RectangleF(0f, y, PageContentWidth, 110f),
            Borders = BorderSide.All,
            BorderColor = Color.FromArgb(203, 213, 225),
            Padding = new PaddingInfo(8, 8, 5, 5)
        };

        infoTable.Rows.Add(CreateSectionHeaderRow("MÜŞTERİ BİLGİLERİ", "CİHAZ VE SERVİS BİLGİLERİ"));
        infoTable.Rows.Add(CreateTwoColumnInfoRow(
            $"Ad Soyad: {customer?.FullName ?? "—"}\n" +
            $"Telefon: {customer?.Phone ?? "—"}\n" +
            $"E-posta: {customer?.Email ?? "—"}\n" +
            $"Adres: {customer?.Address ?? "—"}",
            $"Cihaz Türü: {(device is null ? "—" : UiDisplayHelper.GetDeviceTypeLabel(device.DeviceType))}\n" +
            $"Marka / Model: {(device is null ? "—" : $"{device.Brand} {device.Model}")}\n" +
            $"Seri Numarası: {device?.SerialNumber ?? "—"}\n" +
            $"Teknisyen: {ticket.Technician?.FullName ?? "Atanmadı"}   |   Durum: {statusText}"));

        band.Controls.Add(infoTable);
        y += 126f;

        // 2. Fault Description & Diagnosis Notes
        var lblFaultHeader = CreateSectionCaption("BİLDİRİLEN ARIZA VE ŞİKAYET", y);
        band.Controls.Add(lblFaultHeader);
        y += 24f;

        var lblFaultBody = CreateBoxedBodyLabel(ticket.FaultDescription, y, 56f);
        band.Controls.Add(lblFaultBody);
        y += 68f;

        var lblDiagnosisHeader = CreateSectionCaption("TEKNİK TESPİT VE ONARIM NOTLARI", y);
        band.Controls.Add(lblDiagnosisHeader);
        y += 24f;

        var diagnosisText = string.IsNullOrWhiteSpace(ticket.DiagnosisNotes)
            ? "Henüz teknik tespit notu girilmemiştir."
            : ticket.DiagnosisNotes;
        var lblDiagnosisBody = CreateBoxedBodyLabel(diagnosisText, y, 64f);
        band.Controls.Add(lblDiagnosisBody);
        y += 80f;

        // 3. Used Parts Table
        var lblPartsHeader = CreateSectionCaption("KULLANILAN YEDEK PARÇALAR", y);
        band.Controls.Add(lblPartsHeader);
        y += 24f;

        var activeParts = ticket.TicketParts.Where(tp => tp.IsActive).ToList();
        var partsTable = BuildPartsTable(activeParts, y, out var partsTableHeight);
        band.Controls.Add(partsTable);
        y += partsTableHeight + 16f;

        // 4. Financial Totals Box
        var partsSum = activeParts.Sum(p => p.LineTotal);
        var finalTotal = ticket.FinalCost ?? Math.Max(ticket.EstimatedCost, partsSum);

        var totalsBox = new XRTable
        {
            BoundsF = new RectangleF(PageContentWidth - 290f, y, 290f, 84f),
            Borders = BorderSide.All,
            BorderColor = Color.FromArgb(203, 213, 225),
            Padding = new PaddingInfo(8, 8, 4, 4)
        };

        totalsBox.Rows.Add(CreateTotalRow("Parça Ara Toplamı:", $"{partsSum:N2} ₺", bold: false));
        totalsBox.Rows.Add(CreateTotalRow("Tahmini Servis Tutarı:", $"{ticket.EstimatedCost:N2} ₺", bold: false));
        totalsBox.Rows.Add(CreateTotalRow("GENEL TOPLAM:", $"{finalTotal:N2} ₺", bold: true, highlight: true));

        band.Controls.Add(totalsBox);
        band.HeightF = y + 98f;

        return band;
    }

    private static ReportFooterBand BuildReportFooter()
    {
        var band = new ReportFooterBand
        {
            HeightF = 145f,
            PrintAtBottom = true
        };

        var lblTerms = new XRLabel
        {
            Text =
                "Bilgilendirme: Teslime hazır bildirimi yapılan cihazların 30 gün içerisinde teslim alınması gerekmektedir. " +
                "Yedek parça değişimlerinde üretici/distribütör garantisi geçerlidir; kullanıcı kaynaklı sıvı ve darbe hasarları garanti kapsamı dışındadır.",
            BoundsF = new RectangleF(0f, 8f, PageContentWidth, 44f),
            Multiline = true,
            Font = new Font("Segoe UI", 8.25F, FontStyle.Italic),
            ForeColor = Color.FromArgb(100, 116, 139)
        };

        var lblCustomerSign = new XRLabel
        {
            Text = "Müşteri Ad Soyad / İmza\n\n....................................................",
            BoundsF = new RectangleF(30f, 68f, 250f, 64f),
            Multiline = true,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            TextAlignment = TextAlignment.TopCenter
        };

        var lblTechnicianSign = new XRLabel
        {
            Text = "Teknisyen Kaşe / İmza\n\n....................................................",
            BoundsF = new RectangleF(PageContentWidth - 280f, 68f, 250f, 64f),
            Multiline = true,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            TextAlignment = TextAlignment.TopCenter
        };

        band.Controls.AddRange(new XRControl[] { lblTerms, lblCustomerSign, lblTechnicianSign });
        return band;
    }

    private static XRTableRow CreateSectionHeaderRow(string leftTitle, string rightTitle)
    {
        var row = new XRTableRow { HeightF = 26f };
        row.Cells.Add(new XRTableCell
        {
            Text = leftTitle,
            WidthF = PageContentWidth / 2f,
            BackColor = Color.FromArgb(241, 245, 249),
            ForeColor = Color.FromArgb(30, 41, 59),
            Font = new Font("Segoe UI", 9.25F, FontStyle.Bold)
        });
        row.Cells.Add(new XRTableCell
        {
            Text = rightTitle,
            WidthF = PageContentWidth / 2f,
            BackColor = Color.FromArgb(241, 245, 249),
            ForeColor = Color.FromArgb(30, 41, 59),
            Font = new Font("Segoe UI", 9.25F, FontStyle.Bold)
        });
        return row;
    }

    private static XRTableRow CreateTwoColumnInfoRow(string leftBody, string rightBody)
    {
        var row = new XRTableRow { HeightF = 84f };
        row.Cells.Add(new XRTableCell
        {
            Text = leftBody,
            WidthF = PageContentWidth / 2f,
            Multiline = true,
            Font = new Font("Segoe UI", 9F, FontStyle.Regular)
        });
        row.Cells.Add(new XRTableCell
        {
            Text = rightBody,
            WidthF = PageContentWidth / 2f,
            Multiline = true,
            Font = new Font("Segoe UI", 9F, FontStyle.Regular)
        });
        return row;
    }

    private static XRLabel CreateSectionCaption(string title, float y)
    {
        return new XRLabel
        {
            Text = title,
            BoundsF = new RectangleF(0f, y, PageContentWidth, 22f),
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 58, 138)
        };
    }

    private static XRLabel CreateBoxedBodyLabel(string text, float y, float height)
    {
        return new XRLabel
        {
            Text = text,
            BoundsF = new RectangleF(0f, y, PageContentWidth, height),
            Multiline = true,
            CanGrow = true,
            Borders = BorderSide.All,
            BorderColor = Color.FromArgb(203, 213, 225),
            Padding = new PaddingInfo(8, 8, 6, 6),
            Font = new Font("Segoe UI", 9.25F, FontStyle.Regular)
        };
    }

    private static XRTable BuildPartsTable(List<TicketPart> parts, float y, out float totalHeight)
    {
        var rowCount = Math.Max(1, parts.Count) + 1;
        totalHeight = rowCount * 26f;

        var table = new XRTable
        {
            BoundsF = new RectangleF(0f, y, PageContentWidth, totalHeight),
            Borders = BorderSide.All,
            BorderColor = Color.FromArgb(203, 213, 225),
            Padding = new PaddingInfo(6, 6, 4, 4)
        };

        var header = new XRTableRow
        {
            HeightF = 26f,
            BackColor = Color.FromArgb(241, 245, 249),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold)
        };
        header.Cells.Add(new XRTableCell { Text = "Parça / Model", WidthF = 370f });
        header.Cells.Add(new XRTableCell { Text = "Adet", WidthF = 70f, TextAlignment = TextAlignment.MiddleCenter });
        header.Cells.Add(new XRTableCell { Text = "Birim Fiyat (₺)", WidthF = 125f, TextAlignment = TextAlignment.MiddleRight });
        header.Cells.Add(new XRTableCell { Text = "Toplam (₺)", WidthF = 125f, TextAlignment = TextAlignment.MiddleRight });
        table.Rows.Add(header);

        if (parts.Count == 0)
        {
            var emptyRow = new XRTableRow
            {
                HeightF = 26f,
                Font = new Font("Segoe UI", 9F, FontStyle.Italic),
                ForeColor = Color.FromArgb(100, 116, 139)
            };
            emptyRow.Cells.Add(new XRTableCell
            {
                Text = "Bu servis kaydında stoktan yedek parça kullanımı bulunmamaktadır.",
                WidthF = PageContentWidth
            });
            table.Rows.Add(emptyRow);
            return table;
        }

        foreach (var tp in parts)
        {
            var row = new XRTableRow
            {
                HeightF = 26f,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular)
            };
            var partName = tp.HardwarePart is null
                ? $"Parça #{tp.HardwarePartId}"
                : $"{tp.HardwarePart.Brand} {tp.HardwarePart.Name}";

            row.Cells.Add(new XRTableCell { Text = partName, WidthF = 370f });
            row.Cells.Add(new XRTableCell { Text = tp.Quantity.ToString(), WidthF = 70f, TextAlignment = TextAlignment.MiddleCenter });
            row.Cells.Add(new XRTableCell { Text = $"{tp.UnitPrice:N2}", WidthF = 125f, TextAlignment = TextAlignment.MiddleRight });
            row.Cells.Add(new XRTableCell { Text = $"{tp.LineTotal:N2}", WidthF = 125f, TextAlignment = TextAlignment.MiddleRight });
            table.Rows.Add(row);
        }

        return table;
    }

    private static XRTableRow CreateTotalRow(string label, string amount, bool bold, bool highlight = false)
    {
        var row = new XRTableRow
        {
            HeightF = 28f,
            BackColor = highlight ? Color.FromArgb(239, 246, 255) : Color.Transparent,
            Font = new Font("Segoe UI", bold ? 10F : 9F, bold ? FontStyle.Bold : FontStyle.Regular)
        };

        row.Cells.Add(new XRTableCell
        {
            Text = label,
            WidthF = 165f,
            TextAlignment = TextAlignment.MiddleLeft
        });
        row.Cells.Add(new XRTableCell
        {
            Text = amount,
            WidthF = 125f,
            TextAlignment = TextAlignment.MiddleRight
        });

        return row;
    }
}
