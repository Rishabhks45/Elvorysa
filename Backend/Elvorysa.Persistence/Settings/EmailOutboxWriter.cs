using System.Globalization;
using System.Text.Json;
using Elvorysa.Domain.Settings;
using Elvorysa.Domain.Orders;

namespace Elvorysa.Persistence.Settings;
public static class EmailOutboxWriter
{
    // Add to the caller's DbContext; the business transaction commits the event.
    // No network call or independent SaveChanges occurs here.
    public static void Add(ElvorysaDbContext db,string code,string key,Guid? user,DateTimeOffset now,Guid? orderId=null,Guid? cartId=null,params (string Key,string Value)[] values)
    {
        if(!user.HasValue)return;
        db.EmailOutbox.Add(new EmailOutbox{EventKey=code+":"+key,Code=code,UserId=user.Value,OrderId=orderId,CartId=cartId,
            PayloadJson=JsonSerializer.Serialize(values.ToDictionary(x=>x.Key,x=>x.Value,StringComparer.Ordinal)),CreatedAt=now,NextAttemptAt=now});
    }
    public static void Order(ElvorysaDbContext db,string code,Order order,string key,DateTimeOffset now,params (string Key,string Value)[] extra)
        =>Add(db,code,key,order.UserId,now,order.Id,null,new[]{("OrderNumber",order.OrderNumber)}.Concat(extra).ToArray());
    public static string Money(decimal amount)=>amount.ToString("0.00",CultureInfo.InvariantCulture);
}
