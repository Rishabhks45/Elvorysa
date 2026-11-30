namespace Elvorysa.Mobile.State;

// A single persisted snapshot binds pending anonymous items to the first customer
// who accepts them. A crash cannot turn a bound retry back into another guest's bag.
public sealed record GuestLine(Guid VariantId, string Slug, string Name, string Sku, string? ImageUrl, decimal Price, int Quantity, int Available);
public sealed record GuestBagJournal(GuestLine[] Guest, Guid? PendingOwner, GuestLine[] Pending)
{
    public static GuestBagJournal Empty => new([], null, []);
    public static GuestLine[] Normalize(IEnumerable<GuestLine> lines) => lines
        .Where(x => x is not null && x.VariantId != Guid.Empty && x.Quantity is >= 1 and <= 20)
        .GroupBy(x => x.VariantId).Select(g => g.OrderByDescending(x => x.Quantity).First()).Take(50).ToArray();
    public GuestBagJournal Bind(Guid customer) =>
        new([], customer, Normalize((PendingOwner == customer ? Pending : []).Concat(Guest)));
    public GuestBagJournal ClearBound() => new(Guest, null, []);
}
