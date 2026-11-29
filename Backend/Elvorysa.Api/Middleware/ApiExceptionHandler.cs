using Elvorysa.Application.Catalog;
using Elvorysa.Application.Auth;
using Elvorysa.Application.Inventory;
using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;

namespace Elvorysa.Api.Middleware;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (context.Response.HasStarted || context.RequestAborted.IsCancellationRequested) return false;
        var status = exception switch
        {
            ValidationException => 400,
            CatalogException e => e.Status,
            AdminUserManagementException e => e.Status,
            InventoryException e => e.Status,
            GatewayConfigurationException e => e.Status,
            BadHttpRequestException e => e.StatusCode,
            _ => 500
        };
        var message = exception switch
        {
            ValidationException => "Validation failed.",
            CatalogException e => e.Message,
            AdminUserManagementException e => e.Message,
            InventoryException e => e.Message,
            GatewayConfigurationException e => e.Message,
            BadHttpRequestException => "Invalid HTTP request.",
            _ => "An unexpected server error occurred."
        };
        if (status >= 500) logger.LogError("API request failed. Status {Status}; exception type {ExceptionType}; trace {TraceId}.", status, exception.GetType().Name, context.TraceIdentifier);
        var errors = exception is ValidationException validation ? validation.Errors.GroupBy(e=>e.PropertyName).ToDictionary(g=>g.Key,g=>g.Select(e=>e.ErrorMessage).Distinct().ToArray()) : null;
        context.Response.StatusCode = status;
        context.Response.Headers.CacheControl = "no-store";
        await context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail(message, errors), ct);
        return true;
    }
}
