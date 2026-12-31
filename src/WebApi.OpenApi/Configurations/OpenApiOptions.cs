namespace Genocs.WebApi.OpenApi.Configurations;

///
/// <summary>
/// OpenAPI configuration settings.
/// </summary>
public class OpenApiOptions
{
    /// <summary>
    /// Default section name.
    /// </summary>
    public const string Position = "openapi";

    /// <summary>
    /// The flag to enable or disable Swagger.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// The flag to enable or disable ReDoc.
    /// </summary>
    public bool ReDocEnabled { get; set; }

    /// <summary>
    /// The name of the API.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// The title of the API. You can use this field to set the title by using markdown.
    /// </summary>
    public string? Title { get; set; }

    /// <summary>
    /// The version of the API.
    /// </summary>
    public string? Version { get; set; }

    /// <summary>
    /// The description of the API. You can use this field to set the description by using markdown.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// The route prefix of the API.
    /// </summary>
    public string? RoutePrefix { get; set; }

    /// <summary>
    /// How the Swagger UI and ReDoc spec URL is emitted.
    /// <c>absolute</c> (default) is a host-root path such as <c>/swagger/v1/swagger.json</c>.
    /// <c>relative</c> is <c>{name}/swagger.json</c>, which Swagger UI resolves against the current page.
    /// Use <c>relative</c> when the UI is served behind a path-stripping reverse proxy.
    /// </summary>
    public string DocumentPath { get; set; } = "absolute";

    /// <summary>
    /// When <c>true</c>, a valid <c>X-Forwarded-Prefix</c> header replaces the OpenAPI <c>servers</c> list
    /// for that request. When the header is missing or invalid, <see cref="Servers"/> is left unchanged.
    /// Default is <c>false</c>, which ignores the header. Callers must overwrite the header at a trusted proxy.
    /// </summary>
    public bool UseForwardedPrefix { get; set; }

    /// <summary>
    /// The contact name of the API.
    /// </summary>
    public string? ContactName { get; set; }

    /// <summary>
    /// The contact email of the API.
    /// </summary>
    public string? ContactEmail { get; set; }

    /// <summary>
    /// The contact URL of the API.
    /// </summary>
    public string? ContactUrl { get; set; }

    /// <summary>
    /// The license name of the API.
    /// </summary>
    public string? LicenseName { get; set; }

    /// <summary>
    /// The license URL of the API.
    /// </summary>
    public string? LicenseUrl { get; set; }

    /// <summary>
    /// The terms of service of the API. you can use this field to set the terms of service by using markdown or as url link.
    /// </summary>
    public string? TermsOfService { get; set; }

    /// <summary>
    /// The flag to include security. By using this flag, you can include the security information in the Swagger document.
    /// </summary>
    public bool IncludeSecurity { get; set; }

    /// <summary>
    /// When <c>true</c>, Swashbuckle enriches the OpenAPI document from XML documentation files.
    /// Default is <c>true</c>.
    /// </summary>
    public bool IncludeXmlComments { get; set; } = true;

    /// <summary>
    /// When <c>true</c>, XML comments from referenced assemblies are included in addition to the entry assembly.
    /// Default is <c>true</c>.
    /// </summary>
    public bool IncludeReferencedAssemblyXmlComments { get; set; } = true;

    /// <summary>
    /// Optional assembly-name prefixes used to limit referenced XML comment files.
    /// When empty, every referenced assembly with a matching XML file in the output directory is included.
    /// The entry assembly is always eligible when <see cref="IncludeXmlComments"/> is <c>true</c>.
    /// </summary>
    public List<string>? XmlCommentAssemblyPrefixes { get; set; }

    /// <summary>
    /// Emit <c>x-data-classification</c> extensions for annotated properties.
    /// Default is <c>true</c>.
    /// </summary>
    public bool IncludeDataClassification { get; set; } = true;
    /// When <c>true</c>, Swashbuckle enriches the OpenAPI document from XML documentation files.
    /// Default is <c>true</c>.
    /// </summary>
    public bool IncludeXmlComments { get; set; } = true;

    /// <summary>
    /// When <c>true</c>, XML comments from referenced assemblies are included in addition to the entry assembly.
    /// Default is <c>true</c>.
    /// </summary>
    public bool IncludeReferencedAssemblyXmlComments { get; set; } = true;

    /// <summary>
    /// Optional assembly-name prefixes used to limit referenced XML comment files.
    /// When empty, every referenced assembly with a matching XML file in the output directory is included.
    /// The entry assembly is always eligible when <see cref="IncludeXmlComments"/> is <c>true</c>.
    /// </summary>
    public List<string>? XmlCommentAssemblyPrefixes { get; set; }

    /// <summary>
    /// List of servers that support this API.
    /// </summary>
    public List<OpenApiServer>? Servers { get; set; }

    /// <summary>
    /// Internal class to represent the server information in the Swagger document.
    /// </summary>
    public class OpenApiServer
    {

        /// <summary>
        /// The URL of the server.
        /// </summary>
        public string? Url { get; set; }

        /// <summary>
        /// The description of the server.
        /// </summary>
        public string? Description { get; set; }
    }
}