using SystemOrder.SourceModel;
using Xunit;

namespace SystemOrder.SourceModel.Tests;

public sealed class SystemOrderSourceParserTests
{
    [Fact]
    public void ParseFromFile_CapturesNestedTypesDefaultsAndUnresolvedSymbols()
    {
        var parser = new SystemOrderSourceParser();
        var schema = parser.ParseFromFile(GetSystemOrderSourcePath());

        Assert.Equal("nEnums.SystemOrderGeneric", schema.Namespace);
        Assert.Contains(schema.Types, type => type.Name == "SystemOrder");
        Assert.Contains(schema.Types, type => type.Name == "SPDIF");
        Assert.Contains(schema.Types, type => type.Name == "CarModel");

        var systemOrder = schema.Types.Single(type => type.Name == "SystemOrder");
        var unresolvedAmpMember = systemOrder.Members.Single(member => member.Name == "ampHW");
        Assert.Equal("unresolved", unresolvedAmpMember.Type.Resolution);
        Assert.True(unresolvedAmpMember.IsObservablePropertyField);

        var nestedLocalMember = systemOrder.Members.Single(member => member.Name == "sPDIF");
        Assert.Equal("local", nestedLocalMember.Type.Resolution);
        Assert.Equal("new()", nestedLocalMember.DefaultValue);
    }

    [Fact]
    public void ParseFileToCanonicalJson_IsDeterministic()
    {
        var parser = new SystemOrderSourceParser();
        var sourcePath = GetSystemOrderSourcePath();

        var firstJson = parser.ParseFileToCanonicalJson(sourcePath);
        var secondJson = parser.ParseFileToCanonicalJson(sourcePath);

        Assert.Equal(firstJson, secondJson);
    }

    [Fact]
    public void ParseFileToCanonicalJson_MatchesExpectedSnapshot()
    {
        var parser = new SystemOrderSourceParser();
        var actualJson = parser.ParseFileToCanonicalJson(GetSystemOrderSourcePath());
        var expectedJson = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "system-order.expected.json"));

        Assert.Equal(NormalizeLineEndings(expectedJson), NormalizeLineEndings(actualJson));
    }

    private static string GetSystemOrderSourcePath()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, "Info", "SystemOrder.cs");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException("Could not locate Info\\SystemOrder.cs from test runtime directory.");
    }

    private static string NormalizeLineEndings(string value)
    {
        return value.Replace("\r\n", "\n");
    }
}
