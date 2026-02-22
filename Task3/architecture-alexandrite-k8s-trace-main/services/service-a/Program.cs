using System.Diagnostics;
using OpenTelemetry.Trace;

internal class Program
{
    private static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddOpenTelemetry()
            .WithTracing(tracing => tracing
                .AddSource("ServiceA.Orders")
                .AddAspNetCoreInstrumentation(options => { options.RecordException = true; })
                .AddHttpClientInstrumentation()
                .AddOtlpExporter(otlpOptions => { otlpOptions.Endpoint = new Uri("http://simplest-collector:4317"); }));


        var app = builder.Build();


        app.MapGet("/", async () =>
            {
                // ReSharper disable once ExplicitCallerInfoArgument
               using var activity = MyMonitoring.Source.StartActivity("ServiceA.GetFromServiceB");
                try
                {
                    var orderId = Guid.NewGuid();
                    activity?.SetTag("order.id", orderId);
                    using var httpClient = new HttpClient();
                    var result = await httpClient.GetAsync($"http://service-b:8080/{orderId:N}");
                    return await result.Content.ReadFromJsonAsync(typeof(object));
                }
                catch (Exception ex)
                {
                    activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
                    throw;
                }
            }
        );

        app.Run();
    }
}

public static class MyMonitoring
{
    public static readonly ActivitySource Source = new("ServiceA.Orders");
}