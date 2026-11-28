namespace Elvorysa.Contracts;
public sealed record UpdateProfileRequest(string FirstName,string LastName,string? Mobile);
public sealed record CustomerAccountDto(UserProfileDto Profile,bool HasAvatar);
public sealed record AvatarUploadRequest(byte[] Png);
public sealed record AddressInput(string Type,string FullName,string Mobile,string AddressLine1,string? AddressLine2,string City,string State,string PostalCode,bool IsDefault=false);
public sealed record AddressDto(Guid Id,string Type,string FullName,string Mobile,string AddressLine1,string? AddressLine2,string City,string State,string PostalCode,bool IsDefault);
