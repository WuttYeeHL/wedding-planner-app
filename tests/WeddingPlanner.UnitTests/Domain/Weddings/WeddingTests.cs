using AwesomeAssertions;
using WeddingPlanner.Domain.Weddings;

namespace WeddingPlanner.UnitTests.Domain.Weddings;

public class WeddingTests
{
    private static readonly Guid CreatorUserId = Guid.NewGuid();
    private static readonly DateTime UtcNow = new(2026, 12, 9, 10, 30, 0, DateTimeKind.Utc);
    private static readonly DateOnly WeddingDate = new(2027, 11, 20);

    [Fact]
    public void Create_sets_the_details()
    {
        var wedding = Wedding.Create("Alex & Sam", WeddingDate, 35_000m, CreatorUserId, UtcNow);

        wedding.Id.Should().NotBeEmpty();
        wedding.Name.Should().Be("Alex & Sam");
        wedding.WeddingDate.Should().Be(WeddingDate);
        wedding.TotalBudget.Should().Be(35_000m);
        wedding.CreatedAtUtc.Should().Be(UtcNow);
    }

    [Fact]
    public void Create_makes_the_creator_the_only_member_as_owner()
    {
        var wedding = Wedding.Create("Alex & Sam", WeddingDate, 35_000m, CreatorUserId, UtcNow);

        var member = wedding.Members.Should().ContainSingle().Subject;
        member.WeddingId.Should().Be(wedding.Id);
        member.UserId.Should().Be(CreatorUserId);
        member.Role.Should().Be(WeddingRole.Owner);
        member.JoinedAtUtc.Should().Be(UtcNow);
    }

    [Fact]
    public void Create_trims_the_name()
    {
        var wedding = Wedding.Create("  Alex & Sam  ", WeddingDate, 35_000m, CreatorUserId, UtcNow);

        wedding.Name.Should().Be("Alex & Sam");
    }

    [Fact]
    public void Create_allows_no_date_and_a_zero_budget()
    {
        var wedding = Wedding.Create("Alex & Sam", weddingDate: null, totalBudget: 0m, CreatorUserId, UtcNow);

        wedding.WeddingDate.Should().BeNull();
        wedding.TotalBudget.Should().Be(0m);
    }

    [Fact]
    public void Create_gives_each_wedding_its_own_id()
    {
        var first = Wedding.Create("Alex & Sam", WeddingDate, 35_000m, CreatorUserId, UtcNow);
        var second = Wedding.Create("Alex & Sam", WeddingDate, 35_000m, CreatorUserId, UtcNow);

        first.Id.Should().NotBe(second.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_a_blank_name(string name)
    {
        var act = () => Wedding.Create(name, WeddingDate, 35_000m, CreatorUserId, UtcNow);

        act.Should().Throw<ArgumentException>().WithParameterName("name");
    }

    [Fact]
    public void Create_rejects_a_name_longer_than_the_maximum()
    {
        var name = new string('a', WeddingConstraints.NameMaxLength + 1);

        var act = () => Wedding.Create(name, WeddingDate, 35_000m, CreatorUserId, UtcNow);

        act.Should().Throw<ArgumentException>().WithParameterName("name");
    }

    [Fact]
    public void Create_allows_a_name_of_exactly_the_maximum_length()
    {
        var name = new string('a', WeddingConstraints.NameMaxLength);

        var wedding = Wedding.Create(name, WeddingDate, 35_000m, CreatorUserId, UtcNow);

        wedding.Name.Should().HaveLength(WeddingConstraints.NameMaxLength);
    }

    [Fact]
    public void Create_rejects_a_negative_budget()
    {
        var act = () => Wedding.Create("Alex & Sam", WeddingDate, -0.01m, CreatorUserId, UtcNow);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("totalBudget");
    }

    [Fact]
    public void Create_rejects_an_empty_creator_id()
    {
        var act = () => Wedding.Create("Alex & Sam", WeddingDate, 35_000m, Guid.Empty, UtcNow);

        act.Should().Throw<ArgumentException>().WithParameterName("creatorUserId");
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Create_rejects_a_time_that_is_not_utc(DateTimeKind kind)
    {
        var notUtc = DateTime.SpecifyKind(UtcNow, kind);

        var act = () => Wedding.Create("Alex & Sam", WeddingDate, 35_000m, CreatorUserId, notUtc);

        act.Should().Throw<ArgumentException>().WithParameterName("utcNow");
    }
}
