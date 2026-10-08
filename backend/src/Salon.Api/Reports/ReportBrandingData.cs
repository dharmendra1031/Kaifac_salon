using System.Data;
using Microsoft.Reporting.NETCore;

namespace Salon.Api.Reports;

/// <summary>
/// Common branding datasource shared by every RDLC report.
/// The RDLC reads the salon name and logo from the ReportBranding dataset.
/// </summary>
public sealed class ReportBrandingData
{
    public const string DataSourceName = "ReportBranding";

    private static readonly byte[] TransparentPixel =
        Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");

    private ReportBrandingData(
        string salonName,
        byte[] logoBytes,
        string logoMimeType)
    {
        SalonName = salonName;
        LogoBytes = logoBytes;
        LogoMimeType = logoMimeType;
        HasLogo = logoBytes.Length > 0 && !ReferenceEquals(logoBytes, TransparentPixel);
    }

    public string SalonName { get; }
    public byte[] LogoBytes { get; }
    public string LogoMimeType { get; }
    public bool HasLogo { get; }

    public static ReportBrandingData Create(
        string? salonName,
        byte[]? logoBytes,
        string? logoMimeType)
    {
        var hasLogo = logoBytes is { Length: > 0 };

        return new ReportBrandingData(
            string.IsNullOrWhiteSpace(salonName)
                ? "Salon"
                : salonName.Trim(),
            hasLogo
                ? logoBytes!
                : TransparentPixel,
            hasLogo && !string.IsNullOrWhiteSpace(logoMimeType)
                ? logoMimeType
                : "image/png");
    }

    public void AddTo(LocalReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var table = new DataTable(DataSourceName)
        {
            Locale = System.Globalization.CultureInfo.InvariantCulture
        };

        table.Columns.Add("SalonName", typeof(string));
        table.Columns.Add("Logo", typeof(byte[]));
        table.Columns.Add("LogoMimeType", typeof(string));
        table.Columns.Add("HasLogo", typeof(bool));

        table.Rows.Add(
            SalonName,
            LogoBytes,
            LogoMimeType,
            HasLogo);

        report.DataSources.Add(
            new ReportDataSource(
                DataSourceName,
                table));
    }
}
