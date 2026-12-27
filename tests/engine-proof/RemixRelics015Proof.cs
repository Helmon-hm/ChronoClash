using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using static Core2026Proof;
using R = SabberStoneCore.CardSets.Client.Adventures.DungeonRun.RemixTreasures;

// The 0.1.5 relics (RemixRelics015.cs), as the fight starts and after a snapshot; their obvious combinations; and the relics the bosses keep.
internal static class RemixRelics015Proof
{
    private const string Yeti = "CS2_182", Raptor = "CS2_172", Recruit = "CS2_101t", OldStarving = "PVPDR_SCH_Passive36", OldCannibalism = "PVPDR_SCH_Passive19",
        OldStaking = "PVPDR_SCH_Passive34", Satchel = "ULDA_019", DragonAffinity = "PVPDR_SCH_Passive20";

    private static void Check(bool value, string message) => Core2026Proof.Check(value, "remix 0.1.5 relics: " + message);

    private static Game Fight(params string[] loadout) => Fight(loadout, null);

    private static Game Fight(string[] loadout, string[] foe, string deck = Yeti)
    {
        var game = new Game(new GameConfig {
            StartPlayer = 1, Player1HeroClass = CardClass.WARRIOR, Player2HeroCard = Cards.FromId("LOOTA_BOSS_42h"), Player2HeroClass = CardClass.SHAMAN,
            Player1Deck = Enumerable.Repeat(deck, 20).Select(Cards.FromId).ToList(),
            Player2Deck = Enumerable.Repeat("CS2_120", 20).Select(Cards.FromId).ToList(), FormatType = FormatType.FT_WILD,
            Shuffle = false, SkipMulligan = true, History = true, RandomSeed = 1512, SkipCoin = true, Player1Loadout = loadout, Player2Loadout = foe });
        game.StartGame();
        foreach (var p in new[] { game.Player1, game.Player2 })
            while (p.HandZone.Count > 0) p.SetasideZone.Add(p.HandZone.Remove(p.HandZone[0]));
        Mana(game.Player1);
        return game;
    }

    private static Game[] Both(params string[] loadout) => new[] { Fight(loadout), Game.LoadSnapshot(Fight(loadout).SaveSnapshot()) };

    private static void Mana(Controller p) { p.BaseMana = 10; p.UsedMana = 0; }

    private static IPlayable Play(Game game, string id, ICharacter target = null)
    {
        var card = Add(game.CurrentPlayer, id);
        Mana(game.CurrentPlayer);
        game.DeathProcessingAndAuraUpdate();
        Check(game.Process(PlayCardTask.Any(game.CurrentPlayer, card, target)), id + " is played");
        return card;
    }

    private static Minion Put(Controller side, string id, bool ready = false)
    {
        var made = (Minion)Entity.FromCard(side, Cards.FromId(id));
        Generic.SummonBlock(side.Game, made, -1, null);
        Settle(side.Game);
        if (ready) made.IsExhausted = false;
        return made;
    }

    private static void Settle(Game game)
    {
        game.DeathProcessingAndAuraUpdate();
        game.ProcessTasks();
        game.DeathProcessingAndAuraUpdate();
    }

    private static void Kill(params Minion[] minions)
    {
        foreach (var m in minions) m.Destroy();
        Settle(minions[0].Game);
    }

    private static void Attack(Game game, Minion attacker, ICharacter target) =>
        Check(game.Process(MinionAttackTask.Any(attacker.Controller, attacker, target)), attacker.Card.Id + " attacks");

    private static IEnumerable<IPowerHistoryEntry> Rows(Game game) => game.PowerHistory.Last;

    private static void Steal(Controller to, Minion minion)
    {
        minion.Game.TaskQueue.Execute(new ControlTask(EntityType.TARGET), to, to.Hero, minion);
        Settle(minion.Game);
    }

    private static void End(Game game) => Check(game.Process(EndTurnTask.Any(game.CurrentPlayer)), "the turn ends");

    private static int Life(Controller p) => p.Hero.Health + p.Hero.Armor;

    private static string Board(Controller p) => string.Join(",", p.BoardZone.Select(m => m.Card.Id + " " + m.AttackDamage + "/" + m.Health));

