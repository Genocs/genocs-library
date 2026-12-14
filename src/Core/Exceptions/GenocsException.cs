using System.Runtime.Serialization;

namespace Genocs.Core.Exceptions;

/// <summary>
/// Base exception type for those are thrown by Genocs system for Genocs specific exceptions.
/// </summary>
[Serializable]
public class GenocsException : Exception
{
    /// <summary>
    /// Creates a new <see cref="GenocsException"/> object.
    /// </summary>
    public GenocsException()
    {
    }

    /// <summary>
    /// Creates a new <see cref="GenocsException"/> object.
    /// </summary>
    /// <param name="message">Exception message.</param>
    public GenocsException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Creates a new <see cref="GenocsException"/> object.
    /// </summary>
    /// <param name="message">Exception message.</param>
    /// <param name="innerException">Inner exception.</param>
    public GenocsException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Recreates a <see cref="GenocsException"/> from serialized data.
    /// </summary>
    /// <param name="info">Serialized exception data.</param>
    /// <param name="context">Source and destination of the serialization stream.</param>
    [Obsolete("This API supports obsolete formatter-based serialization.", DiagnosticId = "SYSLIB0051")]
    protected GenocsException(SerializationInfo info, StreamingContext context)
        : base(info, context)
    {
    }

    /// <summary>
    /// Creates a new <see cref="GenocsException"/> object.
    /// </summary>
    /// <param name="message">Exception message.</param>
    public class InvalidConfigurationException(string message)
        : GenocsException(message);
}
