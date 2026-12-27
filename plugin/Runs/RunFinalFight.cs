using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// "finalFight" (remix/bosses/finals.json, "madness"; the user, 26/12: finals that feel like finals): what the run's final boss has on top
// of any other boss. Only the variant of Madness carries it (remix/tools/balance.py takes it out). Without the block, nothing.
//  - "bossHand": treasures it starts with in hand, after the mulligan (EncounterSpec.NpcHand). "always" come every time and first, so
//    they keep their place when the hand is short of room (Game.AddStartingHand); then "draw" different ones out of "pool", drawn from the
//    run's seed and the boss: no step of the run's own sequence and nothing saved, so a loaded run or a fight again gives the same ones.
//    Each: "id"; "fromTurn", the first turn of its own the boss may play it (RunHeldCardRules); "notBoss", bosses that never draw it;
//    "notWith", relics it never comes beside.
//  - "treasures": {"drawn": N, "notDrawn": [ids], "fixed": {boss: [ids]}, "drawnBy": {boss: N}, "notDrawnBy": {boss: [ids]}}: that boss carries these passive treasures every time, and N drawn as ever instead
//    of the round's count (RunBossPower.TakeTreasures). A fixed one is its own, as its relics are: it comes even if the run has it too.
//    "notDrawn": never among the drawn ones of any final boss. "drawnBy" and "notDrawnBy": one boss's own N, and more it never draws.
//  - "ownChrono": it may get its chrono whatever the run has used ("chronos"); when it comes is still RunChronoRules' call.
public sealed class RunFinalFight
{
    public sealed class Treasure
    {
        public string Id;
        public int FromTurn;
        public IReadOnlyList<string> NotBoss = new string[0], NotWith = new string[0];
    }

    private const long HandDraw = 0x46494E48; // FINH

    public bool OwnChrono;
    public IReadOnlyList<Treasure> Always = new Treasure[0], Pool = new Treasure[0];
    public int Draw;
    public IReadOnlyDictionary<string, IReadOnlyList<string>> FixedTreasures = new Dictionary<string, IReadOnlyList<string>>();
    public int TreasuresDrawn;
    public IReadOnlyList<string> NotDrawn = new string[0];
    public IReadOnlyDictionary<string, int> DrawnBy = new Dictionary<string, int>();
    public IReadOnlyDictionary<string, IReadOnlyList<string>> NotDrawnBy = new Dictionary<string, IReadOnlyList<string>>();

    public int DrawnFor(string boss) => DrawnBy.TryGetValue(boss, out int own) ? own : TreasuresDrawn;
    public IEnumerable<string> NotDrawnFor(string boss) => NotDrawnBy.TryGetValue(boss, out var own) ? NotDrawn.Concat(own) : NotDrawn;

    // relics: every relic and passive treasure the boss carries in the fight.
    public List<string> Hand(string boss, IReadOnlyCollection<string> relics, long seed, Func<string, bool> canPlay)
    {
        var random = new Random(StableSeed.Derive(seed, HandDraw, RunRemixOptions.Hash(boss)));
        // Drawn over the whole pool before the exclusions, so one more relic never changes the rest of the draw.
        var pool = Pool.ToList();
        for (int i = pool.Count - 1; i > 0; i--) { int j = random.Next(i + 1); var t = pool[i]; pool[i] = pool[j]; pool[j] = t; }
        return Always.Concat(pool.Where(t => canPlay(t.Id) && !t.NotBoss.Contains(boss) && !t.NotWith.Any(relics.Contains)).Take(Draw))
            .Select(t => t.Id).Where(canPlay).ToList();
    }

    public IReadOnlyDictionary<string, int> FromTurn(IEnumerable<string> hand)
    {
        var held = Always.Concat(Pool).Where(t => t.FromTurn > 1 && hand.Contains(t.Id)).ToDictionary(t => t.Id, t => t.FromTurn, StringComparer.Ordinal);
        return held.Count == 0 ? null : held;
    }

