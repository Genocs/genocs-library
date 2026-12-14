using Genocs.Core.Exceptions;
using System.Runtime.Serialization;

namespace Genocs.Core.Domain.Entities;

/// <summary>
/// This exception is thrown if an entity excepted to be found but not found.
/// </summary>
[Serializable]
public class EntityNotFoundException : GenocsException
{
    private static readonly Type UnknownEntityType = typeof(object);
    private static readonly object UnknownEntityId = "<unknown>";

    /// <summary>
    /// Type of the entity.
    /// </summary>
    public Type EntityType { get; private set; }

    /// <summary>
    /// Id of the Entity.
    /// </summary>
    public object Id { get; private set; }

    /// <summary>
    /// Creates a new <see cref="EntityNotFoundException"/> object.
    /// </summary>
    public EntityNotFoundException(Type entityType, object id)
        : this(entityType, id, null)
    {

    }

    /// <summary>
    /// Creates a new <see cref="EntityNotFoundException"/> object.
    /// </summary>
    public EntityNotFoundException(Type entityType, object id, Exception? innerException)
        : base(CreateMessage(entityType, id), innerException)
    {
        EntityType = entityType;
        Id = id ?? UnknownEntityId;
    }

    /// <summary>
    /// Recreates an <see cref="EntityNotFoundException"/> from serialized data.
    /// </summary>
    /// <param name="info">Serialized exception data.</param>
    /// <param name="context">Source and destination of the serialization stream.</param>
    [Obsolete("This API supports obsolete formatter-based serialization.", DiagnosticId = "SYSLIB0051")]
    protected EntityNotFoundException(SerializationInfo info, StreamingContext context)
        : base(info, context)
    {
        EntityType = (Type?)info.GetValue(nameof(EntityType), typeof(Type))
            ?? throw new SerializationException("The serialized entity type cannot be null.");
        Id = info.GetValue(nameof(Id), typeof(object)) ?? UnknownEntityId;
    }

    /// <summary>
    /// Creates a new <see cref="EntityNotFoundException"/> object.
    /// </summary>
    /// <param name="message">Exception message.</param>
    public EntityNotFoundException(string message)
        : base(message)
    {
        EntityType = UnknownEntityType;
        Id = UnknownEntityId;
    }

    /// <summary>
    /// Creates a new <see cref="EntityNotFoundException"/> object.
    /// </summary>
    /// <param name="message">Exception message.</param>
    /// <param name="innerException">Inner exception.</param>
    public EntityNotFoundException(string message, Exception? innerException)
        : base(message, innerException)
    {
        EntityType = UnknownEntityType;
        Id = UnknownEntityId;

    }

    /// <inheritdoc />
    [Obsolete("This API supports obsolete formatter-based serialization.", DiagnosticId = "SYSLIB0051")]
    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        ArgumentNullException.ThrowIfNull(info);

        base.GetObjectData(info, context);
        info.AddValue(nameof(EntityType), EntityType, typeof(Type));
        info.AddValue(nameof(Id), Id, typeof(object));
    }

    private static string CreateMessage(Type entityType, object? id)
    {
        ArgumentNullException.ThrowIfNull(entityType);

        return $"There is no such an entity. Entity type: {entityType.FullName}, id: {id}";
    }
}