    [GroupProof("remix-relics-015")]
    internal static void Run()
    {
        Check(R.RelicIds015.Count == 12 && R.RelicIds015.Distinct().Count() == 12, "twelve faces");
        foreach (string id in R.RelicIds015)
        {
            var card = Cards.FromId(id);
            Check(card != null && card.Type == CardType.SPELL && card.Implemented && StartOfGameRules.HasEffect(card), id + ": a passive treasure the loadout accepts");
        }
        Armory(); Hound(); Vanguard(); Blessing(); Shadows(); Reach(); Vengeance(); Scars(); Forms(); FormsOfRunCards(); Starving(); Cannibalism(); Staking();
        Banner(); Combinations(); BossesKeepTheirs(); Together();
        Console.WriteLine("PASS remix 0.1.5 relics: all twelve and Illidari Banner, live and after a snapshot, together, and the bosses' own unchanged");
    }

    private static void Armory()
    {
        foreach (var game in Both(R.EndlessArmory))
        {
            var p = game.Player1;
            var axe = Add(p, "CS2_106"); var yeti = Add(p, Yeti); var theirs = Add(game.Player2, "CS2_106");
            game.DeathProcessingAndAuraUpdate();
            Check(axe.Cost == 1 && yeti.Cost == 4 && theirs.Cost == theirs.Card.Cost, "Endless Armory: your weapons cost (1) (" + axe.Cost + ")");
            Check(game.Process(PlayCardTask.Any(p, axe)), "the axe is played");
            Check(p.Hero.Weapon == axe && p.GraveyardZone.Count == 0, "Endless Armory: equipping one brings no other");
            p.Hero.Weapon.Destroy();
            Settle(game);
            Check(p.Hero.Weapon != null && p.Hero.Weapon != axe, "Endless Armory: another weapon when it breaks");
            var second = p.Hero.Weapon;
            Play(game, "CS2_106");
            Check(p.Hero.Weapon.Card.Id == "CS2_106" && p.Hero.Weapon != second, "Endless Armory: a replaced weapon brings none, and the new one stays");
        }
    }

    private static void Hound()
    {
        foreach (var game in Both(R.HoundAtHeel))
        {
            var p = game.Player1;
            var yeti = Put(p, Yeti, true); var first = Put(p, Raptor, true); var second = Put(p, Raptor, true);
            Attack(game, yeti, game.Player2.Hero);
            Check(p.BoardZone.Count == 3, "Hound at Heel: not for a Yeti");
            Attack(game, first, game.Player2.Hero);
            var hound = p.BoardZone.FirstOrDefault(m => m.Card.Id == R.HeelHound);
            Check(p.BoardZone.Count == 4 && hound != null && hound.AttackDamage == 1 && hound.Health == 1 && hound.IsRush && hound.IsRace(Race.BEAST), "Hound at Heel: a 1/1 Hound with Rush (" + Board(p) + ")");
            Attack(game, second, game.Player2.Hero);
            Check(p.BoardZone.Count == 4, "Hound at Heel: the first of the turn only");
            End(game); End(game);
            Attack(game, first, game.Player2.Hero);
            Check(p.BoardZone.Count == 5, "Hound at Heel: again the next turn");
        }
    }

    private static void Vanguard()
    {
        foreach (var game in Both(R.SilverVanguard))
        {
            var p = game.Player1;
            var yeti = Put(p, Yeti); var first = Put(p, Recruit); var second = Put(p, Recruit); var theirs = Put(game.Player2, Recruit);
            Check(first.HasDivineShield && first.IsRush && !yeti.HasDivineShield && !second.HasDivineShield && !second.IsRush && !theirs.HasDivineShield,
                "Silver Vanguard: your first Recruit of the turn");
            End(game); End(game);
            Check(Put(p, Recruit).HasDivineShield, "Silver Vanguard: again the next turn");
        }
    }

