using System;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using static Core2026Proof;

// The 0.1.5 fixes players reported: a Shatter card keeps its affixes, and what lowers the Hero Power's cost.
internal static class Remix015Proof
{
    private const string Yeti = "CS2_182", Ring = "LOOTA_802", Stargazing = "DALA_736";
    private static readonly string[] ShatterCards = { "CATA_134", "CATA_489", "CATA_479", "CATA_306", "CATA_820" };
    private static void Ok(bool value, string message) => Core2026Proof.Check(value, "0.1.5: " + message);

    private static string Held(Card card) => string.Join(",", RunAffixes.HeldBy(card).OrderBy(a => a, StringComparer.Ordinal));
    private static IPlayable[] Pieces(Controller p) => p.HandZone.Where(c => c.Card.Shatter != null).ToArray();
    private static void TakeOut(Controller p, IPlayable card) => p.SetasideZone.Add(p.HandZone.Remove(card));

    // A card in hand between two others' halves: it splits; without the card between them they join.
    private static IPlayable[] Split(Controller p, Card card)
    {
        Entity.FromCard(p, Cards.FromId(Yeti), zone: p.HandZone);
        Entity.FromCard(p, card, zone: p.HandZone);
        return Pieces(p);
    }
    private static IPlayable Join(Controller p)
    {
        foreach (var other in p.HandZone.Where(c => c.Card.Shatter == null).ToArray()) TakeOut(p, other);
        return p.HandZone.Single();
    }

    [GroupProof("remix-015-shatter-affixes")]
    internal static void ShatterAffixes()
    {
        foreach (string id in ShatterCards)
            foreach (var set in new[] { new string[0], new[] { "lightened" }, new[] { "cost-1" }, new[] { "innate" }, new[] { "refund" }, new[] { "lightened", "innate", "refund" } })
                foreach (bool golden in new[] { false, true })
                    foreach (bool boss in new[] { false, true })
                    {
                        string what = id + " [" + string.Join(",", set) + "]" + (golden ? " golden" : "") + (boss ? " (boss)" : "");
                        Card plain = Cards.FromId(id), card = set.Length == 0 ? plain : RunAffixes.Apply(plain, set, null, golden);
                        if (golden) card = RunAffixes.Golden(card);
                        var game = HeraldProof.New(CardClass.MAGE); var p = boss ? game.Player2 : game.Player1;
                        var halves = Split(p, card);
                        Ok(halves.Length == 2 && halves[0].Card.Id == plain.Shatter.FirstHalfId && halves[1].Card.Id == plain.Shatter.SecondHalfId, what + ": two halves");
                        foreach (var half in halves)
                        {
                            Ok(Held(half.Card) == Held(card), what + ": the half holds " + Held(half.Card));
                            Ok(RunAffixes.IsGolden(half) == golden, what + ": the half is golden as its card");
                            int less = plain.Cost - card.Cost;
                            Ok(half.Cost == Math.Max(0, Cards.FromId(half.Card.Id).Cost - less), what + ": the half costs (" + half.Cost + ")");
                        }
                        var whole = Join(p);
                        Ok(whole.Card.Id == id && ReferenceEquals(whole.Card, card), what + ": the halves join into the very same card");
                        Ok(whole.Cost == card.Cost && whole[(GameTag)31120] == 1, what + ": it costs (" + whole.Cost + "), its one discount");
                    }
    }

    // Two halves of different copies: what either had, each once.
    [GroupProof("remix-015-shatter-mixed")]
    internal static void ShatterMixed()
    {
        foreach (string id in ShatterCards)
        {
            Card plain = Cards.FromId(id);
            IPlayable Mixed(Card left, Card right)
            {
                var game = HeraldProof.New(CardClass.MAGE); var p = game.Player1;
                var first = Split(p, left);
                TakeOut(p, first[1]);
                foreach (var other in p.HandZone.Where(c => c.Card.Shatter == null).ToArray()) TakeOut(p, other);
                Entity.FromCard(p, Cards.FromId(Yeti), zone: p.HandZone);
                Entity.FromCard(p, Cards.FromId(Yeti), zone: p.HandZone);
                Entity.FromCard(p, right, zone: p.HandZone);
                var pieces = Pieces(p);
                Ok(pieces.Length == 3, id + ": a half and two halves (" + pieces.Length + ")");
                TakeOut(p, pieces[1]);
                return Join(p);
            }
            var both = Mixed(RunAffixes.Apply(plain, new[] { "lightened" }), RunAffixes.Apply(plain, new[] { "lightened", "innate" }));
            Ok(both.Card.Id == id && Held(both.Card) == "innate,lightened" && both.Cost == plain.Cost - 1, id + ": the affixes of both, once (" + Held(both.Card) + ", " + both.Cost + ")");
            var one = Mixed(plain, RunAffixes.Golden(RunAffixes.Apply(plain, new[] { "refund" })));
            Ok(Held(one.Card) == "refund" && RunAffixes.IsGolden(one) && one.Cost == plain.Cost, id + ": a plain half and a golden one with an affix");
            var none = Mixed(plain, plain);
            Ok(ReferenceEquals(none.Card, plain), id + ": two plain halves, the plain card");
        }
    }

