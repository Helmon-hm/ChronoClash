using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

// A boss never loses the key cards of its deck, above all its Quest (a player met Thaddock the Thief without The Caverns Below).
// Its key cards: the "core" of remix/bosses (archetypes.json, then boss-decks.json, then its adventure's file), and a final's own
// in the variant. Every boss, at its round and at the tier above (an elite or enhanced boss's), through the deck upgrade, the curve
// fix and the deck size, and again in real runs. A core with more copies than the round's cards keeps one of each.
internal static class BossCore
{
    private static readonly long[] Seeds = { 11, 2027, 90210 };

    private static IEnumerable<IDictionary<string, object>> Rows(string file, string key) =>
        NpcWorldJson.List(NpcWorldJson.Object(MiniJSON.Json.Deserialize(File.ReadAllText(file))), key).Cast<object>().Select(NpcWorldJson.Object);

    private static List<string> Ids(object core) =>
        NpcWorldJson.Array(core).Cast<object>().Select(c => c is string s ? s : NpcWorldJson.Text(NpcWorldJson.Object(c), "id")).ToList();

    // Boss id (with no "-r5") -> its key cards.
    private static Dictionary<string, List<string>> Sources()
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "remix", "bosses");
        var cores = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (string file in Directory.GetFiles(folder, "*-bosses.json"))
            foreach (var row in Rows(file, "bosses"))
                if (row.TryGetValue("core", out object core) && Ids(core).Count > 0) cores[NpcWorldJson.Text(row, "id")] = Ids(core);
        var decks = NpcWorldJson.Object(NpcWorldJson.Object(MiniJSON.Json.Deserialize(File.ReadAllText(Path.Combine(folder, "boss-decks.json"))))["bosses"]);
        foreach (var pair in decks) cores[pair.Key] = Ids(NpcWorldJson.Object(pair.Value)["core"]);
        foreach (var row in Rows(Path.Combine(folder, "archetypes.json"), "pilot")) cores[NpcWorldJson.Text(row, "id")] = Ids(row["core"]);
        return cores;
    }

    internal static void Run(RunDefinition def, RunAdmission admission, Func<string, bool> quest, Action<bool, string> check)
    {
        var sources = Sources();
        var bosses = def.Bosses.Where(b => admission.Bosses.Contains(b.Id) && b.Deck.Count > 0).ToList();
        int last = def.Rounds.Count;
        // The finals' decks, and their core with them, are finals.json's.
        List<string> Core(RunBoss boss) => boss.Rounds.Contains(last) ? def.Remix.BossCore.TryGetValue(boss.Id, out var own) ? own.ToList() : new List<string>()
            : sources.TryGetValue(Regex.Replace(boss.Id, @"-r\d$", ""), out var core) ? core : new List<string>();

        var quests = bosses.Where(b => b.Deck.Any(quest)).Select(b => b.Id).ToList();
        check(quests.Count >= 4, "bosses with a Quest in the deck: " + string.Join(", ", quests));
        var without = bosses.Where(b => Core(b).Count > 0 && !(def.Remix.BossCore.TryGetValue(b.Id, out var own) && own.SequenceEqual(Core(b)))).Select(b => b.Id).ToList();
        check(without.Count == 0, without.Count + " bosses without their core in the variant: " + string.Join(", ", without.Take(12)));

        // What `after` holds less of than `before`: ids gone, and copies short.
        List<string> Gone(List<string> own, IReadOnlyList<string> after) => own.Where(id => !after.Contains(id)).ToList();
        bool Short(List<string> own, IReadOnlyList<string> before, IReadOnlyList<string> after) => own.Any(id => after.Count(c => c == id) < before.Count(c => c == id));

        var runs = new RunEngine(admission, allowIncomplete: true) { AffixesOff = true, GoldenCardsOff = true };
        RunState fight = runs.Start("MAGE", "HERO_08", 890);
        var upgrade = def.Remix.BossDeckUpgrade;
        var power = def.Remix.BossPower;
        var bad = new List<string>();
        var losing = new HashSet<string>();
        var losingQuest = new HashSet<string>();
        int decks = 0, lostSwap = 0, lostCurve = 0, lostSize = 0, lostQuest = 0, lost = 0, oversize = 0;
        foreach (RunBoss boss in bosses)
        {
            var own = boss.Deck.Where(quest).Concat(Core(boss)).Distinct().ToList();
            if (own.Count == 0) continue;
            def.Remix.BossCore.TryGetValue(boss.Id, out var core);
            foreach (int round in boss.Rounds)
                foreach (int tier in new[] { round, Math.Min(last, round + 1) }.Distinct())
                    foreach (long seed in Seeds)
                    {
                        var upgraded = upgrade.Apply(def, admission, boss, core, tier, seed) ?? boss.Deck;
                        var whole = power.Shape(def, admission, boss, upgraded, core, tier, seed, out var clears, upgrade.ThemeBuckets) ?? upgraded;
                        fight.BossesDefeated = round - 1;
                        fight.Seed = seed;
                        var deck = runs.BossDeck(fight, new RunBoss { Id = boss.Id, Hero = boss.Hero, Deck = whole }, core, null, clears) ?? whole;
                        decks++;
                        if (Short(own, boss.Deck, upgraded)) lostSwap++;
                        if (Short(own, upgraded, whole)) lostCurve++;
                        bool over = boss.Deck.Count(own.Contains) > deck.Count;
                        if (over) oversize++;
                        var gone = Gone(own, deck);
                        if (Gone(own, whole).Count < gone.Count) lostSize++;
                        if (gone.Any(quest)) { lostQuest++; losingQuest.Add(boss.Id); }
                        if (gone.Count > 0) { lost++; losing.Add(boss.Id); }
                        if (gone.Count > 0 || !over && Short(own, boss.Deck, deck))
                            bad.Add(boss.Id + " r" + round + " tier " + tier + " s" + seed + ": " + (gone.Count > 0 ? "without " + string.Join(",", gone) : "short of copies"));
                    }
        }
        Console.WriteLine("boss core " + def.Id + ": " + decks + " decks, " + lost + " without a key card (" + losing.Count + " rows), " + lostQuest + " without the Quest (" + losingQuest.Count
            + " rows); short by step: upgrade " + lostSwap + ", curve " + lostCurve + ", size " + lostSize + "; core over the size " + oversize);
        check(decks > 1000 && bad.Count == 0, bad.Count + " of " + decks + " boss decks lose key cards: " + string.Join("; ", bad.Take(12)));

        // The Quest stays by its own tag, in a boss with no core written too.
        bad.Clear();
        foreach (RunBoss boss in bosses.Where(b => quests.Contains(b.Id)))
            for (int round = 1; round <= def.Remix.BossDeckSize.Count; round++)
                for (long seed = 1; seed <= 40; seed++)
                {
                    var upgraded = upgrade.Apply(def, admission, boss, null, round, seed) ?? boss.Deck;
                    var whole = power.Shape(def, admission, boss, upgraded, null, round, seed, out var clears, upgrade.ThemeBuckets) ?? upgraded;
                    fight.BossesDefeated = round - 1;
                    fight.Seed = seed;
                    var deck = runs.BossDeck(fight, new RunBoss { Id = boss.Id, Hero = boss.Hero, Deck = whole }, null, null, clears) ?? whole;
                    if (!deck.Any(quest)) bad.Add(boss.Id + " r" + round + " s" + seed);
                }
        check(bad.Count == 0, bad.Count + " decks without their Quest when the boss has no core: " + string.Join("; ", bad.Take(12)));

        // The same in real runs: what the boss fights with is its deck and its extra hand.
        var engine = new RunEngine(admission, allowIncomplete: false) { MapRuns = false, AffixesOff = true, GoldenCardsOff = true, HeroPowerChoiceOff = true };
        bad.Clear();
        int fights = 0;
        foreach (long seed in Seeds)
        {
            RunState run = engine.Start("MAGE", "HERO_08", seed);
            for (int guard = 0; guard < 400 && run.Status == RunStatus.Active; guard++)
            {
                if (run.Offer?.Kind == RunRewardKind.Shop) { engine.Skip(run); continue; }
                if (run.Offer != null) { engine.Choose(run, 0); continue; }
                foreach (RunBoss boss in bosses.Where(b => b.Rounds.Contains(run.Round)))
                {
                    var own = boss.Deck.Where(quest).Concat(Core(boss)).Distinct().ToList();
                    if (own.Count == 0) continue;
                    RunState next = run.Clone();
                    next.NextBoss = boss.Id;
                    RunEncounter e = engine.NextEncounter(next);
                    fights++;
                    var gone = Gone(own, (e.BossDeck ?? boss.Deck).Concat(e.BossHand ?? new string[0]).ToList());
                    if (gone.Count > 0) bad.Add(boss.Id + " s" + seed + ": without " + string.Join(",", gone));
                }
                engine.ResolveFight(run, RunFightResult.Won);
            }
        }
        Console.WriteLine("boss core " + def.Id + ": " + fights + " fights of " + Seeds.Length + " runs, " + bad.Count + " without a key card");
        check(fights > 1000 && bad.Count == 0, bad.Count + " of " + fights + " fights without a key card: " + string.Join("; ", bad.Take(12)));
    }
}
