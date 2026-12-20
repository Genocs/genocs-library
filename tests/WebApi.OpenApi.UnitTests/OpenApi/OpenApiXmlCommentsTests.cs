using Genocs.Common.CQRS.Queries;
using Genocs.Core.Builders;
using Genocs.WebApi;
using Genocs.WebApi.OpenApi;
using Genocs.WebApi.OpenApi.Configurations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.Swagger;
using Xunit;

namespace Genocs.WebApi.OpenApi.UnitTests.OpenApi;

public class OpenApiXmlCommentsTests
{
    [Fact]
    public void GenerateDocument_DoesNotThrow_WhenXmlCommentsAreEnabled()
    {
        using var app = CreateApp(options => options
            .Enable(true)
            .IncludeXmlComments(true)
            .IncludeReferencedAssemblyXmlComments(true));

        Exception? exception = Record.Exception(() => GenerateDocument(app));

        Assert.Null(exception);
    }

    [Fact]
    public void SchemaGeneration_IncludesReferencedAssemblyXmlComments_ByDefault()
    {
        using var app = CreateApp(options => options.Enable(true));

        OpenApiDocument document = GenerateDocument(app, definitions =>
        {
            definitions.Add(CreatePagedResultEndpoint());
        });

        Assert.NotNull(document.Components);
        Assert.NotNull(document.Components.Schemas);

        IOpenApiSchema? schema = FindSchema(document, "PagedResult");
        Assert.NotNull(schema);
        Assert.Equal("The paged result.", schema.Description);
    }

    [Fact]
    public void SchemaGeneration_OmitsReferencedAssemblyXmlComments_WhenDisabled()
    {
        using var app = CreateApp(options => options
            .Enable(true)
            .IncludeReferencedAssemblyXmlComments(false));

        OpenApiDocument document = GenerateDocument(app, definitions =>
        {
            definitions.Add(CreatePagedResultEndpoint());
        });

        IOpenApiSchema? schema = FindSchema(document, "PagedResult");
        Assert.NotNull(schema);
        Assert.True(string.IsNullOrWhiteSpace(schema.Description));
    }

    [Fact]
    public void SchemaGeneration_OmitsXmlComments_WhenIncludeXmlCommentsIsDisabled()
    {
        using var app = CreateApp(options => options
            .Enable(true)
            .IncludeXmlComments(false));

        OpenApiDocument document = GenerateDocument(app, definitions =>
        {
            definitions.Add(CreatePagedResultEndpoint());
        });

        IOpenApiSchema? schema = FindSchema(document, "PagedResult");
        Assert.NotNull(schema);
        Assert.True(string.IsNullOrWhiteSpace(schema.Description));
    }

    private static WebApplication CreateApp(Func<IOpenApiOptionsBuilder, IOpenApiOptionsBuilder> configure)
    {
        var builder = WebApplication.CreateBuilder();

        _ = builder
            .AddGenocs()
            .AddWebApi()
            .AddOpenApiDocs(options => configure(options
                .ReDocEnable(false)
                .WithName("v1")
                .WithTitle("OpenApi Test API")
                .WithVersion("1.0.0")
                .WithDescription("OpenApi package tests")
                .WithRoutePrefix("swagger")));

        return builder.Build();
    }

    private static OpenApiDocument GenerateDocument(WebApplication app, Action<WebApiEndpointDefinitions>? configureDefinitions = null)
    {
        WebApiEndpointDefinitions definitions = app.Services.GetRequiredService<WebApiEndpointDefinitions>();
        configureDefinitions?.Invoke(definitions);

        ISwaggerProvider swaggerProvider = app.Services.GetRequiredService<ISwaggerProvider>();
        return swaggerProvider.GetSwagger("v1");
    }

    private static WebApiEndpointDefinition CreatePagedResultEndpoint()
        => new()
        {
            Method = HttpMethods.Get,
            Path = "orders/paged",
            Parameters = [],
            Responses =
            [
                new WebApiEndpointResponse
                {
                    StatusCode = StatusCodes.Status200OK,
                    Type = typeof(PagedResult<string>),
                    Example = PagedResult<string>.Empty
                }
            ]
        };

    private static IOpenApiSchema? FindSchema(OpenApiDocument document, string nameFragment)
    {
        if (document.Components?.Schemas is null)
        {
            return null;
        }

        foreach (KeyValuePair<string, IOpenApiSchema> schema in document.Components.Schemas)
        {
            if (schema.Key.Contains(nameFragment, StringComparison.OrdinalIgnoreCase))
            {
                return schema.Value;
            }
        }

        return null;
    }
}
