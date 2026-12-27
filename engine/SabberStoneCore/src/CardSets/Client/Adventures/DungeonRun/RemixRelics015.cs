using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.Client.Sets;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Loader;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Events;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using static SabberStoneCore.CardSets.Client.Adventures.DungeonRun.DalaranHeistTreasures;
using static SabberStoneCore.CardSets.Client.Adventures.DungeonRun.DungeonRunTreasures;
using EnchantmentEntity = SabberStoneCore.Model.Entities.Enchantment;

namespace SabberStoneCore.CardSets.Client.Adventures.DungeonRun
{
    // The 0.1.5 relics (the user, 26/12: the class relics gone over class by class). All are the player's only. Three of them
    // (Starving, Cannibalism, Staking A Claim) are the player's new version of a relic the bosses and the saved runs keep as it was.
    internal static partial class RemixTreasures
    {
        // Face ids, by the list number (relics.json).
        internal const string EndlessArmory = "PVPDR_SCH_Passive16", HoundAtHeel = "BRMC_95h", SilverVanguard = "FB_Champs_LOOT_333",
            SharedBlessing = "PVPDR_AV_Passive15", FromTheShadows = "BCON_016", StormcallersReach = "TB_SPT_DPromoSpell1",
            ImpishVengeance = "PVPDR_AV_Passive17", BattleScars = "PVPDR_AV_Passive33", ManyForms = "PVPDR_AV_Passive21",
            Starving = "PVPDR_SCH_Passive22", Cannibalism = "PVPDR_SCH_Passive24", StakingAClaim = "PVPDR_BAR_Passive07";

        // In list order (#181 to #192).
        public static readonly IReadOnlyList<string> RelicIds015 = new[] {
            EndlessArmory, HoundAtHeel, SilverVanguard, SharedBlessing, FromTheShadows, StormcallersReach, ImpishVengeance, BattleScars, ManyForms,
            Starving, Cannibalism, StakingAClaim };

        private const string ArmoryEnchant = "PVPDR_SCH_Passive16e2", HoundEnchant = "PVPDR_BAR_Passive10e1", RecruitEnchant = "PVPDR_BAR_Passive28e1",
            BlessingEnchant = "PVPDR_AV_Passive15e1", BlessingBuff = "TOT_030t2e", ShadowsEnchant = "PVPDR_BAR_Passive26e1", ReachEnchant = "PVPDR_AV_Passive36e1",
            VengeanceEnchant = "PVPDR_AV_Passive17e1", ScarsEnchant = "PVPDR_AV_Passive33e1", ScarsBuff = "BAR_896e", FormsEnchant = "PVPDR_SW_Passive_18e1",
            StarvingEnchant = "PVPDR_SCH_Passive22e", CannibalEnchant = "PVPDR_SCH_Passive24e", CannibalBuff = "AV_313e", ClaimEnchant = "PVPDR_BAR_Passive07e1";

        // Grommash's Armguards' own enchantment, a weapon that costs (1).
        internal const string ArmoryCost = "LOOTA_818e";

        // Hound at Heel's token: a 1/1 Bloodhound with Rush.
        internal const string HeelHound = "GILA_400t";

        internal const int ReachDamage = 2, ReachTargets = 2, VengeanceDamage = 2;

        // The code cards of these relics, numbered after the ones listed before them (RemixCodeCards). Append only.
        internal static readonly (string Id, CardType Type)[] CodeCards015 = {
            (EndlessArmory, CardType.SPELL), (ArmoryEnchant, CardType.ENCHANTMENT), (HoundEnchant, CardType.ENCHANTMENT),
            (RecruitEnchant, CardType.ENCHANTMENT), (SharedBlessing, CardType.SPELL), (BlessingEnchant, CardType.ENCHANTMENT),
            (ShadowsEnchant, CardType.ENCHANTMENT), (ReachEnchant, CardType.ENCHANTMENT), (ImpishVengeance, CardType.SPELL),
            (VengeanceEnchant, CardType.ENCHANTMENT), (BattleScars, CardType.SPELL), (ScarsEnchant, CardType.ENCHANTMENT),
            (ManyForms, CardType.SPELL), (FormsEnchant, CardType.ENCHANTMENT), (Starving, CardType.SPELL), (StarvingEnchant, CardType.ENCHANTMENT),
            (Cannibalism, CardType.SPELL), (CannibalEnchant, CardType.ENCHANTMENT), (StakingAClaim, CardType.SPELL), (ClaimEnchant, CardType.ENCHANTMENT),
        };

