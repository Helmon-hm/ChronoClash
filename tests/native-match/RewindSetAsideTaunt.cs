using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using PegasusGame;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Minion = SabberStoneCore.Model.Entities.Minion;

internal static partial class Program
{
    // An empty Taunt frame stayed on the board after a Rewind: a Taunt minion had been set aside (carried off by another minion), and
    // the client restarts the Taunt of every Taunt minion whose snapshot carries STEALTH. ClientBridge.SkipHiddenTaunt stops
    // it (HiddenActorRules); this pins both halves of the cause, so a client or a transport that changes is noticed.
    private static void RewindSetAsideTaunt()
    {
        using (var pe = new PEReader(File.OpenRead("references/game/Assembly-CSharp.dll")))
        {
            var metadata = pe.GetMetadataReader();
            List<string> Calls(string type, string method) => metadata.TypeDefinitions.Select(metadata.GetTypeDefinition)
                .Single(t => metadata.GetString(t.Name) == type && metadata.GetString(t.Namespace) == "" && t.GetDeclaringType().IsNil)
                .GetMethods().Select(metadata.GetMethodDefinition).Where(m => metadata.GetString(m.Name) == method)
                .SelectMany(m => IlCalls.Calls(pe.GetMethodBody(m.RelativeVirtualAddress).GetILBytes(), metadata)).ToList();
            var changed = Calls("Card", "OnTagChanged");
            Check(changed.Contains("Actor.ActivateTaunt") && !Calls("Actor", "ActivateTaunt").Any(call => call == "Actor.IsShown" || call == "Card.GetZone"),
                "the client restarts Taunt on a tag change without looking at the actor's state");
            Check(Calls("RewindGameSpellController", "FilterPowerTaskList").Contains("EntityBase.HasTag"), "the client's Rewind compares a snapshot's tag with HasTag");
        }

        var capture = new Capture();
        var scenario = DebugScenario.Parse("humanSeat=first\nhumanMana=10");
        var match = new NativeMatch(capture.Send, "mage", "mage", 8427) { DebugScenario = scenario, StartingPlayer = scenario.FirstPlayer };
        match.Start();
        match.SendChoices(capture.Last<EntityChoices>(17).Id, new List<int>());
        var game = match.Game;
        var me = game.Player1;
        var minion = (Minion)SabberStoneCore.Model.Entities.Entity.FromCard(me, Cards.FromId("CS2_179"));
        me.BoardZone.Add(minion);
        FlushFieldHistory(match);
        Check(ChoiceWireTag(capture, minion.Id, (int)GameTag.TAUNT) == 1 && ChoiceWireTag(capture, minion.Id, (int)GameTag.ZONE) == (int)SabberStoneCore.Enums.Zone.PLAY,
            "set-aside Taunt: the client has it on the board");
        me.SetasideZone.Add(me.BoardZone.Remove(minion));
        FlushFieldHistory(match);

        me.Hero.Card = Cards.FromId("HERO_03");
        ImbueRules.Imbue(me, me.Hero);
        FlushFieldHistory(match);
        typeof(NativeMatch).GetMethod("SendHumanOptions", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(match, null);
        var options = capture.Last<AllOptions>(14);
        int play = options.Options.FindIndex(o => o.MainOption?.Id == match.WireReturnId(me.Hero.HeroPower.Id));
        Check(play >= 0, "set-aside Taunt: Blessing of the Bronze offered");
        match.SendOption(options.Id, play, 0, -1, 0);
        Check(game.Rewind != null, "set-aside Taunt: Rewind offered");
        int held = ChoiceWireTag(capture, minion.Id, (int)GameTag.STEALTH);
        int before = capture.HistorySnapshots().Count();
        match.SendChoices(capture.Last<EntityChoices>(17).Id, new List<int> { game.Rewind.RewindEntityId });
        var full = capture.HistorySnapshots().Skip(before).SelectMany(history => history.List).Single(row => row.HasFullEntity && row.FullEntity.Entity == minion.Id).FullEntity;
        int Tag(GameTag tag) => full.Tags.FirstOrDefault(item => item.Name == (int)tag)?.Value ?? -1;
        Check(Tag(GameTag.ZONE) == (int)SabberStoneCore.Enums.Zone.SETASIDE && Tag(GameTag.TAUNT) == 1, "set-aside Taunt: the Rewind restores it out of play, with Taunt");
        Check(held == 0 && Tag(GameTag.STEALTH) == 0, "set-aside Taunt: its snapshot says STEALTH=0, which the client takes for a change");
        Check(!HiddenActorRules.MayShowTaunt(false, true, false), "set-aside Taunt: the hidden actor does not answer it");
        Console.WriteLine("PASS Rewind with a set-aside Taunt minion: the client would restart its Taunt frame; the hidden actor is guarded");
    }
}
