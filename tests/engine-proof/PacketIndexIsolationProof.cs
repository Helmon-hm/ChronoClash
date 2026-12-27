using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;

// Games run side by side share the counters that number option and choice packets. A lost update hands a number out twice,
// and a game that gets one it already holds fails with "An item with the same key has already been added".
internal static class PacketIndexIsolationProof
{
    [GroupProof("packet-index-isolation")]
    internal static void Run()
    {
        Unique("options", game => new PowerAllOptions(game).Index);
        Unique("choices", game => new PowerEntityChoices(game).Index);
        Console.WriteLine("PASS packet numbers stay unique across games on several threads");
    }

    private static void Unique(string kind, Func<Game, int> number)
    {
        const int threads = 4, packets = 100_000;
        var games = Enumerable.Range(0, threads).Select(_ => new Game(new GameConfig {
            Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.MAGE, FillDecks = false, Logging = false, RandomSeed = 1 })).ToArray();
        var given = new int[threads][];
        using var start = new Barrier(threads);
        var workers = games.Select((game, i) => Task.Factory.StartNew(() => {
            var mine = given[i] = new int[packets];
            start.SignalAndWait();
            for (int n = 0; n < packets; n++) mine[n] = number(game);
        }, TaskCreationOptions.LongRunning)).ToArray();
        Task.WaitAll(workers);
        int distinct = given.SelectMany(mine => mine).Distinct().Count();
        if (distinct != threads * packets)
            throw new InvalidOperationException($"{kind}: {threads * packets} packets got only {distinct} numbers");
    }
}