        private static void ApplyRelics015(Action<int, string, Action<Card>> register)
        {
            int Dbf(string id) => RemixCodeCards.AssetId(id);

            // #181 Endless Armory: Your weapons cost (1). When one breaks, equip another random one (Grommash's Armguards and Pillage
            // the Fallen in one).
            register(Dbf(EndlessArmory), EndlessArmory, card => Passive(card, s => {
                TreasureCostRules.Start(s, s.Controller);
                AttachToPlayer(s, ArmoryEnchant);
            }));
            register(Dbf(ArmoryEnchant), ArmoryEnchant, card => PlayerEnchantment(card, new Power { Trigger = MonsterHuntTreasures.AnotherWeapon() }));

            // #182 Hound at Heel: When your first Beast attacks each turn, summon a 1/1 Hound with Rush. A full board does not use it.
            Relic(register, 2697, HoundAtHeel, Dbf(HoundEnchant), HoundEnchant, new Trigger(TriggerType.ATTACK) {
                TriggerSource = TriggerSource.MINIONS, Condition = new SelfCondition(p => p is Minion m && m.IsRace(Race.BEAST)),
                SingleTask = new CustomTask((game, controller, source, target, stack) => {
                    if (controller.BoardZone.IsFull || !Spend((IPlayable)source, 1)) return;
                    Generic.SummonBlock(game, (Minion)Entity.FromCard(controller, Cards.FromId(HeelHound), new EntityData {
                        [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id }), -1, source);
                }) });

            // #183 Silver Vanguard: The first Silver Hand Recruit you summon each turn has Divine Shield and Rush.
            Relic(register, 55781, SilverVanguard, Dbf(RecruitEnchant), RecruitEnchant, new Trigger(TriggerType.AFTER_SUMMON) {
                TriggerSource = TriggerSource.MINIONS, Condition = new SelfCondition(LifecycleRules.IsRecruit),
                SingleTask = new CustomTask((game, controller, source, target, stack) => {
                    if (!(target is Minion recruit) || recruit.Controller != controller || recruit.Zone != controller.BoardZone || recruit.ToBeDestroyed
                        || !LifecycleRules.IsRecruit(recruit) || !Spend((IPlayable)source, 1)) return;
                    recruit.HasDivineShield = true;
                    RemixKit.GainRush(recruit);
                }) });

            // #184 Shared Blessing: The first time you give a friendly minion Attack or Health each turn, give another random friendly
            // minion +2/+2. With no other minion it is not used.
            register(Dbf(SharedBlessing), SharedBlessing, card => Passive(card, s => AttachToPlayer(s, BlessingEnchant)));
            register(Dbf(BlessingEnchant), BlessingEnchant, card => {
                PlayerEnchantment(card, new Power());
                StatGainRules.DeclarePlayerListener(card, Share);
            });
            register(51162, BlessingBuff, card => Enchantment(card, Effects.AttackHealth_N(2)));

            // #185 From the Shadows: The first time a friendly Stealth minion attacks each turn, draw a card (asked while it still has Stealth).
            Relic(register, 49241, FromTheShadows, Dbf(ShadowsEnchant), ShadowsEnchant, new Trigger(TriggerType.ATTACK) {
                TriggerSource = TriggerSource.MINIONS, Condition = new SelfCondition(p => p is Minion m && m.HasStealth),
                SingleTask = new CustomTask((game, controller, source, target, stack) => {
                    if (Spend((IPlayable)source, 1)) Generic.Draw(controller);
                }) });

            // #186 Stormcaller's Reach: After you cast your first Nature spell each turn, deal 2 damage to two random enemies (two different ones).
            Relic(register, 42168, StormcallersReach, Dbf(ReachEnchant), ReachEnchant, new Trigger(TriggerType.AFTER_CAST) {
                TriggerSource = TriggerSource.FRIENDLY, Condition = new SelfCondition(p => RemixKit.School(p.Card, RemixKit.Nature)),
                SingleTask = new CustomTask((game, controller, source, target, stack) => {
                    if (!Spend((IPlayable)source, 1)) return;
                    var enemies = LivingEnemies(controller);
                    for (int i = 0; i < ReachTargets && enemies.Count > 0; i++)
                    {
                        int at = DungeonRunCards.Pick(game, enemies.Count);
                        var enemy = enemies[at];
                        enemies.RemoveAt(at);
                        Generic.DamageCharFunc((IPlayable)source, enemy, ReachDamage, false);
                    }
                }) });

            // #187 Impish Vengeance: Whenever a friendly Imp dies, deal 2 damage to the enemy hero.
            Relic(register, Dbf(ImpishVengeance), ImpishVengeance, Dbf(VengeanceEnchant), VengeanceEnchant, new Trigger(TriggerType.DEATH) {
                TriggerSource = TriggerSource.MINIONS, Condition = new SelfCondition(p => RemixKit.IsImp(p.Card)),
                SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    Generic.DamageCharFunc((IPlayable)source, controller.Opponent.Hero, VengeanceDamage, false)) });

            // #188 Battle Scars: Whenever a friendly minion survives damage, give it +1 Attack. Each hit counts on its own.
            Relic(register, Dbf(BattleScars), BattleScars, Dbf(ScarsEnchant), ScarsEnchant, new Trigger(TriggerType.TAKE_DAMAGE) {
                TriggerSource = TriggerSource.MINIONS,
                SingleTask = new CustomTask((game, controller, source, target, stack) => {
                    if (target is Minion m && m.Controller == controller && m.Zone == controller.BoardZone && !m.IsDead)
                        Generic.AddEnchantmentBlock(game, Cards.FromId(ScarsBuff), (IPlayable)source, m);
                }) });
            register(65596, ScarsBuff, card => Enchantment(card, Effects.Attack_N(1)));

            // #189 Elixir of Many Forms: Your minions have all minion types, wherever they are (AllTypesRules).
            register(Dbf(ManyForms), ManyForms, card => Passive(card, s => {
                AttachToPlayer(s, FormsEnchant);
                AllTypesRules.Start(s.Controller);
            }));
            register(Dbf(FormsEnchant), FormsEnchant, card => PlayerEnchantment(card, new Power()));

            // #190 Starving: The first time a friendly Beast dies each turn, draw a card. In either player's turn: the bosses' Starving
            // (PVPDR_SCH_Passive36) counts only their own.
            Relic(register, Dbf(Starving), Starving, Dbf(StarvingEnchant), StarvingEnchant,
                FirstDeathEachTurn(StarvingEnchant, m => m.IsRace(Race.BEAST), (game, controller, source, dead) => { Generic.Draw(controller); return true; }));

            // #191 Cannibalism: The first time a friendly minion dies each turn, give another random friendly minion its Attack, as it
            // was when it died, buffs included (the owner's PositionAnchor captures it: DeathContextRules). No Health: it would snowball. With no other
            // minion, or no Attack to give, it is not used.
            register(Dbf(Cannibalism), Cannibalism, card => Passive(card, s => {
                s.Controller[DeathContextRules.PositionAnchor] = 1;
                AttachToPlayer(s, CannibalEnchant);
            }));
            register(Dbf(CannibalEnchant), CannibalEnchant, card => PlayerEnchantment(card, new Power {
                Trigger = FirstDeathEachTurn(CannibalEnchant, m => true, (game, controller, source, dead) => {
                    var others = controller.BoardZone.Interactable.Where(m => m != dead && !m.IsDead).ToList();
                    int attack = DeathContextRules.AttackAtDeath(dead);
                    if (others.Count == 0 || attack <= 0) return false;
                    Generic.AddEnchantmentBlock(game, Cards.FromId(CannibalBuff), source, others[DungeonRunCards.Pick(game, others.Count)], attack);
                    return true;
                }) }));
            register(73425, CannibalBuff, card => PlayerEnchantment(card, new Power {
                Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true } }));

