using Speakflow.Api.Features;

namespace Speakflow.Tests;

[TestClass]
public sealed class LessonProgressTests
{
    [TestMethod]
    public void EmptyCatalogIgnoresSavedLessonChecks()
    {
        var progress = new LessonProgress([], ["lesson-progress:1:0"]);
        var snapshot = progress.Snapshot();

        Assert.IsEmpty(snapshot.CompletedNumbers);
        Assert.AreEqual(0, snapshot.Total);
        Assert.IsNull(snapshot.NextNumber);
    }

    [TestMethod]
    public void ManualCompletionKeepsPartialPracticeAndOtherChecks()
    {
        var progress = new LessonProgress([2, 5], ["another-check", "lesson-progress:2:1"]);
        Assert.IsTrue(progress.Record(2, null));
        Assert.IsFalse(progress.Record(2, null));

        var restored = new LessonProgress([2, 5], progress.SavedChecks());
        Assert.IsTrue(restored.IsComplete(2));
        Assert.IsTrue(restored.CanPractice(2));
        Assert.AreEqual(5, restored.Snapshot().NextNumber);
        CollectionAssert.AreEqual(new[] { 1 }, restored.CompletedParts(2));
        CollectionAssert.Contains(restored.SavedChecks(), "another-check");
    }
}
