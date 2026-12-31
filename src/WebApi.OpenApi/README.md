# Genocs OpenApi

![Genocs Library Banner](https://raw.githubusercontent.com/Genocs/genocs-library/main/assets/genocs-library-banner.png)

Swagger/OpenAPI integration for documenting Genocs Web APIs. Supports `net10.0`, `net9.0`, and `net8.0`.

## Installation

```bash
dotnet add package Genocs.WebApi.OpenApi
```

## Getting Started

Use this package to register OpenAPI generation and expose Swagger UI/document endpoints in Web API hosts.

## Main Entry Points

- `AddOpenApiDocs`
- `UseOpenApiDocs`

## Fluent Builder Coverage

`IOpenApiOptionsBuilder` supports the complete `OpenApiOptions` surface, including:

- API metadata: name, title, version, description, route prefix
- contact metadata: name, email, and URL
- license metadata: name and URL
- terms of service URL/text
- server list via `WithServers(...)` or `AddServer(...)`
- security inclusion via `IncludeSecurity(...)`
- XML comment enrichment via `IncludeXmlComments(...)`, `IncludeReferencedAssemblyXmlComments(...)`, and `WithXmlCommentAssemblyPrefixes(...)`
- data classification extensions via `IncludeDataClassification(...)`


## XML Comments

`AddOpenApiDocs()` loads XML documentation from the host output directory.

- The entry assembly XML file is included when it exists.
- Referenced assembly XML files are included by default, including contracts, domain, and package assemblies such as `Genocs.Common`.
- Missing XML files are skipped, so Swagger generation continues without throwing.
- NuGet consumers receive MSBuild targets that copy referenced assembly XML files into build and publish output.

Referenced projects must generate XML documentation files. Keep those `.xml` files in the published output.

## Data classification

API authors can mark DTO properties with `Genocs.Common.DataProtection.DataClassificationAttribute`. When `openapi:includeDataClassification` is `true` (the default), the generated OpenAPI document adds machine-readable `x-` extensions on the property schema.

```csharp
public sealed class CustomerDto
{
    [DataClassification(DataClassification.Pii, Regulations = [Regulations.Gdpr], Sensitivity = "high")]
    public string Email { get; set; } = string.Empty;

    [DataClassification(DataClassification.Pci, Regulations = [Regulations.PciDss], Sensitivity = "critical", Handling = "mask-last4")]
    public string CardNumber { get; set; } = string.Empty;
}
```

```json
"cardNumber": {
  "type": "string",
  "x-data-classification": "pci",
  "x-regulations": ["pci-dss"],
  "x-sensitivity": "critical",
  "x-handling": "mask-last4"
}
```

| Extension | Values |
|---|---|
| `x-data-classification` | `public`, `internal`, `pii`, `special-category`, `pci` |
| `x-regulations` | `gdpr`, `pci-dss`, `ccpa` (extensible) |
| `x-sensitivity` | `low`, `high`, `critical` |
| `x-handling` | free text hint, e.g. `never-log`, `mask-last4`, `hash` |

Set `openapi:includeDataClassification` to `false` to omit these extensions.

This metadata informs clients and tooling. It is not a compliance control. PCI-DSS scope depends on how card data is actually handled; prefer tokenization.

Known limitations:

- Nested object and enum properties become `$ref` schemas, so annotate the leaf properties inside the nested type.
- Class-level classification is not supported.
- Query, route, and header parameters are not covered by the schema filter.
- XML comment enrichment via `IncludeXmlComments(...)`, `IncludeReferencedAssemblyXmlComments(...)`, and `WithXmlCommentAssemblyPrefixes(...)`

## XML Comments

`AddOpenApiDocs()` loads XML documentation from the host output directory.

- The entry assembly XML file is included when it exists.
- Referenced assembly XML files are included by default, including contracts, domain, and package assemblies such as `Genocs.Common`.
- Missing XML files are skipped, so Swagger generation continues without throwing.
- NuGet consumers receive MSBuild targets that copy referenced assembly XML files into build and publish output.

Referenced projects must generate XML documentation files. Keep those `.xml` files in the published output.

## Maintainer Validation

Use these commands to validate package-local quality gates:

```bash
dotnet build src/Genocs.WebApi.OpenApi/Genocs.WebApi.OpenApi.csproj -f net10.0 -c Debug --nologo -warnaserror -p:BuildProjectReferences=false
dotnet test src/tests/Genocs.WebApi.OpenApi.UnitTests/Genocs.WebApi.OpenApi.UnitTests.csproj -c Debug --nologo
make validate-webapi-openapi
```

## Support

- Documentation Portal: https://genocs-blog.netlify.app/
- Documentation: https://github.com/Genocs/genocs-library/tree/main/docs
- Repository: https://github.com/Genocs/genocs-library

## Release Notes

- CHANGELOG: https://github.com/Genocs/genocs-library/blob/main/CHANGELOG.md
- Releases: https://github.com/Genocs/genocs-library/releases