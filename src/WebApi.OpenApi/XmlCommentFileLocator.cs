namespace Genocs.WebApi.OpenApi;

/// <summary>
/// Locates XML documentation files that can enrich the generated OpenAPI document.
/// </summary>
internal static class XmlCommentFileLocator
{
    /// <summary>
    /// Resolves XML comment files from the application output directory.
    /// </summary>
    /// <param name="includeXmlComments">Whether XML comment enrichment is enabled.</param>
    /// <param name="includeReferencedAssemblyXmlComments">Whether comments from non-entry assemblies should be included.</param>
    /// <param name="xmlCommentAssemblyPrefixes">Optional assembly-name prefixes used to limit referenced XML files.</param>
    /// <param name="documentationDirectory">Directory that contains assemblies and XML documentation files.</param>
    /// <param name="entryAssemblyName">Entry assembly name used to identify the host XML file.</param>
    /// <returns>Absolute paths of XML comment files that have a matching assembly.</returns>
    public static IReadOnlyList<string> Resolve(
        bool includeXmlComments,
        bool includeReferencedAssemblyXmlComments,
        IEnumerable<string>? xmlCommentAssemblyPrefixes,
        string documentationDirectory,
        string? entryAssemblyName)
    {
        if (!includeXmlComments || string.IsNullOrWhiteSpace(documentationDirectory) || !Directory.Exists(documentationDirectory))
        {
            return [];
        }

        string[] prefixes = NormalizePrefixes(xmlCommentAssemblyPrefixes);
        var xmlFiles = new List<string>();

        foreach (string xmlFilePath in Directory.EnumerateFiles(documentationDirectory, "*.xml", SearchOption.TopDirectoryOnly))
        {
            string assemblyName = Path.GetFileNameWithoutExtension(xmlFilePath);
            if (string.IsNullOrWhiteSpace(assemblyName))
            {
                continue;
            }

            string assemblyPath = Path.Combine(documentationDirectory, assemblyName + ".dll");
            if (!File.Exists(assemblyPath))
            {
                continue;
            }

            bool isEntryAssembly = IsEntryAssembly(assemblyName, entryAssemblyName);
            if (!isEntryAssembly && !includeReferencedAssemblyXmlComments)
            {
                continue;
            }

            if (!isEntryAssembly && prefixes.Length > 0 && !MatchesPrefix(assemblyName, prefixes))
            {
                continue;
            }

            xmlFiles.Add(xmlFilePath);
        }

        xmlFiles.Sort(StringComparer.OrdinalIgnoreCase);
        return xmlFiles;
    }

    private static string[] NormalizePrefixes(IEnumerable<string>? xmlCommentAssemblyPrefixes)
    {
        if (xmlCommentAssemblyPrefixes is null)
        {
            return [];
        }

        return xmlCommentAssemblyPrefixes
            .Where(prefix => !string.IsNullOrWhiteSpace(prefix))
            .Select(prefix => prefix.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static bool IsEntryAssembly(string assemblyName, string? entryAssemblyName)
        => !string.IsNullOrWhiteSpace(entryAssemblyName)
           && string.Equals(assemblyName, entryAssemblyName, StringComparison.OrdinalIgnoreCase);

    private static bool MatchesPrefix(string assemblyName, string[] prefixes)
        => prefixes.Any(prefix => assemblyName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
}