    private static void Blessing()
    {
        foreach (var game in Both(R.SharedBlessing))
        {
            var p = game.Player1;
            var one = Put(p, Yeti);
            Play(game, "CS2_092", one);   // Blessing of Kings: +4/+4
            Check(one.AttackDamage == 8 && one.Health == 9, "Shared Blessing: alone, nothing more (" + Board(p) + ")");
            var two = Put(p, Yeti); var theirs = Put(game.Player2, Yeti);
            Play(game, "CS2_092", theirs);
            Check(one.AttackDamage == 8 && two.AttackDamage == 4 && theirs.AttackDamage == 8, "Shared Blessing: not for a buff on an enemy");
            Play(game, "CS2_092", one);
            Check(one.AttackDamage == 12 && two.AttackDamage == 6 && two.Health == 7, "Shared Blessing: the other one +2/+2, and only it (" + Board(p) + ")");
            Play(game, "CS2_092", one);
            Check(one.AttackDamage == 16 && two.AttackDamage == 6, "Shared Blessing: once a turn");
            End(game); End(game);
            Play(game, "CS2_092", one);
            Check(two.AttackDamage == 8, "Shared Blessing: again the next turn");
        }
    }

    private static void Shadows()
    {
        foreach (var game in Both(R.FromTheShadows))
        {
            var p = game.Player1;
            var yeti = Put(p, Yeti, true); var one = Put(p, "EX1_010", true); var two = Put(p, "EX1_010", true);   // Worgen Infiltrator
            Attack(game, yeti, game.Player2.Hero);
            Check(p.HandZone.Count == 0, "From the Shadows: not without Stealth");
            Attack(game, one, game.Player2.Hero);
            Check(p.HandZone.Count == 1 && !one.HasStealth, "From the Shadows: a card (" + p.HandZone.Count + ")");
            Attack(game, two, game.Player2.Hero);
            Check(p.HandZone.Count == 1, "From the Shadows: once a turn");
        }
    }

    private static void Reach()
    {
        foreach (var game in Both(R.StormcallersReach))
        {
            var p = game.Player1; var foe = game.Player2;
            var a = Put(foe, Yeti); var b = Put(foe, Yeti); var mine = Put(p, Yeti);
            int before = Life(foe);
            int Hurt() => a.Damage + b.Damage + before - Life(foe);
            Play(game, "CS2_029", foe.Hero);   // Fireball
            before = Life(foe);
            Check(Hurt() == 0, "Stormcaller's Reach: not for a Fire spell");
            Play(game, "EX1_169");   // Innervate, Nature
            Check(Hurt() == 2 * R.ReachDamage && new[] { a.Damage, b.Damage, before - Life(foe) }.Max() == R.ReachDamage && mine.Damage == 0 && p.Hero.Damage == 0,
                "Stormcaller's Reach: 2 to two different enemies (" + a.Damage + "," + b.Damage + "," + (before - Life(foe)) + ")");
            Play(game, "EX1_169");
            Check(Hurt() == 2 * R.ReachDamage, "Stormcaller's Reach: once a turn");
        }
    }

    private static void Vengeance()
    {
        foreach (var game in Both(R.ImpishVengeance))
        {
            var p = game.Player1; var foe = game.Player2;
            int before = Life(foe);
            Kill(Put(p, Yeti)); Kill(Put(foe, "CS2_059"));   // Blood Imp
            Check(Life(foe) == before, "Impish Vengeance: only your Imps");
            Kill(Put(p, "CS2_059"), Put(p, "CS2_059"));
            Check(before - Life(foe) == 2 * R.VengeanceDamage, "Impish Vengeance: 2 for each (" + (before - Life(foe)) + ")");
        }
    }

    private static void Scars()
    {
        foreach (var game in Both(R.BattleScars))
        {
            var p = game.Player1;
            var one = Put(p, Yeti); var theirs = Put(game.Player2, Yeti); var dying = Put(p, Raptor); var shielded = Put(p, Recruit);
            shielded.HasDivineShield = true;
            void Hit(int amount, params Minion[] who) { foreach (var m in who) Generic.DamageCharFunc(p.Hero, m, amount, false); Settle(game); }
            Hit(1, one, theirs, shielded);
            Check(one.AttackDamage == 5 && theirs.AttackDamage == 4 && shielded.AttackDamage == 1, "Battle Scars: +1 Attack for yours, nothing for a hit on the shield (" + Board(p) + ")");
            Hit(1, one); Hit(1, one);
            Check(one.AttackDamage == 7, "Battle Scars: each hit on its own (" + one.AttackDamage + ")");
            Hit(9, dying);
            Check(dying.Zone == p.GraveyardZone && one.AttackDamage == 7, "Battle Scars: nothing for a minion that dies");
        }
    }

