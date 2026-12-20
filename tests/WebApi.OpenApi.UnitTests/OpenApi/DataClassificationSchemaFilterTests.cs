using System.Text.Json;
using System.Text.Json.Nodes;
using Genocs.Common.DataProtection;
using Genocs.Core.Builders;
using Genocs.WebApi;
using Genocs.WebApi.OpenApi;
using Genocs.WebApi.OpenApi.Configurations;
using Genocs.WebApi.OpenApi.Filters;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.Swagger;
using Xunit;

namespace Genocs.WebApi.OpenApi.UnitTests.OpenApi;

public class DataClassificationSchemaFilterTests
{
    [Fact]
    public void SchemaGeneration_AddsClassificationExtensions_ForAnnotatedProperties()
    {
        using WebApplication app = CreateApp();

        OpenApiDocument document = GenerateDocument(app);
        IOpenApiSchema email = GetProperty(document, "email");
        IOpenApiSchema cardNumber = GetProperty(document, "cardNumber");
        IOpenApiSchema displayName = GetProperty(document, "displayName");

        Assert.Equal("pii", ReadString(email, DataClassificationSchemaFilter.ClassificationKey));
        Assert.Equal(["gdpr"], ReadStringArray(email, DataClassificationSchemaFilter.RegulationsKey) ?? []);
        Assert.Equal("high", ReadString(email, DataClassificationSchemaFilter.SensitivityKey));
        Assert.Null(ReadString(email, DataClassificationSchemaFilter.HandlingKey));

        Assert.Equal("pci", ReadString(cardNumber, DataClassificationSchemaFilter.ClassificationKey));
        Assert.Equal(["pci-dss"], ReadStringArray(cardNumber, DataClassificationSchemaFilter.RegulationsKey) ?? []);
        Assert.Equal("critical", ReadString(cardNumber, DataClassificationSchemaFilter.SensitivityKey));
        Assert.Equal("mask-last4", ReadString(cardNumber, DataClassificationSchemaFilter.HandlingKey));

        Assert.Null(ReadString(displayName, DataClassificationSchemaFilter.ClassificationKey));
        Assert.Null(ReadString(displayName, DataClassificationSchemaFilter.RegulationsKey));
        Assert.Null(ReadString(displayName, DataClassificationSchemaFilter.SensitivityKey));
        Assert.Null(ReadString(displayName, DataClassificationSchemaFilter.HandlingKey));
    }

    [Fact]
    public void SchemaGeneration_UsesMemberInfo_WhenJsonNamingPolicyIsSnakeCase()
    {
        using WebApplication app = CreateApp(configureServices: services =>
        {
            services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
            {
                options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
            });
            services.Configure<Microsoft.AspNetCore.Mvc.JsonOptions>(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
            });
        });

        OpenApiDocument document = GenerateDocument(app);
        IOpenApiSchema schema = GetSchema(document);
        Assert.NotNull(schema.Properties);

        Assert.True(
            schema.Properties.ContainsKey("card_number"),
            "Expected snake_case property names. Actual keys: " + string.Join(", ", schema.Properties.Keys));

        IOpenApiSchema cardNumber = schema.Properties["card_number"];
        Assert.Equal("pci", ReadString(cardNumber, DataClassificationSchemaFilter.ClassificationKey));
        Assert.Equal(["pci-dss"], ReadStringArray(cardNumber, DataClassificationSchemaFilter.RegulationsKey) ?? []);
        Assert.Equal("mask-last4", ReadString(cardNumber, DataClassificationSchemaFilter.HandlingKey));
    }

    [Fact]
    public void SchemaGeneration_OmitsClassificationExtensions_WhenDisabled()
    {
        using WebApplication app = CreateApp(includeDataClassification: false);

        OpenApiDocument document = GenerateDocument(app);
        IOpenApiSchema email = GetProperty(document, "email");

        Assert.Null(ReadString(email, DataClassificationSchemaFilter.ClassificationKey));
        Assert.Null(ReadString(email, DataClassificationSchemaFilter.RegulationsKey));
        Assert.Null(ReadString(email, DataClassificationSchemaFilter.SensitivityKey));
    }

    private static WebApplication CreateApp(
        bool includeDataClassification = true,
        Action<IServiceCollection>? configureServices = null)
    {
        var builder = WebApplication.CreateBuilder();
        configureServices?.Invoke(builder.Services);

        _ = builder
            .AddGenocs()
            .AddWebApi()
            .AddOpenApiDocs(options => options
                .Enable(true)
                .ReDocEnable(false)
                .WithName("v1")
                .WithTitle("OpenApi Test API")
                .WithVersion("1.0.0")
                .WithDescription("OpenApi package tests")
                .WithRoutePrefix("swagger")
                .IncludeDataClassification(includeDataClassification));

        return builder.Build();
    }

    private static OpenApiDocument GenerateDocument(WebApplication app)
    {
        WebApiEndpointDefinitions definitions = app.Services.GetRequiredService<WebApiEndpointDefinitions>();
        definitions.Add(new WebApiEndpointDefinition
        {
            Method = HttpMethods.Get,
            Path = "customers/current",
            Parameters = [],
            Responses =
            [
                new WebApiEndpointResponse
                {
                    StatusCode = StatusCodes.Status200OK,
                    Type = typeof(CustomerDto),
                    Example = new CustomerDto()
                }
            ]
        });

        ISwaggerProvider swaggerProvider = app.Services.GetRequiredService<ISwaggerProvider>();
        return swaggerProvider.GetSwagger("v1");
    }

    private static IOpenApiSchema GetSchema(OpenApiDocument document)
    {
        Assert.NotNull(document.Components);
        Assert.NotNull(document.Components.Schemas);
        Assert.True(document.Components.Schemas.TryGetValue(nameof(CustomerDto), out IOpenApiSchema? schema));
        Assert.NotNull(schema);
        return schema;
    }

    private static IOpenApiSchema GetProperty(OpenApiDocument document, string propertyName)
    {
        IOpenApiSchema schema = GetSchema(document);
        Assert.NotNull(schema.Properties);
        Assert.True(schema.Properties.TryGetValue(propertyName, out IOpenApiSchema? propertySchema));
        Assert.NotNull(propertySchema);
        return propertySchema;
    }

    private static string? ReadString(IOpenApiSchema schema, string key)
    {
        if (schema.Extensions is null || !schema.Extensions.TryGetValue(key, out IOpenApiExtension? extension))
        {
            return null;
        }

        return extension switch
        {
            JsonNodeExtension jsonNodeExtension => jsonNodeExtension.Node?.GetValue<string>(),
            _ => extension.ToString()
        };
    }

    private static string[]? ReadStringArray(IOpenApiSchema schema, string key)
    {
        if (schema.Extensions is null || !schema.Extensions.TryGetValue(key, out IOpenApiExtension? extension))
        {
            return null;
        }

        if (extension is JsonNodeExtension { Node: JsonArray array })
        {
            return array.Select(node => node?.GetValue<string>() ?? string.Empty).ToArray();
        }

        return null;
    }

    private sealed class CustomerDto
    {
        [DataClassification(DataClassification.Pii, Regulations = [Regulations.Gdpr], Sensitivity = "high")]
        public string Email { get; set; } = string.Empty;

        [DataClassification(DataClassification.Pci, Regulations = [Regulations.PciDss], Sensitivity = "critical", Handling = "mask-last4")]
        public string CardNumber { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;
    }
}