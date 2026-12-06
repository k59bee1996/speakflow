using System.Text.Json;
using Speakflow.Api.Content;

namespace Speakflow.Tests;

[TestClass]
public sealed class ContentHashTests
{
    [TestMethod]
    public void FormattingPropertyOrderEscapesAndIntegerSpellingsNormalizeRecursively()
    {
        const string first = """{"number":1,"talk":[1,12],"title":"Café","x":{"b":2,"a":"\u0078"}}""";
        const string second = """{ "x": {"a":"x","b": 20e-1}, "title":"Caf\u00e9", "talk":[1.0,1.2e1], "number":0.10e1 }""";
        using var original = JsonDocument.Parse(first);
        using var reordered = JsonDocument.Parse(second);
        var canonical = CanonicalContentJson.Create(original.RootElement);

        Assert.AreEqual(canonical, CanonicalContentJson.Create(reordered.RootElement));
        StringAssert.Matches(canonical.Hash, new System.Text.RegularExpressions.Regex("^[0-9A-F]{64}$"));
        Assert.AreEqual(first, original.RootElement.GetRawText());
        Assert.AreEqual(second, reordered.RootElement.GetRawText());
        using var parsed = JsonDocument.Parse(canonical.Json);
        Assert.AreEqual("1", parsed.RootElement.GetProperty("number").GetRawText());
        Assert.AreEqual("[1,12]", parsed.RootElement.GetProperty("talk").GetRawText());
    }

    [TestMethod]
    [DataRow("""{"text":" x","values":[1,2]}""")]
    [DataRow("""{"text":"y","values":[1,2]}""")]
    [DataRow("""{"text":"x","values":[2,1]}""")]
    public void TextAndArrayOrderAffectHash(string changed)
    {
        using var original = JsonDocument.Parse("""{"text":"x","values":[1,2]}""");
        using var edited = JsonDocument.Parse(changed);
        Assert.AreNotEqual(CanonicalContentJson.Create(original.RootElement).Hash,
            CanonicalContentJson.Create(edited.RootElement).Hash);
    }
}
