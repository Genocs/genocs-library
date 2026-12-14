using Genocs.Core.Extensions;
using Xunit;

namespace Genocs.Core.UnitTests;

public class EncryptUnitTests
{
    [Fact]
    public void SHA256EncryptTest()
    {

        string str = "Hello World!".ToSHA256();

        Assert.Equal("7F83B1657FF1FC53B92DC18148A1D65DFC2D4B1FA3D677284ADDD200126D9069", str);
    }
}