    private static Game Fight(int discount, string[] relics, CardClass mine = CardClass.MAGE, string power = null)
    {
        var config = new GameConfig {
            StartPlayer = 1, Player1HeroClass = mine, Player2HeroClass = CardClass.SHAMAN, Player1HeroPowerDiscount = discount,
            Player1Deck = Enumerable.Repeat(Cards.FromId(Yeti), 20).ToList(), Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_120"), 20).ToList(),
            Shuffle = false, SkipMulligan = true, History = true, RandomSeed = 11, SkipCoin = true, Player1Loadout = relics };
        if (power != null) config.Player1HeroPowerCard = Cards.FromId(power);
        var game = new Game(config);
        game.StartGame();
        game.Player1.BaseMana = 10;
        return game;
    }

    // The smithy's discount stops at (1); the ring takes one more, whatever the order, on every power the player gets.
    [GroupProof("remix-015-hero-power-cost")]
    internal static void HeroPowerCost()
    {
        foreach (var (discount, rings, cost) in new[] { (0, 0, 2), (1, 0, 1), (5, 0, 1), (0, 1, 1), (1, 1, 0), (5, 1, 0), (0, 2, 0), (1, 2, 0) })
        {
            var game = Fight(discount, Enumerable.Repeat(Ring, rings).ToArray(), CardClass.WARLOCK); var p = game.Player1;
            string what = "discount " + discount + ", rings " + rings;
            Ok(p.Hero.HeroPower.Cost == cost, what + ": (" + p.Hero.HeroPower.Cost + ")");
            Ok(game.Player2.Hero.HeroPower.Cost == 2, what + ": the boss's stays");

            Play(game, p, "DRG_600");
            Ok(p.Hero.HeroPower.Card.Id == "DRG_238p3" && p.Hero.HeroPower.Cost == cost, what + ": Galakrond's power (" + p.Hero.HeroPower.Cost + ")");
            game = Game.LoadSnapshot(game.SaveSnapshot()); p = game.Player1;
            Ok(p.Hero.HeroPower.Cost == cost, what + ": and after a snapshot");
            game = game.CloneExact(); p = game.Player1;
            Ok(p.Hero.HeroPower.Cost == cost, what + ": and in a copy of the game");
            p.UsedMana = 0;
            Ok(game.Process(HeroPowerTask.Any(p)) && p.UsedMana == cost, what + ": it is paid so");

            new ReplaceHeroPower(Cards.FromId("CS2_034")).Process(game, p, p.Hero, null);
            var kept = p.Hero.HeroPower;
            Ok(kept.Card.Id == "CS2_034" && kept.Cost == cost, what + ": a replaced power (" + kept.Cost + ")");
            BasicHeroPowerRules.SwapForTwoUses(p, p.Hero);
            p.SetasideZone.Remove(kept); p.Hero.HeroPower = kept;
            Ok(kept.Cost == cost, what + ": one that comes back takes it once");
            var second = BasicHeroPowerRules.InstallSecondary(p, p.Hero, "CS2_083b");
            Ok(second != null && second.Cost == cost, what + ": a second power");
            new ReplaceHeroPower(Cards.FromId("CS2_017")).Process(game, game.Player2, game.Player2.Hero, null);
            Ok(game.Player2.Hero.HeroPower.Cost == 2, what + ": the boss never gets them");
        }
        // A power of another cost: the discount alone never takes one below (1), and lets a (1) or (0) one be.
        foreach (string power in new[] { "TRLA_065p", "HERO_08bp", "DALA_Mage_HP1", "ICC_833h" })
        {
            int own = Cards.FromId(power).Cost, camp = own <= 1 ? own : own - 1;
            Ok(Fight(1, null, power: power).Player1.Hero.HeroPower.Cost == camp, power + " (" + own + "): the smithy's");
            Ok(Fight(1, new[] { Ring }, power: power).Player1.Hero.HeroPower.Cost == Math.Max(0, camp - 1), power + " (" + own + "): with the ring");
        }
        foreach (int tag in new[] { 34713, 34714, 34726, 34727 }) Ok(BossRules.IsInternalTag((GameTag)tag), tag + " is never sent");
    }

    // Stargazing: two uses a turn at the power's own cost; the discounts are the smithy's and the ring's.
    [GroupProof("remix-015-stargazing")]
    internal static void StargazingCost()
    {
        foreach (var (discount, relics, cost) in new[] { (0, new[] { Stargazing }, 2), (1, new[] { Stargazing }, 1), (1, new[] { Stargazing, Ring }, 0), (0, new[] { Stargazing, Stargazing }, 2) })
        {
            var game = Fight(discount, relics); var p = game.Player1;
            string what = "Stargazing" + (relics.Length > 1 ? " and " + relics[1] : "") + ", discount " + discount;
            Ok(p.Hero.HeroPower.Cost == cost, what + ": (" + p.Hero.HeroPower.Cost + ")");
            p.UsedMana = 0;
            Ok(game.Process(HeroPowerTask.Any(p, game.Player2.Hero)) && game.Process(HeroPowerTask.Any(p, game.Player2.Hero)) && p.UsedMana == 2 * cost, what + ": twice, each paid");
            Ok(!game.Process(HeroPowerTask.Any(p, game.Player2.Hero)) || relics.Count(r => r == Stargazing) > 1, what + ": not three times");
        }
    }
}
