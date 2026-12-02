using MakersAndTakers.Model;
using Xunit;

namespace MakersAndTakers.Tests;

public class ExistingGearTests
{
    // The one-time pass turns everything the colony had into neutral gear, but never takes away a colony-made mark.
    [Theory]
    [InlineData(OriginMark.Unmarked, OriginMark.Neutral)]
    [InlineData(OriginMark.Neutral, OriginMark.Neutral)]
    [InlineData(OriginMark.Ours, OriginMark.Ours)]
    public void ExistingGearBecomesNeutralUnlessOurs(OriginMark before, OriginMark after)
    {
        Assert.Equal(after, ExistingGear.MarkFor(before));
    }

    [Fact]
    public void ExistingLootIsNoLongerOutside()
    {
        var mark = ExistingGear.MarkFor(OriginMark.Unmarked);

        Assert.Equal(Origin.Neutral, Judging.OriginOf(craftable: true, relic: false, mark));
    }
}