    private static readonly Race[] SomeTypes = { Race.BEAST, Race.DEMON, Race.DRAGON, Race.MECHANICAL, Race.MURLOC, Race.PIRATE, Race.TOTEM, Race.UNDEAD, Race.NAGA, Race.ELEMENTAL };

    private static bool Every(IPlayable minion) => SomeTypes.All(r => minion.Card.IsRace(r));

    private static void Forms()
    {
        foreach (var game in Both(R.ManyForms))
        {
            var p = game.Player1; var foe = game.Player2;
            Check(p.DeckZone.OfType<Minion>().Any() && p.DeckZone.OfType<Minion>().All(Every), "Elixir of Many Forms: the deck");
            Check(foe.DeckZone.OfType<Minion>().All(m => !Every(m)), "Elixir of Many Forms: not the enemy's");
            var held = Add(p, Yeti); var made = Put(p, Yeti); var theirs = Put(foe, Yeti);
            Check(Every(held) && Every(made) && !Every(theirs), "Elixir of Many Forms: the hand and what is made later");
            Check(made.AttackDamage == 4 && made.Health == 5 && made.Card.Id == Yeti && made.Card.Name == Cards.FromId(Yeti).Name, "Elixir of Many Forms: the same card otherwise");
            Check(Rows(game).OfType<PowerHistoryFullEntity>().Any(e => e.Entity.Id == made.Id && e.Entity.Tags.Any(t => t.Key == GameTag.CARDRACE && t.Value == (int)Race.ALL)),
                "Elixir of Many Forms: the client is told the type");
            Generic.ChangeEntityBlock(p, made, Cards.FromId("CS2_200"), true);
            Check(made.Card.Id == "CS2_200" && Every(made), "Elixir of Many Forms: a transformed one");
            theirs.IsExhausted = true;
            Play(game, "CS1_113", theirs);   // Mind Control
            Check(theirs.Controller == p && Every(theirs), "Elixir of Many Forms: one you take");
            Steal(foe, theirs);
            Check(theirs.Controller == foe && !Every(theirs) && ReferenceEquals(theirs.Card, Cards.FromId(Yeti)), "Elixir of Many Forms: one you lose is as printed");
        }
        // The rules that ask for a type see it.
        var dragons = Fight(R.ManyForms, R.HoundAtHeel);
        Attack(dragons, Put(dragons.Player1, Yeti, true), dragons.Player2.Hero);
        Check(dragons.Player1.BoardZone.Any(m => m.Card.Id == R.HeelHound), "Elixir of Many Forms: a Yeti calls the Hound");
        var cheap = Fight(R.ManyForms, DragonAffinity); var plain = Fight(DragonAffinity);
        var a = Add(cheap.Player1, Yeti); var b = Add(plain.Player1, Yeti);
        cheap.DeathProcessingAndAuraUpdate(); plain.DeathProcessingAndAuraUpdate();
        Check(b.Cost == 4 && a.Cost < 4, "Elixir of Many Forms: a Yeti is a Dragon for Dragon Affinity (" + a.Cost + ")");
    }

    // A golden and an affixed card stay what they were, with every type.
    private static void FormsOfRunCards()
    {
        var game = Fight(R.ManyForms);
        var golden = RunAffixes.Golden(Cards.FromId(Yeti));
        var made = (Minion)Entity.FromCard(game.Player1, golden);
        Generic.SummonBlock(game, made, -1, null);
        Settle(game);
        Check(Every(made) && RunAffixes.IsGolden(made) && made.AttackDamage == golden.ATK && made.Health == golden.Health, "Elixir of Many Forms: a golden card stays golden (" + made.AttackDamage + "/" + made.Health + ")");
        var back = Game.LoadSnapshot(game.SaveSnapshot());
        var same = back.Player1.BoardZone.First(m => m.Id == made.Id);
        Check(Every(same) && RunAffixes.IsGolden(same), "Elixir of Many Forms: also after a snapshot");
        Steal(back.Player2, same);
        Check(!Every(same) && same.AttackDamage == golden.ATK, "Elixir of Many Forms: and printed again when lost after it");
    }