    internal static RunFinalFight Parse(IDictionary<string, object> row)
    {
        Known(row, "finalFight", "ownChrono", "bossHand", "treasures");
        var final = new RunFinalFight { OwnChrono = NpcWorldJson.Boolean(row, "ownChrono", false) };
        if (row.TryGetValue("bossHand", out object value) && value != null)
        {
            const string what = "finalFight.bossHand";
            var hand = NpcWorldJson.Object(value);
            Known(hand, what, "always", "draw", "pool");
            final.Always = Treasures(hand, "always", what);
            final.Pool = Treasures(hand, "pool", what);
            final.Draw = hand.ContainsKey("draw") ? RunRemixOptions.Int(hand, "draw", 0, 9, what) : 0;
            string twice = final.Always.Concat(final.Pool).GroupBy(t => t.Id).FirstOrDefault(g => g.Count() > 1)?.Key;
            if (twice != null) throw new InvalidDataException(what + ": " + twice + " is listed twice");
            if (final.Pool.Count < final.Draw) throw new InvalidDataException(what + ": draws " + final.Draw + " of " + final.Pool.Count);
        }
        if (row.TryGetValue("treasures", out object fixedOnes) && fixedOnes != null)
        {
            const string what = "finalFight.treasures";
            var treasures = NpcWorldJson.Object(fixedOnes);
            Known(treasures, what, "drawn", "notDrawn", "fixed", "drawnBy", "notDrawnBy");
            final.NotDrawn = NpcWorldJson.Strings(treasures, "notDrawn");
            final.TreasuresDrawn = RunRemixOptions.Int(treasures, "drawn", 0, 10, what);
            Dictionary<string, T> ByBoss<T>(string key, Func<IDictionary<string, object>, string, T> read)
            {
                var rows = treasures.TryGetValue(key, out object given) && given != null ? NpcWorldJson.Object(given) : new Dictionary<string, object>();
                return rows.Keys.ToDictionary(boss => boss, boss => read(rows, boss), StringComparer.Ordinal);
            }
            final.FixedTreasures = ByBoss<IReadOnlyList<string>>("fixed", (rows, boss) => NpcWorldJson.Strings(rows, boss));
            final.DrawnBy = ByBoss("drawnBy", (rows, boss) => RunRemixOptions.Int(rows, boss, 0, 10, what + ".drawnBy"));
            final.NotDrawnBy = ByBoss<IReadOnlyList<string>>("notDrawnBy", (rows, boss) => NpcWorldJson.Strings(rows, boss));
            string twice = final.FixedTreasures.FirstOrDefault(p => p.Value.Count == 0 || p.Value.Distinct().Count() != p.Value.Count).Key;
            if (twice != null) throw new InvalidDataException(what + "." + twice + ": no treasure, or one listed twice");
        }
        return final;
    }

    private static List<Treasure> Treasures(IDictionary<string, object> hand, string key, string what)
    {
        var list = new List<Treasure>();
        foreach (object item in NpcWorldJson.List(hand, key))
        {
            var row = NpcWorldJson.Object(item);
            string id = NpcWorldJson.Text(row, "id");
            Known(row, what + "." + id, "id", "name", "fromTurn", "notBoss", "notWith");
            list.Add(new Treasure { Id = id, FromTurn = row.ContainsKey("fromTurn") ? RunRemixOptions.Int(row, "fromTurn", 1, 30, what + "." + id) : 0,
                NotBoss = NpcWorldJson.Strings(row, "notBoss"), NotWith = NpcWorldJson.Strings(row, "notWith") });
        }
        return list;
    }

    private static void Known(IDictionary<string, object> row, string what, params string[] keys)
    {
        string unknown = row.Keys.FirstOrDefault(k => k != "about" && !keys.Contains(k));
        if (unknown != null) throw new InvalidDataException(what + ": unknown key \"" + unknown + "\"");
    }
}
