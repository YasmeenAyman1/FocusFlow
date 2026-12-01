using FocusFlow.BLL.Services;

namespace FocusFlow.Tests;

public class RankingCalculatorTests
{
    [Fact]
    public void TiedScores_ShareRank_AndNextRankSkips()
    {
        var items = new[] { ("alice", 5), ("bob", 5), ("carol", 3) };

        var ranked = RankingCalculator.Rank(items, i => i.Item2);

        Assert.Equal(1, ranked[0].Rank);
        Assert.Equal(1, ranked[1].Rank);
        Assert.Equal(3, ranked[2].Rank);
    }

    [Fact]
    public void AllTied_AllRankOne()
    {
        var items = new[] { ("alice", 4), ("bob", 4), ("carol", 4) };

        var ranked = RankingCalculator.Rank(items, i => i.Item2);

        Assert.All(ranked, r => Assert.Equal(1, r.Rank));
    }

    [Fact]
    public void EmptySequence_ReturnsEmpty()
    {
        var ranked = RankingCalculator.Rank(Array.Empty<(string Name, int Score)>(), i => i.Score);

        Assert.Empty(ranked);
    }
}