    private static void Starving()
    {
        foreach (var game in Both(R.Starving))
        {
            var p = game.Player1;
            Kill(Put(p, Yeti)); Kill(Put(game.Player2, Raptor));
            Check(p.HandZone.Count == 0, "Starving: only your Beasts");
            Kill(Put(p, Raptor), Put(p, Raptor));
            Check(p.HandZone.Count == 1, "Starving: one card a turn (" + p.HandZone.Count + ")");
            End(game);
            Kill(Put(p, Raptor), Put(p, Raptor));
            Check(p.HandZone.Count == 2, "Starving: and one in the enemy's turn (" + p.HandZone.Count + ")");
        }
    }

    private static void Cannibalism()
    {
        foreach (var game in Both(R.Cannibalism))
        {
            var p = game.Player1;
            Kill(Put(p, Yeti));
            var stays = Put(p, Raptor); var dies = Put(p, Yeti); var theirs = Put(game.Player2, Yeti);
            Play(game, "CS2_092", dies);   // +4/+4: an 8/9
            Kill(dies);
            Check(stays.AttackDamage == 3 + 8 && stays.Health == 2 && theirs.AttackDamage == 4, "Cannibalism: the Attack it had when it died, and no Health; the one that died alone did not use it (" + Board(p) + ")");
            Kill(Put(p, Yeti));
            Check(stays.AttackDamage == 11, "Cannibalism: once a turn");
            End(game);
            Kill(Put(p, "NEW1_009"));
            Kill(Put(p, Yeti));
            Check(stays.AttackDamage == 15, "Cannibalism: also in the enemy's turn; one with no Attack does not use it (" + Board(p) + ")");
        }
    }

    // Ethereal Conjurer, answered with its first offer: how many of the three came to the hand.
    private static int Discover(Game game)
    {
        var p = game.Player1;
        while (p.HandZone.Count > 0) p.SetasideZone.Add(p.HandZone.Remove(p.HandZone[0]));
        Play(game, "LOE_003");
        Check(p.Choice != null, "a Discover is open");
        var offered = p.Choice.Choices.Select(id => game.IdEntityDic[id].Card.Id).ToList();
        Check(game.Process(ChooseTask.Pick(p, p.Choice.Choices[0])), "the pick is accepted");
        var got = p.HandZone.Select(c => c.Card.Id).ToList();
        Check(got.Contains(offered[0]) && got.All(offered.Contains) && got.Distinct().Count() == got.Count, "the pick and other offers, none twice (" + string.Join(",", got) + ")");
        return got.Count;
    }

    private static void Staking()
    {
        foreach (var game in Both(R.StakingAClaim))
        {
            Check(Discover(game) == 2, "Staking A Claim: the pick and another offer");
            Check(Discover(game) == 1, "Staking A Claim: the first Discover of the turn only");
            End(game); End(game);
            Check(Discover(game) == 2, "Staking A Claim: again the next turn");
        }
        foreach (var game in Both(R.StakingAClaim, Satchel))
        {
            Check(Discover(game) == 3, "Staking A Claim with Explorer's Satchel: all three");
            Check(Discover(game) == 2, "then the Satchel's alone");
        }
    }

    private static void Banner()
    {
        foreach (var game in Both(R.IllidariBanner))
        {
            var p = game.Player1;
            Play(game, Yeti);
            Check(p.BoardZone.Count == 1, "Illidari Banner: not for one played from the hand");
            Put(game.Player2, Yeti);
            Check(game.Player2.BoardZone.Count == 1, "Illidari Banner: not the enemy's");
            Put(p, Raptor);
            Check(p.BoardZone.Count(m => m.Card.Id == Raptor) == 2, "Illidari Banner: a copy, and none of the copy (" + Board(p) + ")");
            Put(p, Raptor);
            Check(p.BoardZone.Count(m => m.Card.Id == Raptor) == 3, "Illidari Banner: the first of the turn only");
        }
    }

