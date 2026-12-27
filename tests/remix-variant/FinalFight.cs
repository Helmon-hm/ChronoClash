using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// The final fight of Madness (remix/bosses/finals.json "madness", plugin/Runs/RunFinalFight.cs), on the real variants: its decks, the
// treasures the final boss starts with, its own chrono, and that neither Balance nor any other fight of the run has any of it.
// What the engine does with the hand is engine-proof's "run-final-fight".
internal static class FinalFight
{
    private const string Wand = "LOOTA_806", Horn = "LOOTA_837", Wax = "LOOTA_840", Totem = "LOOTA_845", Stuffing = "LOOTA_823", Staff = "LOOTA_819",
        Embers = "LOOTA_827", Double = "GILA_913";
    private const string Azari = "azari-the-devourer", Hooktusk = "captain-hooktusk-pirates-mark";
    private static readonly string[] Pool = { "LOOTA_843", Embers, "LOOTA_838", "DALA_721", "LOOTA_813", Horn, Wax, "LOOT_998l", Stuffing, Staff,
        "LOOTA_841", "LOOTA_821", "LOOTA_811" };

    private static IDictionary<string, object> Obj(object value) => (IDictionary<string, object>)value;
    private static readonly Lazy<IDictionary<string, object>> Spec = new Lazy<IDictionary<string, object>>(() =>
        Obj(MiniJSON.Json.Deserialize(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "remix", "bosses", "finals.json")))));

    private static List<IDictionary<string, object>> Swaps(string boss) =>
        Obj(Obj(Spec.Value["madness"])["swaps"]).TryGetValue(boss, out object rows) ? ((IList)rows).Cast<object>().Select(Obj).ToList() : new List<IDictionary<string, object>>();
    // A boss's whole deck of its own ("decks", with its core); null for the others.
    private static IDictionary<string, object> Own(string boss) => Obj(Obj(Spec.Value["madness"])["decks"]).TryGetValue(boss, out object own) ? Obj(own) : null;
    private static List<string> Cards(IDictionary<string, object> row) => ((IList)row["deck"]).Cast<object>().Select(Obj)
        .SelectMany(d => Enumerable.Repeat((string)d["id"], Convert.ToInt32(d["count"]))).ToList();
    internal static bool Brings(string boss, string card) => Own(boss) is var own && own != null ? Cards(own).Contains(card) : Swaps(boss).Any(s => (string)s["in"] == card);

    // The boss's deck in finals.json, as Balance plays it.
    private static List<string> Base(string boss) => Cards(((IList)Spec.Value["bosses"]).Cast<object>().Select(Obj).Single(b => (string)b["id"] == boss));
    private static bool Same(IEnumerable<string> a, IEnumerable<string> b) => a.OrderBy(c => c, StringComparer.Ordinal).SequenceEqual(b.OrderBy(c => c, StringComparer.Ordinal));

    internal static void Run(RunDefinition def, RunAdmission admission, RunDefinition balance, RunAdmission balanceAdmission, Action<bool, string> check)
    {
        RunFinalFight final = def.Remix.FinalFight;
        check(final != null && final.OwnChrono && final.Draw == 3, "Madness: an own chrono and 3 treasures drawn");
        if (final == null) return;
        check(final.Always.Select(t => t.Id).SequenceEqual(new[] { Wand }) && final.Always[0].FromTurn == 3, "the wand always, from the boss's turn 3");
        check(Same(final.Pool.Select(t => t.Id), Pool) && final.Pool.All(t => admission.CanPlay(t.Id)), "the 13 treasures of the draw, every one playable");
        check(Same(final.Pool.Where(t => t.FromTurn == 3).Select(t => t.Id), new[] { Horn, Wax }) && final.Pool.All(t => t.FromTurn == (t.Id == Embers ? 4 : t.Id == Horn || t.Id == Wax ? 3 : 0)), "the Horn and the Wax Rager wait to turn 3, Embers of Ragnaros to turn 4, no other");
        check(final.Pool.Single(t => t.Id == Embers).NotWith.SequenceEqual(new[] { Double }), "Embers of Ragnaros never comes beside Double Time, which casts it twice");
        check(balance.Remix.FinalFight == null, "Balance has no final-fight block");
        Refused(check);

        var finals = def.Bosses.Where(b => b.Rounds.Contains(8)).ToList();
        foreach (RunBoss boss in finals)
        {
            var deck = Base(boss.Id);
            RunBoss plain = balance.Boss(boss.Id);
            check(Same(plain.Deck, deck), boss.Id + ": Balance plays finals.json's own deck");
            foreach (var swap in Swaps(boss.Id))
                for (int i = Convert.ToInt32(swap["count"]); i > 0; i--) { check(deck.Remove((string)swap["out"]), boss.Id + ": " + swap["out"] + " was in the deck"); deck.Add((string)swap["in"]); }
            var own = Own(boss.Id);
            check(boss.Deck.Count == 30 && Same(boss.Deck, own == null ? deck : Cards(own)), boss.Id + ": Madness plays " + (own == null ? "it with its swaps" : "its own deck") + ", 30 cards");
            check(def.Remix.BossCore[boss.Id].All(boss.Deck.Contains) && (own == null || Same(def.Remix.BossCore[boss.Id], ((IList)own["core"]).Cast<string>())), boss.Id + ": its core is in the deck");
        }
        check(Same(finals.Where(b => Own(b.Id) != null).Select(b => b.Id), new[] { "the-lich-king", "nefarian", Hooktusk, Azari })
            && Same(finals.Where(b => Swaps(b.Id).Count > 0).Select(b => b.Id), new[] { "prince-malchezaar", "general-husam" }), "four finals have a whole deck, two have swaps and Ragnaros keeps his cards");

        Draws(final, finals, check);
        InTheRun(def, admission, finals, true, check);
        InTheRun(balance, balanceAdmission, balance.Bosses.Where(b => b.Rounds.Contains(8)).ToList(), false, check);
        Optional(def, admission, check);
        FixedTreasures(def, admission, finals, check);
    }

    // "fixedRelics" (the user, 26/12): each final carries its three every time and the drawn ones on top, all under the rules of any boss's
    // treasures.
    private static void FixedTreasures(RunDefinition def, RunAdmission admission, List<RunBoss> finals, Action<bool, string> check)
    {
        RunFinalFight final = def.Remix.FinalFight;
        RunBossPower power = def.Remix.BossPower;
        var spec = Obj(Obj(Spec.Value["madness"])["fixedRelics"]);
        var bosses = Obj(spec["bosses"]);
        var lists = bosses.Keys.ToDictionary(id => id, id => (IReadOnlyList<string>)((IList)Obj(bosses[id])["relics"]).Cast<object>().Select(r => (string)Obj(r)["id"]).ToList());
        check(Same(lists.Keys, finals.Select(b => b.Id)) && lists.Values.All(l => l.Count == 3 && l.Distinct().Count() == 3), "three different fixed relics for each final");
        check((bool)spec["on"] && Same(lists.Keys, final.FixedTreasures.Keys) && lists.All(l => l.Value.SequenceEqual(final.FixedTreasures[l.Key])), "the variant has them, in order");
        check(finals.All(b => final.DrawnFor(b.Id) == 3), "three drawn besides");
        List<string> Never(IDictionary<string, object> row) => row.TryGetValue("notDrawn", out object ids) ? ((IList)ids).Cast<object>().Select(r => (string)Obj(r)["id"]).ToList() : new List<string>();
        var bad = new List<string>();
        var engine = new RunEngine(admission, allowIncomplete: false) { MapRuns = false, AffixesOff = true, GoldenCardsOff = true, HeroPowerChoiceOff = true };
        RunState last = engine.Start("MAGE", "HERO_08", 21);
        while (last.Round < def.Rounds.Count || last.Offer != null)
            if (last.Offer?.Kind == RunRewardKind.Shop) engine.Skip(last);
            else if (last.Offer != null) engine.Choose(last, 0);
            else engine.ResolveFight(last, RunFightResult.Won);
        foreach (RunBoss boss in finals)
        {
            var score = power.Suit.Scores(def, admission, boss, boss.Deck);
            var fixedOnes = lists[boss.Id];
            int drawn = final.DrawnFor(boss.Id);
            var notDrawn = Never(spec).Concat(Never(Obj(bosses[boss.Id]))).ToList();
            // A relic without a row in treasureSuit has no score (Azari's Elixir of Vigor, which refills the deck his Hero Power eats).
            // Husam's Special Delivery and Scarred Veterans go with his Hero Power (every minion has Rush), not with his cards.
            bool Suits(string id) => !score.TryGetValue(id, out int s) || s > 0
                || power.Suit.Rows.Any(r => r.Id == id && r.Power != null && r.Power.IsMatch(admission.AffixCards.TextOf(boss.HeroPower).Replace("<b>", "").Replace("</b>", "")));
            if (!fixedOnes.All(Suits)) bad.Add(boss.Id + ": a fixed relic that does nothing for its deck");
            var rest = new HashSet<string>();
            for (long seed = 1; seed <= 200; seed++)
            {
                RunState run = last.Clone();
                run.Seed = seed;
                run.NextBoss = boss.Id;
                // The run's own copy of one changes nothing: a fixed relic is the boss's.
                if (seed % 2 == 0) run.Passives.Add(fixedOnes[0]);
                RunEncounter e = engine.NextEncounter(run);
                var taken = e.BossTreasures.ToList();
                string at = boss.Id + " s" + seed + ": " + string.Join(",", taken);
                var own = fixedOnes.Where(id => !e.BossRelics.Contains(id)).ToList();
                if (!taken.Take(own.Count).SequenceEqual(own) || taken.Count != own.Count + drawn) bad.Add(at + " (the fixed ones, then " + drawn + ")");
                var all = taken.Concat(e.BossRelics).ToList();
                if (all.Count != def.Rounds.Count - 1) bad.Add(at + " (" + all.Count + " with its own, not as many as the player)");
                if (all.Distinct().Count() != all.Count) bad.Add(at + " (one twice)");
                if (taken.Count(power.TreasureSustain.Contains) > 1 || taken.Any(id => power.TreasureWithheld.Contains(id) || def.Relics.IsClassRelic(id) || !fixedOnes.Contains(id) && score.TryGetValue(id, out int s) && s <= 0)) bad.Add(at + " (against the rules)");
                if (all.Contains(Totem) && e.BossHand.Contains(Wax)) bad.Add(at + " (Wax Rager beside Totem of the Dead)");
                if (all.Contains(Double) && e.BossHand.Contains(Embers)) bad.Add(at + " (Embers of Ragnaros beside Double Time)");
                rest.UnionWith(taken.Skip(own.Count));
            }
            if (rest.Overlaps(notDrawn)) bad.Add(boss.Id + ": drew one that is never drawn");
            if (rest.Count < 5) bad.Add(boss.Id + ": the drawn ones do not change");
        }
        check(bad.Count == 0, "fixed relics: " + string.Join("; ", bad.Take(8)));
    }

    private static void Refused(Action<bool, string> check)
    {
        foreach (string wrong in new[] { "{ \"chrono\": true }", "{ \"bossHand\": { \"draw\": 2, \"pool\": [{ \"id\": \"A\" }] } }",
            "{ \"bossHand\": { \"always\": [{ \"id\": \"A\" }], \"pool\": [{ \"id\": \"A\" }] } }", "{ \"bossHand\": { \"pool\": [{ \"id\": \"A\", \"fromTurn\": 0 }] } }",
            "{ \"treasures\": { \"drawn\": 2, \"fixed\": { \"b\": [\"A\", \"A\"] } } }", "{ \"treasures\": { \"drawn\": 2, \"fixed\": { \"b\": [] } } }",
            "{ \"treasures\": { \"drawn\": 2, \"drawnBy\": { \"b\": 11 } } }" })
        {
            bool refused = false;
            try { RunFinalFight.Parse(Obj(MiniJSON.Json.Deserialize(wrong))); }
            catch (InvalidDataException) { refused = true; }
            check(refused, wrong + " is refused");
        }
    }

    private static void Draws(RunFinalFight final, List<RunBoss> finals, Action<bool, string> check)
    {
        var none = new string[0];
        var bad = new List<string>();
        foreach (RunBoss boss in finals)
        {
            var seen = new Dictionary<string, int>();
            int other = 0;
            for (long seed = 1; seed <= 3000; seed++)
            {
                var hand = final.Hand(boss.Id, none, seed, _ => true);
                if (hand.Count != 4 || hand.Distinct().Count() != 4 || hand[0] != Wand || !hand.Skip(1).All(Pool.Contains)) bad.Add(boss.Id + " " + seed + ": " + string.Join(",", hand));
                if (!hand.SequenceEqual(final.Hand(boss.Id, none, seed, _ => true))) bad.Add(boss.Id + " " + seed + ": another hand the second time");
                if (final.Hand(boss.Id, new[] { Totem }, seed, _ => true) is var totem && (totem.Contains(Wax) || totem.Count != 4)) bad.Add(boss.Id + " " + seed + ": Wax Rager beside Totem of the Dead");
                if (!hand.SequenceEqual(final.Hand(boss.Id, none, seed + 1, _ => true))) other++;
                foreach (string id in hand.Skip(1)) seen[id] = seen.TryGetValue(id, out int n) ? n + 1 : 1;
            }
            var expected = Pool.Where(id => !(id == Stuffing && boss.Id == Azari) && !(id == Staff && boss.Id == Hooktusk)).ToList();
            check(Same(seen.Keys, expected), boss.Id + ": every treasure but its excluded one comes up (" + seen.Count + ")");
            double mean = 9000.0 / expected.Count;
            check(seen.Values.All(n => n > mean * 0.8 && n < mean * 1.2), boss.Id + ": all about as often (" + seen.Values.Min() + " to " + seen.Values.Max() + " of " + (int)mean + ")");
            check(other > 2500, boss.Id + ": the seed changes the draw");
        }
        check(bad.Count == 0, "3000 draws a boss: the wand first and 3 different ones, the same for the same run: " + string.Join("; ", bad.Take(8)));
        check(Enumerable.Range(1, 50).Any(s => !final.Hand(finals[0].Id, none, s, _ => true).SequenceEqual(final.Hand(finals[1].Id, none, s, _ => true))), "each boss draws its own");
        check(!final.Hand(finals[0].Id, none, 5, id => id != Wand).Contains(Wand), "a treasure the build cannot play stays out");
    }

    // Runs won to the end: only the last fight has any of it, and there with every final boss.
    private static void InTheRun(RunDefinition def, RunAdmission admission, List<RunBoss> finals, bool on, Action<bool, string> check)
    {
        var engine = new RunEngine(admission, allowIncomplete: false) { MapRuns = false, AffixesOff = true, GoldenCardsOff = true, HeroPowerChoiceOff = true };
        var bad = new List<string>();
        int reached = 0;
        foreach (long seed in new long[] { 21, 22, 23 })
        {
            RunState run = engine.Start("MAGE", "HERO_08", seed);
            for (int guard = 0; guard < 400 && run.Status == RunStatus.Active; guard++)
            {
                if (run.Offer?.Kind == RunRewardKind.Shop) { engine.Skip(run); continue; }
                if (run.Offer != null) { engine.Choose(run, 0); continue; }
                bool last = run.Round == def.Rounds.Count;
                foreach (string id in last ? finals.Select(b => b.Id) : new[] { run.NextBoss })
                    foreach (int used in new[] { 0, 1, 2 })
                    {
                        RunState fight = run.Clone();
                        fight.NextBoss = id;
                        fight.Remix.BossChronos = fight.Remix.PlayerChronos = used;
                        int step = fight.Step;
                        RunEncounter e = engine.NextEncounter(fight);
                        EncounterSpec spec = e.ToSpec(def);
                        string at = "s" + seed + " r" + run.Round + " " + id + " used " + used + ": ";
                        bool shared = run.Round >= 5 && used < 2;
                        if (spec.PlayerChronos != shared) bad.Add(at + "the player's chrono");
                        if (spec.NpcChronos != (shared || last && on)) bad.Add(at + "the boss's chrono");
                        if (!last || !on)
                        {
                            if (e.BossHand != null || spec.NpcHand != null || spec.NpcHandFromTurn != null) bad.Add(at + "treasures in hand");
                            continue;
                        }
                        reached++;
                        var relics = (e.BossRelics ?? new string[0]).Concat(e.BossTreasures ?? new string[0]).ToList();
                        if (spec.NpcHand == null || spec.NpcHand.Count != 4 || spec.NpcHand[0] != Wand) { bad.Add(at + "its hand " + string.Join(",", spec.NpcHand ?? new string[0])); continue; }
                        if (relics.Contains(Totem) && spec.NpcHand.Contains(Wax)) bad.Add(at + "Wax Rager beside Totem of the Dead");
                        if (!Same(spec.NpcHandFromTurn.Keys, spec.NpcHand.Where(c => c == Wand || c == Horn || c == Wax || c == Embers)) || spec.NpcHandFromTurn.Any(t => t.Value != (t.Key == Embers ? 4 : 3))) bad.Add(at + "which cards wait");
                        if (fight.Step != step || !engine.NextEncounter(fight).BossHand.SequenceEqual(e.BossHand)) bad.Add(at + "drawn again, another hand or a step of the run");
                        // RunBossPower.Shape and the deck upgrade leave the new cards in.
                        var deck = (e.BossDeck ?? def.Boss(id).Deck).ToList();
                        if (Own(id) is var own && own != null && !Same(deck, Cards(own))) bad.Add(at + "its own deck was changed: " + string.Join(",", Cards(own).Except(deck)));
                        foreach (var swap in Swaps(id))
                            if (deck.Count(c => c == (string)swap["in"]) != Convert.ToInt32(swap["count"])) bad.Add(at + swap["in"] + " left the deck");
                    }
                engine.ResolveFight(run, RunFightResult.Won);
            }
            check(run.Status == RunStatus.Won, def.Id + " s" + seed + ": the run is won");
        }
        check(bad.Count == 0 && (!on || reached == 3 * finals.Count * 3), def.Id + ": only the final has it (" + reached + "): " + string.Join("; ", bad.Take(10)));
    }

    // A run saved on the old map has an optional fight before the final, at the same round: it is not the final.
    private static void Optional(RunDefinition def, RunAdmission admission, Action<bool, string> check)
    {
        var engine = new RunEngine(admission, allowIncomplete: false) { MapRuns = true, AffixesOff = true, GoldenCardsOff = true, HeroPowerChoiceOff = true };
        void Leave(RunState s) { while (s.Offer != null) { if (s.Offer.Kind == RunRewardKind.Shop) engine.Skip(s); else engine.Choose(s, 0); } }
        RunState run = engine.Start("MAGE", "HERO_08", 31);
        Leave(run);
        run.Remix.MapVersion = 6;
        RunMapLayout map = engine.MapLayout(run);
        bool optional = false, final = false;
        for (int guard = 0; guard < 60 && run.Status == RunStatus.Active; guard++)
        {
            var open = engine.MapStates(run).Where(p => p.Value == RunMapNodeState.Unlocked).Select(p => map.ById(p.Key)).ToList();
            RunMapNode pick = open.FirstOrDefault(n => n.Kind == RunMapKind.Optional) ?? open.FirstOrDefault(n => n.IsFight) ?? open.First();
            if (pick.IsVisit) { engine.VisitMapNode(run, pick.Id); Leave(run); continue; }
            engine.SelectMapFight(run, pick.Id);
            if (run.Round == def.Rounds.Count)
            {
                run.Remix.BossChronos = 2;
                RunEncounter e = engine.NextEncounter(run);
                bool last = pick.Kind != RunMapKind.Optional;
                check((e.BossHand != null) == last && e.BossChronos == last, pick.Kind + " at round 8: " + (last ? "the final's hand and chrono" : "none of the final's"));
                if (last) final = true; else optional = true;
            }
            engine.ResolveFight(run, RunFightResult.Won);
            Leave(run);
        }
        check(optional && final, "the optional fight before the final and the final were both reached");
    }
}
