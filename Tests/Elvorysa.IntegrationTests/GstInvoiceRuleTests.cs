using Elvorysa.Application.Finance;
using Elvorysa.Application.Payments;
using Xunit;

namespace Elvorysa.IntegrationTests;
public sealed class GstInvoiceRuleTests
{
    [Fact]
    public void FinancialYearChangesOnAprilFirst()
    {
        Assert.Equal("2526",GstInvoiceRules.FinancialYear(new DateOnly(2026,3,31)));
        Assert.Equal("2627",GstInvoiceRules.FinancialYear(new DateOnly(2026,4,1)));
        Assert.Equal("EL/2627/00001",GstInvoiceRules.Number("EL",new DateOnly(2026,4,1),1));
        Assert.Equal(16,GstInvoiceRules.Number("ABCDE",new DateOnly(2026,4,1),99999).Length);
        Assert.Throws<GatewayConfigurationException>(()=>GstInvoiceRules.Number("EL",new DateOnly(2026,4,1),100000));
    }
    [Fact]
    public void TaxComponentsPreservePaidPaise()
    {
        var intra=GstInvoiceRules.Split(18.01m,"09","09");
        Assert.Equal((9m,9.01m,0m),intra);
        Assert.Equal((0m,0m,18.01m),GstInvoiceRules.Split(18.01m,"09","07"));
        Assert.Throws<GatewayConfigurationException>(()=>GstInvoiceRules.Split(18m,"04","04"));
    }
    [Fact]
    public void HistoricalHsnAndDeliveryStateRequired()
    {
        Assert.True(GstInvoiceRules.Hsn("33049990"));
        Assert.False(GstInvoiceRules.Hsn(null));
        Assert.False(GstInvoiceRules.Hsn("3304"));
        Assert.Equal("09",GstInvoiceRules.StateCode(" Uttar Pradesh "));
        Assert.Null(GstInvoiceRules.StateCode("Unknown"));
    }
}
