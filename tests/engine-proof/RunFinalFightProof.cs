using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

// The final boss's starting treasures in a fight (plugin/Runs/RunFinalFight.cs; the draw itself is remix-variant's): a card held until
// a turn of its owner's (RunHeldCardRules), the cards a full hand has no room for (Game.AddStartingHand), and a boss that knows what
// Orb of Destruction takes from its rival (EvaluatorWeights.RivalCard).
internal static class RunFinalFightProof
{
    private const string Wand = "LOOTA_806", Backpacks = "LOOTA_804", Orb = "LOOTA_811", Horn = "LOOTA_837";
    private static void Check(bool ok, string message) => Core2026Proof.Check(ok, "final fight: " + message);

    private static Game Start(IReadOnlyList<string> hand, Dictionary<string, int> fromTurn = null, string relic = null, bool playerHand = false)
    {
        var config = new GameConfig {
            StartPlayer = 1, Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.WARLOCK, Player1Name = "Player1", Player2Name = "Player2",
            Player1Deck = Enumerable.Repeat("CS2_182", 25).Select(Cards.FromId).ToList(), Player2Deck = Enumerable.Repeat("CS2_120", 25).Select(Cards.FromId).ToList(),
            Shuffle = false, SkipMulligan = true, SkipCoin = true, History = true, RandomSeed = 7, Player2StartingMana = 1,
            Player2StartingHand = hand, Player2StartingHandFromTurn = fromTurn, Player2Loadout = relic == null ? null : new[] { relic },
            Player1StartingHand = playerHand ? hand : null, Player1Loadout = playerHand && relic != null ? new[] { relic } : null,
        };
        var game = new Game(config);
        game.StartGame();
        return game;
    }

    private static void End(Game game) => Check(game.Process(EndTurnTask.Any(game.CurrentPlayer)), "the turn ends");
    private static bool CanPlay(Game game, string id) => game.CurrentPlayer.Options().Any(t => t is PlayCardTask && t.Source.Card.Id == id);

    [GroupProof("run-final-fight")]
    internal static void Run()
    {
        Held();
        FullHand();
        OrbPriced();
    }

    private static void Held()
    {
        Game game = Start(new[] { Wand, Orb }, new Dictionary<string, int> { [Wand] = 3 });
        Check(game.Player2.HandZone.Count(c => c.Card.Id == Wand) == 1, "the wand is in the opening hand");
        for (int turn = 1; turn <= 3; turn++)
        {
            End(game);
            game.Player2.BaseMana = 10;
            game.Player2.UsedMana = 0;
            Check(CanPlay(game, Orb), "a card that does not wait can be played on turn " + turn);
            Check(CanPlay(game, Wand) == turn >= 3, "the wand " + (turn >= 3 ? "can" : "cannot") + " be played on its turn " + turn);
            // The mark goes with a saved game, and with the copy its own search plays on.
            Check(CanPlay(Game.LoadSnapshot(game.SaveSnapshot()), Wand) == turn >= 3, "a saved game keeps it (turn " + turn + ")");
            Check(CanPlay(game.Clone(), Wand) == turn >= 3, "a copy keeps it (turn " + turn + ")");
            End(game);
        }
        Check(BossRules.IsInternalTag(RunHeldCardRules.FromTurn), "the mark is never sent to the client");
        Game free = Start(new[] { Wand });
        End(free);
        free.Player2.BaseMana = 10;
        Check(CanPlay(free, Wand), "with no turn asked it can be played at once");
    }

