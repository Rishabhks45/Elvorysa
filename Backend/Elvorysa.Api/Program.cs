using Serilog;

namespace Elvorysa.Api;

public partial class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Host.UseSerilog((context, _, log) =>
            log.ReadFrom.Configuration(context.Configuration).WriteTo.Console());

        var startup = new Startup(builder.Configuration);
        startup.ConfigureServices(builder.Services);

        var app = builder.Build();
        startup.Configure(app);

        app.Run();
    }
}
