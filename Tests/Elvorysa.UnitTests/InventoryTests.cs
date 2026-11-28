using Elvorysa.Domain.Catalog;
using Xunit;
namespace Elvorysa.UnitTests;
public sealed class InventoryTests
{
    [Fact] public void AvailableExcludesReserved()=>Assert.Equal(85,Inventory.CalculateAvailable(100,15));
    [Theory][InlineData(-1,0)][InlineData(1,2)][InlineData(5,-1)] public void InvalidStockRejected(int q,int r)=>Assert.Throws<ArgumentOutOfRangeException>(()=>Inventory.CalculateAvailable(q,r));
}
