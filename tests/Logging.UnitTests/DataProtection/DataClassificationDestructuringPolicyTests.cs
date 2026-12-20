using Genocs.Common.DataProtection;
using Genocs.Logging.Configurations;
using Genocs.Logging.DataProtection;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Xunit;

namespace Genocs.Logging.UnitTests.DataProtection;

public class DataClassificationDestructuringPolicyTests
{
    [Fact]
    public void Destructure_SkipsMasksAndHashesClassifiedProperties()
    {
        CollectingSink sink = new();
        using Logger logger = CreateLogger(sink, new DataProtectionOptions());

        logger.Information("Customer {@Customer}", new CustomerLogModel());

        string rendered = sink.Events.Single().RenderMessage();
        Assert.Contains("[SKIPPED]", rendered, StringComparison.Ordinal);
        Assert.Contains("************1111", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("ada@example.com", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("4111111111111111", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("secret-token", rendered, StringComparison.Ordinal);
        Assert.Contains("Ada", rendered, StringComparison.Ordinal);
    }

    [Fact]
    public void Destructure_RedactsNestedClassifiedProperties()
    {
        CollectingSink sink = new();
        using Logger logger = CreateLogger(sink, new DataProtectionOptions());

        logger.Information("Order {@Order}", new OrderLogModel { Customer = new CustomerLogModel() });

        string rendered = sink.Events.Single().RenderMessage();
        Assert.Contains("[SKIPPED]", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("ada@example.com", rendered, StringComparison.Ordinal);
    }

    [Fact]
    public void Destructure_LeavesValuesUnchanged_WhenDisabled()
    {
        CollectingSink sink = new();
        using Logger logger = CreateLogger(sink, new DataProtectionOptions { Enabled = false });

        logger.Information("Customer {@Customer}", new CustomerLogModel());

        string rendered = sink.Events.Single().RenderMessage();
        Assert.Contains("ada@example.com", rendered, StringComparison.Ordinal);
        Assert.Contains("4111111111111111", rendered, StringComparison.Ordinal);
    }

    [Fact]
    public void JsonPayloadRedactor_SkipsAndMasksConfiguredPropertyNames()
    {
        string redacted = JsonPayloadRedactor.Redact(
            """{"email":"ada@example.com","cardNumber":"4111111111111111","displayName":"Ada"}""",
            DataProtectionRedactor.Normalize(new DataProtectionOptions()));

        Assert.Contains("[SKIPPED]", redacted, StringComparison.Ordinal);
        Assert.Contains("************1111", redacted, StringComparison.Ordinal);
        Assert.Contains("Ada", redacted, StringComparison.Ordinal);
        Assert.DoesNotContain("ada@example.com", redacted, StringComparison.Ordinal);
        Assert.DoesNotContain("4111111111111111", redacted, StringComparison.Ordinal);
    }

    [Fact]
    public void RedactObject_RedactsClassifiedMembersForTemplateFormatting()
    {
        object redacted = DataProtectionRedactor.RedactObject(new CustomerLogModel(), DataProtectionRedactor.Normalize(new DataProtectionOptions()));
        var values = Assert.IsType<Dictionary<string, object?>>(redacted);

        Assert.Equal("[SKIPPED]", values["Email"]);
        Assert.Equal("************1111", values["CardNumber"]);
        Assert.Equal("Ada", values["DisplayName"]);
        Assert.NotEqual("secret-token", values["Token"]);
    }

    private static Logger CreateLogger(CollectingSink sink, DataProtectionOptions options)
    {
        var configuration = new LoggerConfiguration();
        DataProtectionOptions normalized = DataProtectionRedactor.Normalize(options);
        if (normalized.Enabled)
        {
            configuration.Destructure.With(new DataClassificationDestructuringPolicy(normalized));
        }

        return configuration.WriteTo.Sink(sink).CreateLogger();
    }

    private sealed class CustomerLogModel
    {
        [DataClassification(DataClassification.Pii, Regulations = [Regulations.Gdpr], Sensitivity = "high")]
        public string Email { get; set; } = "ada@example.com";

        [DataClassification(DataClassification.Pci, Regulations = [Regulations.PciDss], Handling = "mask-last4")]
        public string CardNumber { get; set; } = "4111111111111111";

        [DataClassification(DataClassification.Internal, Handling = "hash")]
        public string Token { get; set; } = "secret-token";

        public string DisplayName { get; set; } = "Ada";
    }

    private sealed class OrderLogModel
    {
        public CustomerLogModel Customer { get; set; } = new();
    }

    private sealed class CollectingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = [];

        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }
}
