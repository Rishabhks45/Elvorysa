using Elvorysa.Application.Finance;
using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using Xunit;
namespace Elvorysa.IntegrationTests;
public sealed class GstCreditAllocationTests
{
    private static GstInvoiceLine Line()=>new(Guid.NewGuid(),"SKU","Product","33049990",3,10.00m,0m,30m,18m,2.70m,2.70m,0m,35.40m);
    [Fact]
    public void SmallTenderRoundingConservesOriginalTaxComponents()
    {
        var original=Line();
        var first=GstCreditAllocationRules.Allocate(original,[],1,11.79m);
        var second=GstCreditAllocationRules.Allocate(original,[first],1,11.80m);
        var third=GstCreditAllocationRules.Allocate(original,[first,second],1,11.81m);
        var rows=new[]{first,second,third};
        Assert.Equal(original.Total,rows.Sum(x=>x.Total));
        Assert.Equal(original.Taxable,rows.Sum(x=>x.Taxable));
        Assert.Equal(original.Cgst,rows.Sum(x=>x.Cgst));
        Assert.Equal(original.Sgst,rows.Sum(x=>x.Sgst));
        Assert.Equal(0m,rows.Sum(x=>x.Igst));
    }
    [Fact]
    public void RejectMaterialMismatchAndExcessQuantity()
    {
        var original=Line();
        Assert.Throws<GatewayConfigurationException>(()=>GstCreditAllocationRules.Allocate(original,[],1,10m));
        Assert.Throws<GatewayConfigurationException>(()=>GstCreditAllocationRules.Allocate(original,[],4,35.40m));
    }
}
