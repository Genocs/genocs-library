using Genocs.Common.Configurations;
using Genocs.Core.Builders;
using Genocs.Logging.Configurations;
using Genocs.Logging.DataProtection;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Core;
using Serilog.Enrichers.Span;
using Serilog.Events;
using Serilog.Exceptions;
using Serilog.Filters;
using Serilog.Formatting.Compact;
using Serilog.Sinks.Elasticsearch;
using Serilog.Sinks.Grafana.Loki;

namespace Genocs.Logging;

public static class Extensions
{
    internal static LoggingLevelSwitch LoggingLevelSwitch = new();

    public static IHostBuilder UseLogging(
                                          this IHostBuilder hostBuilder,
                                          Action<HostBuilderContext, LoggerConfiguration>? configure = null,
                                          string loggerSectionName = LoggerOptions.Position,
                                          string appSectionName = AppOptions.Position)
    {
        if (string.IsNullOrWhiteSpace(loggerSectionName))
        {
            loggerSectionName = LoggerOptions.Position;
        }

        if (string.IsNullOrWhiteSpace(appSectionName))
        {
            appSectionName = AppOptions.Position;
        }

        return hostBuilder
            .ConfigureServices((context, services) =>
            {
                services.AddSingleton<ILoggingService, LoggingService>();
                services.TryAddSingleton(context.Configuration.GetOptions<LoggerOptions>(loggerSectionName) ?? new LoggerOptions());
            })
            .UseSerilog((context, loggerConfiguration) =>
                {
                    if (string.IsNullOrWhiteSpace(loggerSectionName))
                    {
                        loggerSectionName = LoggerOptions.Position;
                    }

                    if (string.IsNullOrWhiteSpace(appSectionName))
                    {
                        appSectionName = AppOptions.Position;
                    }

                    var loggerOptions = context.Configuration.GetOptions<LoggerOptions>(loggerSectionName);
                    var appOptions = context.Configuration.GetOptions<AppOptions>(appSectionName);

                    MapOptions(loggerOptions, appOptions, loggerConfiguration, context.HostingEnvironment.EnvironmentName);
                    configure?.Invoke(context, loggerConfiguration);
                });
    }

    public static IEndpointConventionBuilder MapLogLevelHandler(this IEndpointRouteBuilder builder, string endpointRoute = "/logging/level")
        => builder.MapPost(endpointRoute, LevelSwitch);

    private static void MapOptions(
                                   LoggerOptions loggerOptions,
                                   AppOptions appOptions,
                                   LoggerConfiguration loggerConfiguration,
                                   string environmentName)
    {
        if (!loggerOptions.Enabled)
        {
            return;
        }

        LoggingLevelSwitch.MinimumLevel = GetLogEventLevel(loggerOptions.Level);

        DataProtectionOptions dataProtection = DataProtectionRedactor.Normalize(loggerOptions.DataProtection);
        if (dataProtection.Enabled)
        {
            loggerConfiguration.Destructure.With(new DataClassificationDestructuringPolicy(dataProtection));
        }

        loggerConfiguration.Enrich.FromLogContext()
            .MinimumLevel.ControlledBy(LoggingLevelSwitch)
            .Enrich.WithProperty("Environment", environmentName)
            .Enrich.WithProperty("Application", appOptions.Service)
            .Enrich.WithProperty("Instance", appOptions.Instance)
            .Enrich.WithProperty("Version", appOptions.Version)
            .Enrich.WithExceptionDetails()
            .Enrich.WithMachineName()
            .Enrich.WithProcessId()
            .Enrich.WithThreadId()
            .Enrich.WithSpan();

        foreach (var (key, value) in loggerOptions.Tags ?? new Dictionary<string, object>())
        {
            loggerConfiguration.Enrich.WithProperty(key, value);
        }

        foreach (var (key, value) in loggerOptions.MinimumLevelOverrides ?? new Dictionary<string, string>())
        {
            var logLevel = GetLogEventLevel(value);
            loggerConfiguration.MinimumLevel.Override(key, logLevel);
        }

        loggerOptions.ExcludePaths?.ToList().ForEach(p => loggerConfiguration.Filter
            .ByExcluding(Matching.WithProperty<string>("RequestPath", n => n.EndsWith(p))));

        loggerOptions.ExcludeProperties?.ToList().ForEach(p => loggerConfiguration.Filter
            .ByExcluding(Matching.WithProperty(p)));

        Configure(loggerConfiguration, loggerOptions);
    }

