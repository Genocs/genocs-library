using System.Reflection;
using System.Runtime.Serialization;
using Genocs.Core.Domain.Entities;
using Xunit;

namespace Genocs.Core.UnitTests.Domain.Entities;

public class EntityNotFoundExceptionTests
{
    [Fact]
    public void TypeAndIdConstructor_SetsConsistentState()
    {
        var ex = new EntityNotFoundException(typeof(EntityNotFoundExceptionTests), 42);

        Assert.Equal(typeof(EntityNotFoundExceptionTests), ex.EntityType);
        Assert.Equal(42, ex.Id);
        Assert.Contains("EntityNotFoundExceptionTests", ex.Message);
        Assert.Contains("42", ex.Message);
    }

    [Fact]
    public void TypeAndNullIdConstructor_SetsFallbackId()
    {
        var ex = new EntityNotFoundException(typeof(EntityNotFoundExceptionTests), null);

        Assert.Equal(typeof(EntityNotFoundExceptionTests), ex.EntityType);
        Assert.NotNull(ex.Id);
    }

    [Fact]
    public void TypeAndIdWithInnerException_SetsConsistentState()
    {
        var inner = new InvalidOperationException("inner");

        var ex = new EntityNotFoundException(typeof(EntityNotFoundExceptionTests), "abc", inner);

        Assert.Equal(typeof(EntityNotFoundExceptionTests), ex.EntityType);
        Assert.Equal("abc", ex.Id);
        Assert.Same(inner, ex.InnerException);
    }

    [Fact]
    public void MessageConstructor_SetsFallbackState()
    {
        var ex = new EntityNotFoundException("custom message");

        Assert.Equal(typeof(object), ex.EntityType);
        Assert.Equal("<unknown>", ex.Id);
        Assert.Equal("custom message", ex.Message);
    }

    [Fact]
    public void MessageWithInnerConstructor_SetsFallbackState()
    {
        var inner = new Exception("boom");

        var ex = new EntityNotFoundException("custom message", inner);

        Assert.Equal(typeof(object), ex.EntityType);
        Assert.Equal("<unknown>", ex.Id);
        Assert.Equal("custom message", ex.Message);
        Assert.Same(inner, ex.InnerException);
    }

    [Fact]
    public void SerializationConstructor_RestoresAndValidatesEntityState()
    {
#pragma warning disable SYSLIB0050, SYSLIB0051
        var original = new EntityNotFoundException(typeof(EntityNotFoundExceptionTests), 42);
        var info = CreateSerializationInfo();
        original.GetObjectData(info, new StreamingContext());

        var restored = Deserialize(info);

        Assert.Equal(original.EntityType, restored.EntityType);
        Assert.Equal(original.Id, restored.Id);

        var invalidInfo = CreateSerializationInfo();
        invalidInfo.AddValue(nameof(EntityNotFoundException.EntityType), null, typeof(Type));
        invalidInfo.AddValue(nameof(EntityNotFoundException.Id), 42, typeof(object));

        var exception = Assert.Throws<TargetInvocationException>(() => Deserialize(invalidInfo));
        Assert.IsType<SerializationException>(exception.InnerException);
#pragma warning restore SYSLIB0050, SYSLIB0051
    }

#pragma warning disable SYSLIB0050
    private static SerializationInfo CreateSerializationInfo()
    {
        return new SerializationInfo(typeof(EntityNotFoundException), new FormatterConverter());
    }
#pragma warning restore SYSLIB0050

    private static EntityNotFoundException Deserialize(SerializationInfo info)
    {
        var constructor = typeof(EntityNotFoundException).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            types: [typeof(SerializationInfo), typeof(StreamingContext)],
            modifiers: null)
            ?? throw new InvalidOperationException("The serialization constructor was not found.");

        return (EntityNotFoundException)constructor.Invoke([info, new StreamingContext()]);
    }
}
