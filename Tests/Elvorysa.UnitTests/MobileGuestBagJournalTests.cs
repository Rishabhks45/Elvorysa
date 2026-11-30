using Elvorysa.Mobile.State;
using Xunit;
namespace Elvorysa.UnitTests;
public sealed class MobileGuestBagJournalTests
{
    private static GuestLine Line(Guid id,int quantity) => new(id,"product","Product","sku",null,100,quantity,20);
    [Fact]
    public void RestartRecoversOnlyOriginalCustomersPendingMerge()
    {
        var a=Guid.NewGuid();var b=Guid.NewGuid();var variant=Guid.NewGuid();
        var journal=new GuestBagJournal([],a,[Line(variant,3)]);
        Assert.Equal(3,Assert.Single(journal.Bind(a).Pending).Quantity);
        Assert.Empty(journal.Bind(b).Pending);
    }
    [Fact]
    public void BindMergesExistingGuestAndPendingUsingMaximumQuantity()
    {
        var a=Guid.NewGuid();var variant=Guid.NewGuid();
        var journal=new GuestBagJournal([Line(variant,2)],a,[Line(variant,4)]);
        var next=journal.Bind(a);
        Assert.Empty(next.Guest);
        Assert.Equal(a,next.PendingOwner);
        Assert.Equal(4,Assert.Single(next.Pending).Quantity);
    }
    [Fact]
    public void SignOutDoesNotExposeBoundLinesToGuest()
    {
        var journal=new GuestBagJournal([],Guid.NewGuid(),[Line(Guid.NewGuid(),2)]).ClearBound();
        Assert.Null(journal.PendingOwner);Assert.Empty(journal.Pending);Assert.Empty(journal.Guest);
    }
}
