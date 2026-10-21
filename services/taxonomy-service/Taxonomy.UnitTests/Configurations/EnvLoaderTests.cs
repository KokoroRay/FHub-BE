using FluentAssertions;
using Taxonomy.API.Configurations;
using Xunit;

namespace Taxonomy.UnitTests.Configurations;

public class EnvLoaderTests : IDisposable
{
    private readonly string _envPath;

    public EnvLoaderTests()
    {
        _envPath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
    }

    public void Dispose()
    {
        if (File.Exists(_envPath))
        {
            try { File.Delete(_envPath); } catch { }
        }
    }

    [Fact]
    public void Load_ShouldParseCommentsQuotesAndVariables()
    {
        Environment.SetEnvironmentVariable("TEST_PRESET_ENV", "ExistingValue");

        var envContent = @"
# This is a comment
EMPTY_KEY=
   # Another comment
TEST_VAR_PLAIN=HelloWorld
TEST_VAR_DOUBLE=""DoubleQuotedValue""
TEST_VAR_SINGLE='SingleQuotedValue'
TEST_PRESET_ENV=ShouldNotOverwrite
INVALID_LINE_NO_EQUALS
=NoKeySeparator
";
        File.WriteAllText(_envPath, envContent);

        EnvLoader.Load();

        Environment.GetEnvironmentVariable("TEST_VAR_PLAIN").Should().Be("HelloWorld");
        Environment.GetEnvironmentVariable("TEST_VAR_DOUBLE").Should().Be("DoubleQuotedValue");
        Environment.GetEnvironmentVariable("TEST_VAR_SINGLE").Should().Be("SingleQuotedValue");
        Environment.GetEnvironmentVariable("TEST_PRESET_ENV").Should().Be("ExistingValue");
    }
}
