using Salon.Api.Reports;
using Xunit;

namespace Salon.Security.Tests;

public sealed class DayClosingThermalReportTests
{
    [Fact]
    public void A4And80mmReportsRenderInEnglishAndArabic()
    {
        RdlcRenderVerifier.VerifyDayClosing();
    }
}
