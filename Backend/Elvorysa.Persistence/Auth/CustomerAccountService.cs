using System.Text.RegularExpressions;
using Elvorysa.Application.Auth;
using Elvorysa.Application.Catalog;
using Elvorysa.Contracts;
using Elvorysa.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Role=Elvorysa.Domain.Identity.UserRole;
namespace Elvorysa.Persistence.Auth;

public sealed class CustomerAccountService(ElvorysaDbContext db,TimeProvider clock):ICustomerAccount
{
    private static string Required(string? value,int max,string label)
    {
        value=value?.Trim();
        if(string.IsNullOrWhiteSpace(value)||value.Length>max||value.Any(char.IsControl))throw new CatalogException("Invalid "+label+".");
        return value;
    }
    private static string? Optional(string? value,int max,string label)=>string.IsNullOrWhiteSpace(value)?null:Required(value,max,label);
    private static string Mobile(string? value)
    {
        var s=Required(value,10,"mobile number");
        if(!Regex.IsMatch(s,@"^[0-9]{10}$"))throw new CatalogException("Enter a 10-digit mobile number.");
        return s;
    }
    private async Task<User> User(Guid actor,CancellationToken ct)=>await db.Users.SingleOrDefaultAsync(x=>x.Id==actor&&x.IsActive&&x.Role==Role.Customer,ct)??throw new CatalogException("Customer account unavailable.",404);
    private static UserProfileDto Dto(User u)=>new(u.Id,u.FirstName,u.LastName,u.Email,u.Mobile,(Elvorysa.Contracts.UserRole)(int)u.Role,u.EmailVerified,u.MobileVerified);
    public async Task<UserProfileDto> Profile(Guid actor,CancellationToken ct)=>Dto(await User(actor,ct));
    public async Task<UserProfileDto> Update(Guid actor,UpdateProfileRequest input,CancellationToken ct)
    {
        var first=Required(input.FirstName,100,"first name");var last=Required(input.LastName,100,"last name");var mobile=string.IsNullOrWhiteSpace(input.Mobile)?null:Mobile(input.Mobile);
        var user=await User(actor,ct);user.FirstName=first;user.LastName=last;
        if(user.Mobile!=mobile){user.Mobile=mobile;user.MobileVerified=false;}
        user.UpdatedAt=clock.GetUtcNow();await db.SaveChangesAsync(ct);return Dto(user);
    }
    private IQueryable<UserAddress> Own(Guid actor)=>db.UserAddresses.Where(x=>x.UserId==actor);
    public async Task<IReadOnlyList<AddressDto>> Addresses(Guid actor,CancellationToken ct)=>await Own(actor).AsNoTracking().OrderByDescending(x=>x.IsDefault).ThenBy(x=>x.Type).ThenByDescending(x=>x.CreatedAt).Select(x=>new AddressDto(x.Id,x.Type,x.FullName,x.Mobile,x.AddressLine1,x.AddressLine2,x.City,x.State,x.PostalCode,x.IsDefault)).ToListAsync(ct);
    private async Task Lock(Guid actor,CancellationToken ct)
    {
        // Separate advisory-lock namespace; serialize each customer's default-address changes.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(721948565, hashtext({actor.ToString("D")}))",ct);
        _=await User(actor,ct);
    }
    private async Task<UserAddress> Find(Guid actor,Guid id,CancellationToken ct)=>await Own(actor).SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new CatalogException("Address not found.",404);
    private async Task ClearDefault(Guid actor,string type,CancellationToken ct)
    {
        await Own(actor).Where(x=>x.Type==type&&x.IsDefault).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.IsDefault,false).SetProperty(x=>x.UpdatedAt,clock.GetUtcNow()),ct);
    }
    private async Task EnsureDefault(Guid actor,string type,CancellationToken ct)
    {
        if(await Own(actor).AnyAsync(x=>x.Type==type&&x.IsDefault,ct))return;
        var id=await Own(actor).Where(x=>x.Type==type).OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id).Select(x=>(Guid?)x.Id).FirstOrDefaultAsync(ct);
        if(id.HasValue)await Own(actor).Where(x=>x.Id==id.Value).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.IsDefault,true),ct);
    }
    public async Task<IReadOnlyList<AddressDto>> SaveAddress(Guid actor,Guid? id,AddressInput input,CancellationToken ct)
    {
        if(input.Type is not ("Shipping" or "Billing" or "Other"))throw new CatalogException("Choose a valid address type.");
        var name=Required(input.FullName,160,"full name");var mobile=Mobile(input.Mobile);var line1=Required(input.AddressLine1,250,"address");var line2=Optional(input.AddressLine2,250,"address line 2");var city=Required(input.City,100,"city");var state=Required(input.State,100,"state");var pin=Required(input.PostalCode,6,"PIN code");
        if(!Regex.IsMatch(pin,@"^[1-9][0-9]{5}$"))throw new CatalogException("Enter a valid six-digit Indian PIN code.");
        await using var tx=await db.Database.BeginTransactionAsync(ct);await Lock(actor,ct);
        var row=id.HasValue?await Find(actor,id.Value,ct):new UserAddress{UserId=actor,CreatedAt=clock.GetUtcNow()};
        if(!id.HasValue&&await Own(actor).CountAsync(ct)>=20)throw new CatalogException("Maximum 20 saved addresses.");
        var oldType=row.Type;
        bool makeDefault=input.IsDefault||(row.IsDefault&&oldType==input.Type)||!await Own(actor).AnyAsync(x=>x.Type==input.Type&&x.Id!=row.Id&&x.IsDefault,ct);
        if(makeDefault)await ClearDefault(actor,input.Type,ct);
        row.Type=input.Type;row.FullName=name;row.Mobile=mobile;row.AddressLine1=line1;row.AddressLine2=line2;row.City=city;row.State=state;row.Country="IN";row.PostalCode=pin;row.IsDefault=makeDefault;row.UpdatedAt=clock.GetUtcNow();
        if(id.HasValue)db.Entry(row).Property(x=>x.IsDefault).IsModified=true;else db.UserAddresses.Add(row);
        await db.SaveChangesAsync(ct);
        if(id.HasValue&&oldType!=row.Type)await EnsureDefault(actor,oldType,ct);
        var result=await Addresses(actor,ct);await tx.CommitAsync(ct);return result;
    }
    public async Task<IReadOnlyList<AddressDto>> RemoveAddress(Guid actor,Guid id,CancellationToken ct)
    {
        await using var tx=await db.Database.BeginTransactionAsync(ct);await Lock(actor,ct);
        var row=await Find(actor,id,ct);row.IsDeleted=true;row.IsDefault=false;row.UpdatedAt=clock.GetUtcNow();await db.SaveChangesAsync(ct);
        await EnsureDefault(actor,row.Type,ct);var result=await Addresses(actor,ct);await tx.CommitAsync(ct);return result;
    }
    public async Task<IReadOnlyList<AddressDto>> DefaultAddress(Guid actor,Guid id,CancellationToken ct)
    {
        await using var tx=await db.Database.BeginTransactionAsync(ct);await Lock(actor,ct);
        var row=await Find(actor,id,ct);await ClearDefault(actor,row.Type,ct);row.IsDefault=true;row.UpdatedAt=clock.GetUtcNow();db.Entry(row).Property(x=>x.IsDefault).IsModified=true;await db.SaveChangesAsync(ct);
        var result=await Addresses(actor,ct);await tx.CommitAsync(ct);return result;
    }
}