    private static void Configure(LoggerConfiguration loggerConfiguration, LoggerOptions options)
    {
        var consoleOptions = options.Console ?? new ConsoleOptions();
        var fileOptions = options.File ?? new LocalFileOptions();
        var elkOptions = options.Elk ?? new ElkOptions();
        var seqOptions = options.Seq ?? new SeqOptions();
        var lokiOptions = options.Loki ?? new LokiOptions();
        var azureOptions = options.Azure ?? new AzureOptions();

        // OpenTelemetry setup
        if (!string.IsNullOrWhiteSpace(options.OtlpEndpoint))
        {
            loggerConfiguration.WriteTo.OpenTelemetry(wt =>
            {
                wt.Endpoint = options.OtlpEndpoint;
            });
        }

        // console
        if (consoleOptions.Enabled)
        {
            if (consoleOptions.EnableStructured)
            {
                loggerConfiguration.WriteTo.Console(new RenderedCompactJsonFormatter());
            }
            else
            {
                loggerConfiguration.WriteTo.Async(wt => wt.Console());
            }
        }

        // local file system
        if (fileOptions.Enabled)
        {
            string path = string.IsNullOrWhiteSpace(fileOptions.Path) ? "logs/logs.txt" : fileOptions.Path;
            if (!Enum.TryParse<RollingInterval>(fileOptions.Interval, true, out var interval))
            {
                interval = RollingInterval.Day;
            }

            loggerConfiguration.WriteTo.File(path, rollingInterval: interval);
        }

        // elastic search
        if (elkOptions.Enabled && !string.IsNullOrWhiteSpace(elkOptions.Url))
        {
            loggerConfiguration.WriteTo.Elasticsearch(new ElasticsearchSinkOptions(new Uri(elkOptions.Url))
            {
                AutoRegisterTemplate = true,
                AutoRegisterTemplateVersion = AutoRegisterTemplateVersion.ESv6,
                IndexFormat = string.IsNullOrWhiteSpace(elkOptions.IndexFormat)
                    ? "logstash-{0:yyyy.MM.dd}"
                    : elkOptions.IndexFormat,
                ModifyConnectionSettings = connectionConfiguration =>
                    elkOptions.BasicAuthEnabled
                        ? connectionConfiguration.BasicAuthentication(elkOptions.Username, elkOptions.Password)
                        : connectionConfiguration
            }).MinimumLevel.ControlledBy(LoggingLevelSwitch);
        }

        // seq
        if (seqOptions.Enabled && !string.IsNullOrWhiteSpace(seqOptions.Url))
        {
            loggerConfiguration.WriteTo.Seq(seqOptions.Url, apiKey: seqOptions.ApiKey);
        }

        // loki
        if (lokiOptions.Enabled && !string.IsNullOrWhiteSpace(lokiOptions.Url))
        {
            if (lokiOptions.LokiUsername is not null && lokiOptions.LokiPassword is not null)
            {
                var auth = new LokiCredentials
                {
                    Login = lokiOptions.LokiUsername,
                    Password = lokiOptions.LokiPassword
                };

                loggerConfiguration.WriteTo.GrafanaLoki(
                    uri: lokiOptions.Url,
                    credentials: auth,
                    batchSizeLimit: lokiOptions.BatchPostingLimit,
                    queueLimit: lokiOptions.QueueLimit,
                    period: lokiOptions.Period).MinimumLevel.ControlledBy(LoggingLevelSwitch);
            }
            else
            {
                loggerConfiguration.WriteTo.GrafanaLoki(
                    uri: lokiOptions.Url,
                    batchSizeLimit: lokiOptions.BatchPostingLimit,
                    queueLimit: lokiOptions.QueueLimit,
                    period: lokiOptions.Period).MinimumLevel.ControlledBy(LoggingLevelSwitch);
            }
        }

        // Azure application insights
        if (azureOptions.Enabled && !string.IsNullOrWhiteSpace(azureOptions.ConnectionString))
        {
            var telemetryConfiguration = TelemetryConfiguration.CreateDefault();
            telemetryConfiguration.ConnectionString = azureOptions.ConnectionString;

            loggerConfiguration.WriteTo.ApplicationInsights(
                telemetryConfiguration,
                TelemetryConverter.Traces);
        }
    }

    internal static LogEventLevel GetLogEventLevel(string? level)
        => Enum.TryParse<LogEventLevel>(level, true, out var logLevel)
            ? logLevel
            : LogEventLevel.Information;

    /// <summary>
    /// Registers CorrelationContextLoggingMiddleware and binds logger options used by payload capture.
    /// Call UseCorrelationContextLogging() to activate it in the HTTP pipeline.
    /// </summary>
    /// <param name="builder">The Genocs builder.</param>
    /// <returns>The Genocs builder.</returns>
    public static IGenocsBuilder AddCorrelationContextLogging(this IGenocsBuilder builder)
    {
        var loggerOptions = builder.GetOptions<LoggerOptions>(LoggerOptions.Position);
        builder.Services.TryAddSingleton(loggerOptions);
        builder.Services.AddTransient<CorrelationContextLoggingMiddleware>();

        return builder;
    }

    /// <summary>
    /// Adds CorrelationContextLoggingMiddleware to the HTTP request pipeline.
    /// Requires AddCorrelationContextLogging() to be called during service registration.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <returns>The application builder.</returns>
    public static IApplicationBuilder UseCorrelationContextLogging(this IApplicationBuilder app)
    {
        app.UseMiddleware<CorrelationContextLoggingMiddleware>();
        return app;
    }

    private static async Task LevelSwitch(HttpContext context, CancellationToken cancellationToken = default)
    {
        var service = context.RequestServices.GetService<ILoggingService>();
        if (service is null)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync("""{"error":"ILoggingService is not registered. Add UseLogging() to your Program.cs."}""", cancellationToken);
            return;
        }

        string level = context.Request.Query["level"].ToString();

        string validLevels = string.Join(", ", Enum.GetNames<LogEventLevel>());

        if (string.IsNullOrWhiteSpace(level))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync($"{{\"error\":\"Missing 'level' query parameter. Valid values: {validLevels}.\"}}", cancellationToken);
            return;
        }

        if (!Enum.TryParse<LogEventLevel>(level, ignoreCase: true, out var logLevel))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync($"{{\"error\":\"Invalid log level '{level}'. Valid values: {validLevels}.\"}}", cancellationToken);
            return;
        }

        service.SetLoggingLevel(level);
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync($"{{\"level\":\"{logLevel}\"}}", cancellationToken);
    }
}