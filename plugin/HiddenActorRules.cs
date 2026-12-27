// A set-aside minion keeps its board actor, hidden, where it stood. Client-free.
// Card.DoNullZoneVisuals turns the actor's spells off and hides its body, but Card.OnTagChanged answers any STEALTH change of a
// Taunt minion with Actor.ActivateTaunt and does not look at whether the actor is shown. The spells hang from the actor, not from
// the hidden body, so an empty Taunt frame appears on the board. A Rewind does it every time: the client counts an explicit
// STEALTH=0 in a snapshot as a change (RewindGameSpellController.FilterPowerTaskList), and every snapshot carries it.
internal static class HiddenActorRules
{
    // An actor of no card (history, big card) or of a card in a zone is the client's business; a return to the board starts its
    // spells again once the card is in its new zone.
    internal static bool MayShowTaunt(bool actorShown, bool hasCard, bool cardInZone) => actorShown || !hasCard || cardInZone;
}