    private static void Combinations()
    {
        // The Hound is a summon: the Banner copies it, and the copy calls nothing.
        foreach (var game in Both(R.IllidariBanner, R.HoundAtHeel))
        {
            var p = game.Player1;
            Play(game, Raptor);
            var beast = p.BoardZone[0]; beast.IsExhausted = false;
            Attack(game, beast, game.Player2.Hero);
            Check(p.BoardZone.Count(m => m.Card.Id == R.HeelHound) == 2, "the Banner copies the Hound once (" + Board(p) + ")");
        }
        // Many Deathrattles at once: Cannibalism feeds one, Soul Cage hits for each.
        foreach (var game in Both(R.Cannibalism, "RLK_214t"))
        {
            var p = game.Player1; int before = Life(game.Player2);
            var stays = Put(p, Yeti);
            Kill(Put(p, "EX1_096"), Put(p, "EX1_096"));   // Loot Hoarder 2/1
            Check(before - Life(game.Player2) == 2 * R.CageDamage && stays.AttackDamage == 6 && stays.Health == 5, "Cannibalism and Soul Cage (" + Board(p) + ")");
        }
        // The Paladin ones: a Recruit's shield is no buff, and the +2/+2 shares nothing more.
        foreach (var game in Both(R.SilverVanguard, R.SharedBlessing, R.Cannibalism))
        {
            var p = game.Player1;
            var a = Put(p, Recruit); var b = Put(p, Recruit);
            Check(a.HasDivineShield && a.AttackDamage == 1 && b.AttackDamage == 1, "a Recruit's shield shares nothing");
            Play(game, "CS2_092", a);
            Check(a.AttackDamage == 5 && b.AttackDamage == 3, "one +2/+2 (" + Board(p) + ")");
            End(game);
            Kill(a);
            Check(b.AttackDamage == 3 + 5, "Cannibalism's buff has no other to share with (" + Board(p) + ")");
        }
        // A buff that hurts nobody: Battle Scars does not feed on Shared Blessing.
        foreach (var game in Both(R.BattleScars, R.SharedBlessing))
        {
            var p = game.Player1;
            var a = Put(p, Yeti); var b = Put(p, Yeti);
            Generic.DamageCharFunc(p.Hero, a, 1, false); Settle(game);
            Check(a.AttackDamage == 5 && b.AttackDamage == 6 && b.Health == 7, "Battle Scars is a buff once (" + Board(p) + ")");
        }
    }

    // What the player no longer gets works as before for whoever has it: a boss, or a saved run.
    private static void BossesKeepTheirs()
    {
        var starving = Fight(null, new[] { OldStarving });
        var foe = starving.Player2;
        Kill(Put(foe, Raptor));
        Check(foe.HandZone.Count == 0, "the bosses' Starving: nothing in your turn");
        End(starving);
        int held = foe.HandZone.Count;
        Kill(Put(foe, Raptor), Put(foe, Raptor));
        Check(foe.HandZone.Count == held + 1, "the bosses' Starving: one card in their own");
        foreach (string id in new[] { "LOOTA_818", "GILA_607", "PVPDR_BAR_Passive24", "DALA_706", OldStarving, OldCannibalism, OldStaking, "PVPDR_SCH_Passive10" })
        {
            var card = Cards.FromId(id);
            Check(card.Implemented && StartOfGameRules.HasEffect(card), id + ": still in the engine");
            Fight(new[] { id }, new[] { id });
        }
        // Theirs next to yours: the boss has no Elixir, so its minions keep their types.
        var both = Fight(new[] { R.Starving, R.Cannibalism }, new[] { OldStarving, OldCannibalism });
        Put(both.Player1, Raptor); Put(both.Player2, Raptor);
        Kill(Put(both.Player1, Raptor), Put(both.Player2, Raptor));
        Check(both.Player1.HandZone.Count == 1, "yours and theirs at once");
    }

    // Every one at once, over whole turns: it must end, and a snapshot must hold it.
    private static void Together()
    {
        var all = R.RelicIds015.Concat(new[] { R.IllidariBanner, "RLK_214t", Satchel }).ToArray();
        var game = Fight(all, null, Raptor);
        for (int turn = 0; turn < 12 && game.State == State.RUNNING; turn++)
        {
            var p = game.CurrentPlayer;
            Mana(p);
            for (int i = 0; i < 25 && game.State == State.RUNNING && game.CurrentPlayer == p; i++)
            {
                var options = p.Options();
                var option = options[(i * 7 + turn) % options.Count];
                if (option is EndTurnTask) break;
                if (!game.Process(option)) break;
            }
            if (game.State != State.RUNNING) break;
            if (p.Choice != null) game.Process(ChooseTask.Pick(p, p.Choice.Choices[0]));
            End(game);
            Check(game.Player1.BoardZone.Count <= 7 && game.PowerHistory.Last.Count < 5000, "a bounded turn");
            game = Game.LoadSnapshot(game.SaveSnapshot());
        }
    }
}