    private static void FullHand()
    {
        var given = new[] { Wand, Orb, Horn, "LOOTA_843" };
        Game plain = Start(given);
        Check(plain.Player2.HandZone.Count == 8 && given.All(id => plain.Player2.HandZone.Any(c => c.Card.Id == id)), "with room, all four are in hand");

        // Small Backpacks draws 2 at the start: 4 + 2 + the wand + two, a free place for the turn's draw, and the last on top of the deck.
        Game full = Start(given, relic: Backpacks);
        Check(full.Player2.HandZone.Count == 9 && given.Take(3).All(id => full.Player2.HandZone.Any(c => c.Card.Id == id)), "nine in hand, the wand among them (" + string.Join(",", full.Player2.HandZone.Select(c => c.Card.Id)) + ")");
        Check(full.Player2.DeckZone.TopCard.Card.Id == "LOOTA_843", "the last goes on top of the deck");
        int top = full.Player2.DeckZone.TopCard.Id;
        Check(!full.PowerHistory.Full.OfType<SabberStoneCore.Kettle.PowerHistoryShowEntity>().Any(s => s.Entity.Id == top), "and nothing shows it");
        Game saved = Game.LoadSnapshot(full.SaveSnapshot());
        foreach (Game game in new[] { full, saved })
        {
            End(game);
            Check(game.Player2.HandZone.Count == 10 && given.All(id => game.Player2.HandZone.Any(c => c.Card.Id == id)), "the first draw brings it: nothing is burned");
            Check(game.Player2.GraveyardZone.Count == 0 && game.Player2.DeckZone.Count == 25 - 6, "no card is lost");
        }

        // More than one too many: they come one a turn, in their order, and the first keeps its place.
        var six = new[] { Wand, Orb, Horn, "LOOTA_843", "LOOTA_814", "LOOTA_830" };
        Game more = Start(six, relic: Backpacks);
        var next = new[] { 1, 2, 3 }.Select(i => more.Player2.DeckZone[more.Player2.DeckZone.Count - i].Card.Id).ToList();
        Check(more.Player2.HandZone.Count == 9 && next.SequenceEqual(six.Skip(3)), "three too many are the next three draws (" + string.Join(",", next) + ")");

        // The player's side is as it was: its hand fills to ten.
        Game player = Start(given, relic: Backpacks, playerHand: true);
        Check(player.Player1.HandZone.Count + player.Player1.GraveyardZone.Count(c => c.Card.Id == "CS2_182") >= 10 && player.Player1.DeckZone.All(c => c.Card.Id == "CS2_182"), "the player's cards never go to the deck");
    }

    // A quiet board, mana for the Orb and little else: a boss that starts with it plays it; with the price at 0 (every other boss) its
    // score does not read the rival's hand at all.
    private static void OrbPriced()
    {
        if (NpcWorldJson.Parser == null) NpcWorldJson.Parser = text => MiniJSON.Json.Deserialize(text);
        SkillCatalog skills = SkillCatalog.Parse(File.ReadAllText("data/npc/skills-v1.json"));
        Check(RunBossPilot.MakesRivalDiscard(Orb), "Orb of Destruction makes the rival discard");
        var others = new[] { Wand, Horn, Backpacks, "LOOTA_843", "LOOTA_827", "LOOTA_838", "DALA_721", "LOOTA_813", "LOOTA_840", "LOOT_998l", "LOOTA_823", "LOOTA_819", "LOOTA_841", "LOOTA_821", "LOOTA_830", "LOOTA_814", "EX1_308" };
        Check(!others.Any(RunBossPilot.MakesRivalDiscard), "no other treasure of the draw does, nor a card that discards its owner's");
        int played = 0, decided = 0;
        foreach (string difficulty in new[] { "easy", "medium", "hard" })
        foreach (int mana in new[] { 3, 4, 6 })
        {
            Game game = Start(new[] { Orb });
            End(game);
            foreach (var card in game.Player2.HandZone.Where(c => c.Card.Id != Orb).ToArray()) game.Player2.HandZone.Remove(card);
            game.Player1.BaseMana = 5;
            game.Player2.BaseMana = mana;
            game.Player2.UsedMana = 0;
            int before = game.Player1.HandZone.Count;
            var encounter = new EncounterSpec { NpcHero = game.Player2.Hero.Card.Id, NpcDeck = game.Player2.DeckZone.Select(c => c.Card.Id).ToArray(),
                NpcHand = new[] { Orb }, PlayerBossesDefeated = 7 };
            var pilot = RunBossPilot.Create(encounter, 11, difficulty, skills, out var profile);
            int decision = 0;
            for (int i = 0; i < 6 && game.CurrentPlayer == game.Player2 && game.State == State.RUNNING; i++)
            {
                var (action, trace) = DungeonRunBossAiProof.DecideBoss(game, pilot, (IGoldenPilotHost)pilot, profile, ref decision);
                Check(trace.Kind != "fallback", "the boss decides with the Orb in hand");
                if (action is PlayCardTask && action.Source.Card.Id == Orb) played++;
                Check(game.Process(action), "its move is accepted");
            }
            decided++;
            if (game.Player1.HandZone.Count < before) Check(game.Player1.BaseMana <= 4, "the Orb takes mana and cards");
        }
        Check(played == decided, "the boss plays the Orb on a quiet board (" + played + " of " + decided + ")");
    }
}
