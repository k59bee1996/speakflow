using System.Text.Json.Nodes;
using Speakflow.Api.Features;

namespace Speakflow.Tests;

[TestClass]
public sealed class LessonPersonalizerTests
{
    [TestMethod]
    public void ReplacesOnlyAllowedValuesOnceInAFreshTree()
    {
        var lesson = JsonNode.Parse("""
            {
                "{{company}}": "{{company}} {{company}}",
                "nested": [{"phase": "{{role}} {{years}} {{area}} {{previous}} {{project}} {{result}} {{goal}}"}, 9, true, null],
                "missing": "{{company}} {{unknown}} {{Company}} {{ company }} {{role}}"
            }
            """)!;
        var before = lesson.ToJsonString();
        var result = LessonPersonalizer.Personalize(lesson, new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["company"] = "A \"quoted\" <markup> {{role}}",
            ["role"] = "Engineer",
            ["years"] = "1",
            ["area"] = "Research",
            ["previous"] = "Teacher",
            ["project"] = "Prototype",
            ["result"] = "",
            ["unknown"] = "ignore this",
        });

        Assert.AreEqual("A \"quoted\" <markup> {{role}} A \"quoted\" <markup> {{role}}",
            result["{{company}}"]!.GetValue<string>());
        Assert.AreEqual("Engineer 1 Research Teacher Prototype  {{goal}}",
            result["nested"]![0]!["phase"]!.GetValue<string>());
        Assert.AreEqual(9, result["nested"]![1]!.GetValue<int>());
        Assert.IsTrue(result["nested"]![2]!.GetValue<bool>());
        Assert.IsNull(result["nested"]![3]);
        Assert.AreEqual("A \"quoted\" <markup> {{role}} {{unknown}} {{Company}} {{ company }} Engineer",
            result["missing"]!.GetValue<string>());
        Assert.AreEqual(before, lesson.ToJsonString());
        Assert.AreNotSame(lesson, result);
    }
}
