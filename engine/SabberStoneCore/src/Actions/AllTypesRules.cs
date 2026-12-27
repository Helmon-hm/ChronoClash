using System.Linq;
using System.Runtime.CompilerServices;
using SabberStoneCore.CardSets.Client.Adventures.DungeonRun;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>"Your minions have all minion types" (the relic Elixir of Many Forms). The minion plays a copy of its card whose type is
    /// "All": every rule that asks for a type reads it from the card, so it holds in the deck, the hand, the board and the graveyard,
    /// for the minions made later too (Entity.Create, Generic.ChangeEntity) and only while they are that player's.</summary>
    internal static class AllTypesRules
    {
        // One copy per card, so two copies of a card stay one definition.
        private static readonly ConditionalWeakTable<Card, Card> Made = new ConditionalWeakTable<Card, Card>();
        private static readonly ConditionalWeakTable<Card, Card> Printed = new ConditionalWeakTable<Card, Card>();

        /// <summary>The card a minion of this player plays.</summary>
        internal static Card For(Controller owner, Card card)
        {
            if (card == null || card.Type != CardType.MINION) return card;
            if (RemixTreasures.HaveAllTypes(owner)) return card.IsRace(Race.ALL) ? card : Made.GetValue(card, Make);
            return card.IsRace(Race.ALL) ? AsPrinted(card) : card;
        }

        /// <summary>The relic's Start of Game: the minions its player already has.</summary>
        internal static void Start(Controller owner)
        {
            foreach (var minion in owner.DeckZone.Concat(owner.HandZone).Concat(owner.BoardZone).OfType<Minion>().ToList())
            {
                Card card = For(owner, minion.Card);
                if (ReferenceEquals(card, minion.Card)) continue;
                Generic.ReleaseZoneAuras(minion);
                Wear(minion, card);
                Generic.OfferZoneAuras(minion);
            }
        }

        /// <summary>A minion that changes sides takes or loses the types (Entity.Controller).</summary>
        internal static void ChangedSides(Minion minion)
        {
            Card card = For(minion.Controller, minion.Card);
            if (!ReferenceEquals(card, minion.Card)) Wear(minion, card);
        }

        private static void Wear(Minion minion, Card card)
        {
            Card old = minion.Card;
            var game = minion.Game;
            game.Facts.AdmitDefinition(card);
            minion.Card = card;
            // Only where the client already shows the card: a deck's cards arrive with their types.
            int zone = minion[GameTag.ZONE];
            if (!game.History || zone != (int)Zone.HAND && zone != (int)Zone.PLAY) return;
            foreach (var tag in Card.AdditionalRaceTags.Keys.Append(GameTag.CARDRACE))
                if (old[tag] != card[tag]) game.PowerHistory.Add(PowerHistoryBuilder.TagChange(minion.Id, tag, card[tag]));
        }

        private static Card Make(Card card)
        {
            var made = RunAffixes.SameVariant(card, card.Clone());
            made.SetPrintedRaces(Race.ALL);
            Printed.Add(made, card);
            return made;
        }

        private static Card AsPrinted(Card card)
        {
            if (Printed.TryGetValue(card, out Card printed)) return printed;
            // A snapshot rebuilds the copy without this table: its types are those of the catalogue's card. A composed minion of all
            // types (Creation of an Amalgam) is not one of these copies.
            Card known = Cards.FromId(card.Id);
            if (ReferenceEquals(known, card) || known.IsRace(Race.ALL) || card[GameTag.MODULAR_ENTITY_PART_1] != 0) return card;
            return Printed.GetValue(card, copy => {
                var made = RunAffixes.SameVariant(copy, copy.Clone());
                made.SetPrintedRaces(known.GetRawRace(), known.Races.Where(r => r != known.GetRawRace()).ToArray());
                return made;
            });
        }
    }
}
