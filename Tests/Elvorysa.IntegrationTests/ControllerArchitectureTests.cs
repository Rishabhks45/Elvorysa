using Elvorysa.Api.Controllers;
using Elvorysa.Application.Auth;
using Elvorysa.Domain.Identity;
using Elvorysa.Infrastructure.Payments;
using Elvorysa.Persistence;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Elvorysa.IntegrationTests;

public sealed class ControllerArchitectureTests
{
    [Fact]
    public void BusinessControllersInjectSenderAndDoNotInjectBusinessServices()
    {
        var businessAssemblies = new[]
        {
            typeof(ICustomerAccount).Assembly,
            typeof(User).Assembly,
            typeof(RazorpayApi).Assembly,
            typeof(ElvorysaDbContext).Assembly
        };
        var controllers = typeof(ApiControllerBase).Assembly.GetTypes()
            .Where(type => type.IsAssignableTo(typeof(ControllerBase)) && !type.IsAbstract && type != typeof(HealthController));

        Assert.All(controllers, controller =>
        {
            var parameters = controller.GetConstructors().SelectMany(constructor => constructor.GetParameters()).ToArray();
            Assert.Contains(parameters, parameter => parameter.ParameterType == typeof(ISender));
            Assert.DoesNotContain(parameters, parameter => businessAssemblies.Contains(parameter.ParameterType.Assembly));
        });
    }
}