            // #192 Staking A Claim: After your first Discover each turn, also add another of the offered cards to your hand (Satchel;
            // with Explorer's Satchel, both of the others).
            Relic(register, Dbf(StakingAClaim), StakingAClaim, Dbf(ClaimEnchant), ClaimEnchant, new Power());
        }

        /// <summary>Elixir of Many Forms: this player's minions have all minion types.</summary>
        internal static bool HaveAllTypes(Controller owner) => owner?.AppliedEnchantments != null && Actor(owner, FormsEnchant) != null;

        // "The first time a friendly [kind] dies each turn", each player's turn on its own. act: false leaves the turn's one for the next.
        private static Trigger FirstDeathEachTurn(string enchant, Func<Minion, bool> kind, Func<Game, Controller, IPlayable, Minion, bool> act) =>
            new Trigger(TriggerType.DEATH) {
                TriggerSource = TriggerSource.MINIONS,
                Condition = new SelfCondition(p => p is Minion m && kind(m) && Actor(m.Controller, enchant) is IPlayable actor && Left(actor, 1)),
                SingleTask = new CustomTask((game, controller, source, target, stack) => {
                    var actor = (IPlayable)source;
                    if (target is Minion dead && Left(actor, 1) && act(game, controller, actor, dead)) Spend(actor, 1);
                }) };

        private static void Share(EnchantmentEntity actor, StatGainedEvent gain)
        {
            var owner = (Controller)actor.Target;
            if (gain.SourceControllerId != owner.Id || !(gain.Sender is Minion target) || target.Controller != owner || target.Zone != owner.BoardZone) return;
            var others = owner.BoardZone.Interactable.Where(m => m != target && !m.IsDead).ToList();
            // Spent before the buff: the buff is a gain too.
            if (others.Count == 0 || !Spend(actor, 1)) return;
            Generic.AddEnchantmentBlock(owner.Game, Cards.FromId(BlessingBuff), actor, others[DungeonRunCards.Pick(owner.Game, others.Count)]);
        }
    }
}
