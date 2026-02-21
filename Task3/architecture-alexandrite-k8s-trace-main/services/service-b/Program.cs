using System.Diagnostics;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddSource("ServiceB.Orders")
        .AddAspNetCoreInstrumentation(options => { options.RecordException = true; })
        .AddHttpClientInstrumentation()
        .AddOtlpExporter(otlpOptions => { otlpOptions.Endpoint = new Uri("http://simplest-collector:4317"); }));

var app = builder.Build();


app.MapGet("/{orderId}", (Guid orderId) =>
{
    using var activity = MyMonitoring.Source.StartActivity("ServiceB.OrderGet");
    activity?.SetTag("order.id", orderId);
    Thread.Sleep(500);
    activity?.SetStatus(ActivityStatusCode.Ok, $"{orderId} extracted OK");
    return new { Result = $"Order Id='{orderId}'" };
});

app.Run();

public static class MyMonitoring
{
    public static readonly ActivitySource Source = new("ServiceB.Orders");
}