using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    // A run's final boss starts with treasures in hand, and some wait: the player first gets turns to build a board
    // (GameConfig.Player2StartingHandFromTurn). A card marked so cannot be played before that turn of its owner's, whoever pilots it, so
    // the boss's search never plans on it either. The mark is a private tag on the card (BossRules' internal range, never sent to the
    // client), so a snapshot or a search copy carries it. The player who takes the card is not held back.
    public static class RunHeldCardRules
    {
        internal const GameTag FromTurn = (GameTag)34728;
        internal static bool IsInternalTag(GameTag tag) => tag == FromTurn;

        // TurnsTaken counts the turn under way: on the boss's first turn it is 1.
        internal static bool Holds(IPlayable card)
        {
            int turn = card[FromTurn];
            return turn > 0 && card.Controller == card.Game.Player2 && card.Game.HistoryFacts.Query.TurnsTaken(card.Controller.Id) < turn;
        }
    }
}
