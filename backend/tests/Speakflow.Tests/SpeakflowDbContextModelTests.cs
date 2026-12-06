using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Speakflow.Data;
using Speakflow.Data.Entities;

namespace Speakflow.Tests;

[TestClass]
public sealed class SpeakflowDbContextModelTests
{
    [TestMethod]
    public void EveryUserDataTableHasRequiredUserForeignKeyAndUserFirstIndex()
    {
        var options = new DbContextOptionsBuilder<SpeakflowDbContext>()
            .UseSqlServer()
            .Options;
        using var context = new SpeakflowDbContext(options);

        AssertUserOwnedEntity<Profile>(context);
        AssertUserOwnedEntity<Card>(context);
        AssertUserOwnedEntity<Review>(context);
        AssertUserOwnedEntity<Note>(context);
        AssertUserOwnedEntity<AiRequestLog>(context);
        AssertUserOwnedEntity<UserSession>(context);
        AssertUserOwnedEntity<UserFact>(context);
        Assert.IsNull(context.Model.FindEntityType(typeof(Stage))!.FindProperty("UserId"));
        Assert.IsNull(context.Model.FindEntityType(typeof(Lesson))!.FindProperty("UserId"));

        var fact = context.Model.FindEntityType(typeof(UserFact))!;
        CollectionAssert.AreEqual(new[] { "UserId", "Key" }, fact.FindPrimaryKey()!.Properties.Select(property => property.Name).ToArray());
    }

    [TestMethod]
    public void CardsAllowMultipleUserCreatedRowsWithoutASeedKey()
    {
        var options = new DbContextOptionsBuilder<SpeakflowDbContext>()
            .UseSqlServer()
            .Options;
        using var context = new SpeakflowDbContext(options);

        var seedKeyIndex = context.Model.FindEntityType(typeof(Card))!
            .GetIndexes()
            .Single(index => index.GetDatabaseName() == "UX_Cards_UserId_SeedKey");

        Assert.IsTrue(seedKeyIndex.IsUnique);
        Assert.AreEqual("[SeedKey] IS NOT NULL", seedKeyIndex.GetFilter());
    }

    [TestMethod]
    public void InitialMigrationCreatesIdentityAndV02DataTables()
    {
        var options = new DbContextOptionsBuilder<SpeakflowDbContext>()
            .UseSqlServer()
            .Options;
        using var context = new SpeakflowDbContext(options);

        var script = context.GetService<IMigrator>().GenerateScript();

        StringAssert.Contains(script, "CREATE TABLE [AspNetUsers]");
        StringAssert.Contains(script, "CREATE TABLE [Profiles]");
        StringAssert.Contains(script, "CREATE TABLE [Cards]");
        StringAssert.Contains(script, "CREATE TABLE [Reviews]");
        StringAssert.Contains(script, "CREATE TABLE [Notes]");
        StringAssert.Contains(script, "CREATE TABLE [AiRequests]");
        StringAssert.Contains(script, "CREATE TABLE [Lessons]");
        StringAssert.Contains(script, "CREATE TABLE [Stages]");
        StringAssert.Contains(script, "CREATE TABLE [UserFacts]");
        StringAssert.Contains(script, "CREATE UNIQUE INDEX [UX_Cards_UserId_SourceKey]");
        StringAssert.Contains(script, "WHERE [SourceKey] IS NOT NULL");
        StringAssert.Contains(script, "char(64)");
        StringAssert.Contains(script, "Latin1_General_100_BIN2");
        StringAssert.Contains(script, "ISJSON([ContentJson])");
        Assert.IsFalse(context.Database.HasPendingModelChanges());
        Assert.IsFalse(script.Contains("CREATE TABLE [Sessions]", StringComparison.Ordinal));
    }

    [TestMethod]
    public void SqlServerTracksCaseDistinctFactKeysForTheSameUser()
    {
        var options = new DbContextOptionsBuilder<SpeakflowDbContext>().UseSqlServer().Options;
        using var context = new SpeakflowDbContext(options);
        var userId = Guid.NewGuid();
        var lower = new UserFact { UserId = userId, Key = "company", Value = "lower" };
        var upper = new UserFact { UserId = userId, Key = "Company", Value = "upper" };

        context.UserFacts.AddRange(lower, upper);

        Assert.AreSame(lower, context.UserFacts.Find(userId, "company"));
        Assert.AreSame(upper, context.UserFacts.Find(userId, "Company"));
        Assert.AreEqual(2, context.ChangeTracker.Entries<UserFact>().Count());
    }

    [TestMethod]
    public void SqlServerTracksCaseOnlyChangesToCardSourceKeys()
    {
        var options = new DbContextOptionsBuilder<SpeakflowDbContext>().UseSqlServer().Options;
        using var context = new SpeakflowDbContext(options);
        var card = new Card { Id = Guid.NewGuid(), UserId = Guid.NewGuid(), SourceKey = "key" };
        var entry = context.Cards.Attach(card);

        card.SourceKey = "Key";
        context.ChangeTracker.DetectChanges();

        var sourceKey = entry.Property(card => card.SourceKey);
        Assert.IsTrue(sourceKey.IsModified);
        Assert.AreEqual("key", sourceKey.OriginalValue);
        Assert.AreEqual("Key", sourceKey.CurrentValue);
    }

    private static void AssertUserOwnedEntity<TEntity>(SpeakflowDbContext context)
    {
        var entity = context.Model.FindEntityType(typeof(TEntity));
        Assert.IsNotNull(entity, $"{typeof(TEntity).Name} is missing from the EF model.");

        var userId = entity.FindProperty(nameof(Profile.UserId));
        Assert.IsNotNull(userId, $"{typeof(TEntity).Name} has no UserId property.");
        Assert.IsFalse(userId.IsNullable, $"{typeof(TEntity).Name}.UserId must be required.");
        Assert.IsTrue(
            entity.GetForeignKeys().Any(foreignKey =>
                foreignKey.Properties.Contains(userId) &&
                foreignKey.PrincipalEntityType.ClrType == typeof(ApplicationUser)),
            $"{typeof(TEntity).Name}.UserId must reference ApplicationUser.");
        Assert.IsTrue(
            entity.GetIndexes().Any(index => index.Properties.FirstOrDefault()?.Name == nameof(Profile.UserId))
                || entity.FindPrimaryKey()?.Properties.FirstOrDefault()?.Name == nameof(Profile.UserId),
            $"{typeof(TEntity).Name} needs an index beginning with UserId.");
    }
}
