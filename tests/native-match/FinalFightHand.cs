using System;
using System.Collections.Generic;
using System.Linq;
using PegasusGame;
using SabberStoneCore.Enums;
using EngineZone = SabberStoneCore.Enums.Zone;

internal static partial class Program
{
    // The final boss's treasures (plugin/Runs/RunFinalFight.cs) through real SendHistory: each reaches the client as a card back that
    // joins the boss's hand after the opening MAIN_READY, or goes to its deck when Small Backpacks left no room; no row names it or
    // carries the turn it waits for.
    private static void FinalFightHand()
    {
        string[] hand = { "LOOTA_806", "LOOTA_811", "LOOTA_837", "LOOTA_814" };
        foreach (bool full in new[] { false, true })
        {
            var encounter = new EncounterSpec {
                PlayerHero = "HERO_08", PlayerDeck = MageRunDeck.Split(','), PlayerStartingHealth = 30, NpcHero = "LOOTA_BOSS_18h", NpcDeck = GiantRatDeck.Split(','),
                NpcHand = hand, NpcHandFromTurn = new Dictionary<string, int> { ["LOOTA_806"] = 3, ["LOOTA_837"] = 3 },
                NpcLoadout = full ? new[] { "LOOTA_804" } : null, NpcCoin = false, FirstPlayer = 1, MissionId = 2663,
            };
            var capture = new Capture();
            var match = new NativeMatch(capture.Send, "warrior", "warrior", 4242) {
                Encounter = encounter, DebugScenario = DebugScenario.Parse("humanSeat=first"), BotTrace = _ => { },
            };
            match.Start();
            match.SendChoices(capture.Last<EntityChoices>(17).Id, new List<int>());
            var game = match.Game;
            var boss = game.Player2;
            string at = full ? "final fight, full hand: " : "final fight: ";
            var cards = hand.Select(id => boss.HandZone.Concat(boss.DeckZone).Single(c => c.Card.Id == id)).ToList();
            Check(boss.HandZone.Count == (full ? 9 : 8) && boss.HandZone.Contains(cards[0]), at + "the boss holds " + boss.HandZone.Count + " cards, the wand among them");
            Check(full == (boss.DeckZone.Count > 0 && boss.DeckZone.TopCard == cards[3]), at + "only a full hand sends one to the deck");
            var history = NativeHistory(capture);
            int ready = history.FindIndex(row => row.HasTagChange && row.TagChange.Entity == game.Id && row.TagChange.Tag == (int)GameTag.STEP
                && row.TagChange.Value == (int)Step.MAIN_READY);
            foreach (var card in cards)
            {
                foreach (var shown in history.Select(row => row.HasFullEntity ? row.FullEntity : row.HasShowEntity ? row.ShowEntity : null).Where(e => e != null && e.Entity == card.Id))
                    Check(string.IsNullOrEmpty(shown.Name) && shown.Tags.All(t => t.Name != 34728 && t.Name != (int)GameTag.COST && t.Name != (int)GameTag.CREATOR_DBID), at + card.Card.Id + " is a card back (" + shown.Name + ")");
                var zone = card.Zone.Type;
                int moved = history.FindLastIndex(row => HistoryEntityOf(row) == card.Id && (row.HasTagChange && row.TagChange.Tag == (int)GameTag.ZONE && row.TagChange.Value == (int)zone
                    || row.HasShowEntity && SnapshotTag(row.ShowEntity, GameTag.ZONE) == (int)zone || row.HasHideEntity && row.HideEntity.Zone == (int)zone));
                Check(ready >= 0 && moved > ready, at + card.Card.Id + " goes to " + zone + " after the opening MAIN_READY (row " + moved + ", MAIN_READY " + ready + ")");
            }
            Check(!history.Any(row => row.HasTagChange && row.TagChange.Tag == 34728), at + "the turn a card waits for is never sent");
        }
        Console.WriteLine("PASS final fight: the boss's treasures reach the client as card backs, in its hand or its deck");
    }
}
