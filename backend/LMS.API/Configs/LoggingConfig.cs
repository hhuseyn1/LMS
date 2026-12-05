using Elastic.Ingest.Elasticsearch.DataStreams;
using Elastic.Serilog.Sinks;
using LMS.Infrastructure.Settings;
using Serilog;

namespace LMS.API.Configs;

public static class LoggingConfig
{
    public static WebApplicationBuilder AddSerilogLogging(this WebApplicationBuilder builder)
    {
        var appSettings = builder.Configuration.GetSection(nameof(ApiSettings)).Get<ApiSettings>();

        var logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
            .MinimumLevel.Override("System", Serilog.Events.LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.Console();

        // Elasticsearch is optional: without an address, logs go to the console only.
        if (!string.IsNullOrWhiteSpace(appSettings?.ElasticsearchBaseAddress))
            logger.WriteTo.Elasticsearch([new Uri(appSettings.ElasticsearchBaseAddress)],
                options => options.DataStream = new DataStreamName("logs", builder.Environment.ApplicationName,
                    builder.Environment.EnvironmentName));

        Log.Logger = logger.CreateLogger();

        builder.Services.AddSerilog();

        return builder;
    }
}
