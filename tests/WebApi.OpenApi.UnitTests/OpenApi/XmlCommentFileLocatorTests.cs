using Genocs.WebApi.OpenApi;
using Xunit;

namespace Genocs.WebApi.OpenApi.UnitTests.OpenApi;

public sealed class XmlCommentFileLocatorTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "genocs-openapi-xml-" + Guid.NewGuid().ToString("N"));

    public XmlCommentFileLocatorTests()
    {
        Directory.CreateDirectory(_directory);
        CreateAssemblyPair("Orders.WebApi");
        CreateAssemblyPair("Orders.Contracts");
        CreateAssemblyPair("Genocs.Common");
        File.WriteAllText(Path.Combine(_directory, "orphan.xml"), "<doc />");
    }

    [Fact]
    public void Resolve_ReturnsEmpty_WhenXmlCommentsAreDisabled()
    {
        IReadOnlyList<string> files = XmlCommentFileLocator.Resolve(
            includeXmlComments: false,
            includeReferencedAssemblyXmlComments: true,
            xmlCommentAssemblyPrefixes: null,
            documentationDirectory: _directory,
            entryAssemblyName: "Orders.WebApi");

        Assert.Empty(files);
    }

    [Fact]
    public void Resolve_ReturnsOnlyEntryAssembly_WhenReferencedCommentsAreDisabled()
    {
        IReadOnlyList<string> files = XmlCommentFileLocator.Resolve(
            includeXmlComments: true,
            includeReferencedAssemblyXmlComments: false,
            xmlCommentAssemblyPrefixes: null,
            documentationDirectory: _directory,
            entryAssemblyName: "Orders.WebApi");

        Assert.Equal(["Orders.WebApi.xml"], files.Select(Path.GetFileName));
    }

    [Fact]
    public void Resolve_IncludesReferencedAssemblies_WhenEnabled()
    {
        IReadOnlyList<string> files = XmlCommentFileLocator.Resolve(
            includeXmlComments: true,
            includeReferencedAssemblyXmlComments: true,
            xmlCommentAssemblyPrefixes: null,
            documentationDirectory: _directory,
            entryAssemblyName: "Orders.WebApi");

        Assert.Equal(
            ["Genocs.Common.xml", "Orders.Contracts.xml", "Orders.WebApi.xml"],
            files.Select(Path.GetFileName));
    }

    [Fact]
    public void Resolve_AppliesAssemblyPrefixes_AndAlwaysKeepsEntryAssembly()
    {
        IReadOnlyList<string> files = XmlCommentFileLocator.Resolve(
            includeXmlComments: true,
            includeReferencedAssemblyXmlComments: true,
            xmlCommentAssemblyPrefixes: ["Genocs."],
            documentationDirectory: _directory,
            entryAssemblyName: "Orders.WebApi");

        Assert.Equal(
            ["Genocs.Common.xml", "Orders.WebApi.xml"],
            files.Select(Path.GetFileName));
    }

    [Fact]
    public void Resolve_SkipsXmlFiles_WithoutMatchingAssembly()
    {
        IReadOnlyList<string> files = XmlCommentFileLocator.Resolve(
            includeXmlComments: true,
            includeReferencedAssemblyXmlComments: true,
            xmlCommentAssemblyPrefixes: null,
            documentationDirectory: _directory,
            entryAssemblyName: "Orders.WebApi");

        Assert.DoesNotContain(files, path => Path.GetFileName(path) == "orphan.xml");
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private void CreateAssemblyPair(string assemblyName)
    {
        File.WriteAllText(Path.Combine(_directory, assemblyName + ".dll"), string.Empty);
        File.WriteAllText(Path.Combine(_directory, assemblyName + ".xml"), "<doc />");
    }
}
