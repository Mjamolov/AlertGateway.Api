using System.Diagnostics;
using System.Net;
using System.Net.Security;
using System.Security.Authentication;
using AlertGateway.Api.v1.Data;
using AlertGateway.Api.v1.Endpoints;
using AlertGateway.Api.v1.Extensions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting.WindowsServices;
using Serilog;

Directory.SetCurrentDirectory(AppContext.BaseDirectory);
Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "logs"));

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

builder.Host.UseSerilog((context, config) =>
{
    config.ReadFrom.Configuration(context.Configuration);
});

if (OperatingSystem.IsWindows())
{
    builder.Host.UseWindowsService(o => o.ServiceName = "AlertGateway.Api.v1");
    // ВАЖНО: требует предварительного создания EventLog Source или может ронять старт
    // New-EventLog -LogName Application -Source "AlertGateway.Api.v1"
    builder.Logging.AddEventLog(o => o.SourceName = "AlertGateway.Api.v1");
}

if (!builder.Environment.IsDevelopment())
{
    builder.WebHost.UseKestrel()
                   .ConfigureKestrel(o =>
                   {
                       o.Listen(IPAddress.Any, 5562);
                   });
}

builder.Services.AddDbContext<AlertsDb>(opt =>
{
    opt.UseSqlServer(builder.Configuration.GetConnectionString("AlertsDb")!);
    if (builder.Environment.IsDevelopment())
    {
        opt.EnableDetailedErrors();
        opt.EnableSensitiveDataLogging();
    }
});

builder.Services.AddAlertGatewayServices(builder.Configuration);

var app = builder.Build();

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

app.UseSerilogRequestLogging();

app.UseExceptionHandler(errApp =>
{
    errApp.Run(async ctx =>
    {
        var feat = ctx.Features.Get<IExceptionHandlerPathFeature>();
        var ex = feat?.Error;
        var requestId = Activity.Current?.Id ?? ctx.TraceIdentifier;

        var logger = ctx.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Unhandled");

        logger.LogError(ex, "Unhandled error on {Path}. RequestId={RequestId}", feat?.Path, requestId);

        ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;
        ctx.Response.ContentType = "application/json";
        await ctx.Response.WriteAsJsonAsync(new { error = "internal_error", requestId });
    });
});

app.MapGet("/healthz", () => Results.Ok(new { status = "ok", timestamp = DateTimeOffset.UtcNow }))
    .Produces(StatusCodes.Status200OK)
    .WithTags("Health")
    .WithName("HealthCheck");

app.MapProjectEndpoints();
app.MapEventEndpoints();

app.Run();
