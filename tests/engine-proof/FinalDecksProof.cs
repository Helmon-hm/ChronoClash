using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using static Core2026Proof;

internal static partial class MonsterHuntHeroesProof
{
    // Cards the final bosses' decks of Madness bring in (remix/bosses/finals.json "madness") that no other group plays.
    [GroupProof("final-decks")]
    internal static void FinalDecks()
    {
        const string Yeti = "CS2_182", Shelves = "TOY_714", Dragon = "NEW1_023";
        foreach (int dragons in new[] { 0, 1, 3 })
        {
            var game = HeroFight("BRMA17_3H", startingBoard: new[] { Yeti }, p2Board: new[] { Yeti, "CS2_231" }, wildPool: true);
            Controller me = game.Player1, foe = game.Player2;
            for (int i = 0; i < dragons; i++) Generic.DrawCard(me, Cards.FromId(Dragon));
            Generic.DrawCard(me, Cards.FromId(Yeti));
            Check(Cards.FromId(Dragon).IsRace(Race.DRAGON), "the held card is a Dragon");
            int hero = foe.Hero.Health, own = me.BoardZone[0].Health;
            Play(game, me, Shelves);
            Check(foe.BoardZone.Count == 1 && foe.BoardZone[0].Health == 5 - 1 - dragons, "Fly Off the Shelves: 1 damage to enemy minions and once more for each Dragon in hand (" + dragons + ")");
            Check(foe.Hero.Health == hero && me.BoardZone[0].Health == own, "Fly Off the Shelves: only enemy minions");
        }
    }
}
