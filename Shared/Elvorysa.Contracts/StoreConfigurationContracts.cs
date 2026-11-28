namespace Elvorysa.Contracts;
public sealed record TaxRateInput(string Name,decimal Rate,bool IsActive=true);
public sealed record TaxRateDto(Guid Id,string Name,decimal Rate,bool IsActive);
public sealed record ShippingMethodInput(string Name,decimal Charge,decimal? FreeShippingThreshold,int? EstimatedDays,bool IsActive=true);
public sealed record ShippingMethodDto(Guid Id,string Name,decimal Charge,decimal? FreeShippingThreshold,int? EstimatedDays,bool IsActive);
