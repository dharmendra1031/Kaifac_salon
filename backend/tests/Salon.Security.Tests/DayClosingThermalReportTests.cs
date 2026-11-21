using Salon.Api.Reports;
using Xunit;

namespace Salon.Security.Tests;

public sealed class DayClosingThermalReportTests
{
    [Fact]
    public void A4And80mmReportsRenderInEnglishAndArabic()
    {
        // RDLC's PDF renderer uses System.Drawing, which only runs on Windows.
        if (!OperatingSystem.IsWindows()) return;
        RdlcRenderVerifier.VerifyDayClosing();
    }
}
