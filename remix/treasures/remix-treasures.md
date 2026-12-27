# Tesoros multiplicadores del remix

Motor: `engine/SabberStoneCore/src/CardSets/Client/Adventures/DungeonRun/RemixTreasures.cs`. Pruebas: grupo `remix-treasures` de
`engine-proof` (`tests/engine-proof/RemixTreasuresProof.cs`). Variante: `make_remix.py --remix-treasures`, apagado por defecto,
suma `remix-treasures.json` a `treasures.passive`.

Cada tesoro usa la cara (nombre y arte) de una carta del cliente que nunca se juega en una run. Para el override de texto:

| Cara (id) | Nombre del remix | Texto del remix | Encantamientos usados |
|---|---|---|---|
| DALA_740 Wondrous Wisdomball | Wondrous Wisdomball | **Passive** The first spell you cast each turn is cast twice. | DALA_740e (jugador), DALA_740e3 (carga) |
| GILA_911 Rewind | Overtime (Horas extra) | **Passive** Your minions' end of turn effects trigger twice. Solo los esbirros, no las otras reliquias (remix 9.2). | PVPDR_AV_Passive21e1 (jugador) |
| TRLA_804 Everlasting Devotion | Everlasting Devotion | **Passive** After you summon a minion, summon a copy of it. (Twice per turn.) | TRLA_805e (jugador) |
| TRLA_802 Favor of the Gods | Favor of the Gods | **Passive** After you give a friendly minion stats, give the same to your other minions of its type. | TRLA_802e2 (jugador), TRLA_802e "Favored" (buff) |
| TRLA_809 Windfall Blessing | Windfall Blessing | **Passive** Your 1-Cost minions have +2/+2. | TRLA_809e (jugador), TRLA_809e3 (+2/+2) |
| TRLA_801 Sacred Ritual | Sacred Ritual | **Passive** Your spells deal double damage. | (aura en el tesoro) |

"Your Battlecries / Deathrattles trigger twice" ya existen: son Battle Totem (LOOTA_846) y Totem of the Dead (LOOTA_845) de
retail, y están en el pool.

Reglas:
- Devotion: la copia conserva stats, encantamientos y daño (como Khadgar). Hay un tope de 2 por turno, y las copias no
  vuelven a disparar el efecto.
- Favor: se reparten solo los stats, y solo los buffs que duran (uno "este turno" no se reparte). Su propio buff no se
  vuelve a repartir. El tope es de 20 repartos por turno, así no pueden entrar en loop esbirros que se buffean al ser
  buffeados. Un buff a todo el tablero se multiplica por N a propósito.
- Windfall: usa el costo de la carta (incluida la variante de afijo "cuesta 1 menos").
- Sacred Ritual: es el doble de Velen después del Spell Damage, y se apila (x4 con dos).
- Motor: `StatGainRules.DeclarePlayerListener`, un gancho nuevo y aditivo para escuchas en encantamientos de jugador.

Desde remix 8.4, el texto de cada cara sale de `"text"` en `remix-treasures.json` (ver abajo, "Caras"). Falta verlo en el juego: ese texto, la animación de
la copia de Devotion y del doble hechizo, y el tooltip "Favored" sobre los esbirros.

## Estado (2026-12-05)

- Hecho:
  - motor y registro;
  - grupo `remix-treasures` de `engine-proof`: cada tesoro, después de un snapshot, más 5 combinaciones de dos o tres
    tesoros que terminan y respetan sus topes;
  - variante: `make_remix.py --remix-treasures` (apagado por defecto). Con ella, la suite `runs` pasa con los 56
    pasivos admitidos (14 de retail, 36 de aventuras y 6 del remix).
- Próximo paso:
  - override de texto en el cliente, con los nombres y textos de la tabla;
  - prueba en el juego con la variante.
- Ideas que no entraron:
  - "tu Poder de héroe se activa dos veces": la regla del motor está atada a TIME_064 en `RepeatRules`;
  - "lo que invoca esbirros invoca el doble": Khadgar está atado a DAL_575 en `Summon.cs`.

  Las dos se pueden hacer generalizando esas reglas.

# Reliquias de remix 8.4

Motor: `engine/SabberStoneCore/src/CardSets/Client/Adventures/DungeonRun/RemixRelics.cs` (parte de `RemixTreasures`) y
`engine/SabberStoneCore/src/Actions/BattlecryReplayRules.cs`. Pruebas: grupo `remix-relics` de `engine-proof`
(`tests/engine-proof/RemixRelicsProof.cs`). Variante: `make_remix.py --remix-relics` suma `"relics"` de `remix-treasures.json`
a `treasures.passive`; el comando de remix.8 (README) la lleva, y `remix8.py` las reparte en los 6 sets.

| Cara (id) | Nombre del remix | Regla | Set |
|---|---|---|---|
| TRLA_805 Pact with the Loa | Pacto de renacer | El primer esbirro que jugás cada turno tiene Renacer. | ejército |
| DALA_720 Swampqueen's Call | Llamado de leyendas | Cada esbirro que invocás (no jugado desde tu mano ni con tu poder de héroe) se transforma en un legendario al azar, de cualquier coste. Uno ya legendario no cambia. | ejército |
| DALA_722 Annoy-o Horn | Eco de grito | Después de jugar un esbirro con Grito de batalla, se activa el Grito de otro esbirro aliado al azar. | ecos |
| GILA_602 Victorious Rally | Vanguardia | Aura: tus esbirros tienen +1/+1 y Embestir. | ejército |
| GILA_812 Bestiary | Botín de guerra | Cuando un esbirro tuyo mata con su daño a un esbirro enemigo, una copia 1/1 de la víctima va a tu mano. | tempo |
| TRLA_803 Fortified Spirit | Hospital de campaña | Al final de cada turno (los dos), tus esbirros heridos se curan del todo. | guardia |
| DALA_702 Gnomish Army Knife | Mutación | Cada esbirro tuyo que entra al tablero gana una palabra clave al azar que no tenga (Provocar, Escudo divino, Embestir, Viento furioso, Robo de vida, Veneno, Renacer). | ejército |
| GILA_910 Puzzle Box | Evolución | Después de jugar un esbirro, se transforma en uno al azar que cuesta (1) más (como Elixir cambiante). | ejército |
| DALA_701 The Box | Ruleta de mano | Al comienzo de tu turno, una carta al azar de tu mano se transforma en otra de 1 a 3 más de coste (de tu clase o neutral) que conserva el coste impreso de la original. | tempo |
| GILA_901 Chaos Theory | Poder caótico | Al comienzo de tu turno, tu poder de héroe pasa a ser el básico de otra clase. | poder |
| DALA_712 Orb of the Untold | Lluvia arcana | Al final de tu turno, se lanza un hechizo al azar que cuesta lo mismo que tus Cristales de maná (sin misiones); si no hay ninguno de ese coste, del más cercano por debajo. Apunta según lo que hace: dañino a un enemigo, bueno a un aliado. | arcano |
| GILA_852b Militia Horn | Ecos de guerra | Solo del jugador. Cuando un esbirro con Grito de batalla se invoca de tu lado (no jugado) o vuelve por Renacer, se activa su Grito. Tope: 5 por turno. | ecos |
| TRLA_807 Boon Reaper | Ecos de tumba (remix 9.21) | Solo del jugador. La gemela de Ecos de guerra: cuando un esbirro con Último aliento se invoca de tu lado (no jugado), se activa su Último aliento. Tope propio: 5 por turno. Encantamiento TRLA_807e2. |

Reglas comunes:
- Un Grito que nadie elige (Ecos de guerra, Eco de grito) sigue la regla del motor para jugadas automáticas
  (`AutoPlayRules`, Shudderwock): objetivo legal al azar, nunca el mismo esbirro; si el Grito necesita objetivo y no hay,
  no se activa; una elección (Descubrir, Elige uno) se resuelve al azar. Battle Totem no lo duplica.
- Ecos de guerra: el tope de 5 por turno corta los loops (una invocación que invoca otro esbirro con Grito). Un jefe nunca
  la tiene: `"playerOnly"` en `remix-treasures.json`; `make_bosses.py` y la carga de la definición (`RunRelicFace`)
  rechazan un jefe que la liste.

## Caras

Cada tesoro de este archivo usa el arte de una carta del cliente. `"title"` (solo las reliquias) y `"text"` son su nombre
y texto del remix en enUS, esES y esMX. `make_remix.py` los escribe como `"relicFaces"` para los tesoros del pool, y el
plugin los pone por CardDefOverride (`NativeRunAffixDisplay`, coste 0) mientras hay una run en pantalla. Un idioma sin
entrada muestra el texto del cliente. La línea del set va debajo del texto.

# Reliquias de remix 8.44

Motor: `engine/SabberStoneCore/src/CardSets/Client/Adventures/DungeonRun/RemixRelics844.cs` (`RelicIds844`, `ActiveIds844`).
Pruebas: grupo `remix-relics` de `engine-proof` (`tests/engine-proof/RemixRelics844Proof.cs`). En `remix-treasures.json`
cada una lleva `"n"` (su número en la lista) y Mirror Legion `"active": true` (tesoro activo, coste 4, el de su cara). Las
11 de poderes de jefe conservan el nombre del poder.

| n | Cara (id) | Nombre del remix | Texto |
|---|---|---|---|
| 121 | DALA_706 EVIL Propaganda | E.V.I.L. Promotion (Ascenso de la M.A.L.) | Your Lackeys have +1/+1. |
| 122 | DALA_711 Dreamgrove Ring | Twin Paths (Senderos gemelos) | Your Choose One cards have both effects combined. |
| 123 | DALA_700 Continuum Collider | Party Portal (Portal festivo) | After you cast a spell, summon a random minion of the same Cost. |
| 124 | ULDA_304 Staff of Renewal | Blessing of Elune (Bendición de Elune) | Your healing is doubled. |
| 125 | ULDA_036 LOCUUUUSTS!!! | Mother of Sand (Madre de la arena) | After you Overload, summon a 3/1 Dust Devil. |
| 126 | ULDA_503 Advanced Targeting Monocle | Finishing Blow (Golpe de gracia) | At the end of your turn, deal 2 damage to the enemy with the lowest Health. |
| 127 | ULDA_603 Friendly Smith | Confiscated Goods (Bienes confiscados) | After you play 4 minions, equip a random weapon. |
| 128 | ULDA_006 Book of the Dead | Together Forever (Juntos para siempre) | When a friendly minion dies, shuffle a copy of it into your deck. When you draw it, draw a card. |
| 129 | ULDA_004 Canopic Jars | From the Swamp (Desde el pantano) | Whenever an enemy minion dies, summon a 1/3 Zombie. |
| 130 | ULDA_118 Flex-plosion | Uncontrollable Energy (Energía incontrolable) | After you cast a spell, deal 1 damage to all enemies. |
| 131 | DALA_708 Untold Splendor | Made of Coins (Hecho de monedas) | Whenever your hero takes damage, add a Coin to your hand. |
| 132 | ULDA_307 Bauble of Beetles | Plaguebringer (Portador de plagas) | Your spells cost (2) less and have Overload: (1). |
| 133 | DALA_907 Recruit a Veteran | Scarred Veterans (Veteranos marcados) | Your damaged minions have +2 Attack. |
| 134 | DALA_906 Round of Drinks | Overflowing Chalice (Cáliz rebosante) | At the end of your turn, give a random friendly minion +1/+1 for each unspent Mana Crystal. |
| 135 | DALA_914 The Upper Hand | Quick Hands (Manos rápidas) | After you play your 3rd card in a turn (and each 3rd after), draw a card. |
| 136 | DALA_909 You're All Fired! | Desperate Hour (Hora desesperada) | Once per game, when your hero drops below 10 Health, destroy all enemy minions. |
| 137 | ULDA_019 Pack Mule | Explorer's Satchel (Morral de explorador) | When you Discover a card, also add another of the offered cards to your hand. |
| 138 | DALA_721 Duplatransmogrifier | Mirror Legion (Legión de espejos) | Summon a copy of each friendly minion. |
| 139 | ULDA_407 Tracking Device | Sharpshooter's Scope (Mira de tirador) | Your Hero Power can target minions. |
| 140 | DALA_726 Master Scheme | Hidden Snares (Trampas ocultas) | Your Secrets cost (1). |
| 141 | ULDA_012 Stone Fox Statue | Scent of Blood (Olor a sangre) | Whenever an enemy minion dies, deal 1 damage to the enemy hero. |
| 142 | ULDA_010 Scales of Justice | Searing Grace (Gracia abrasadora) | Whenever you restore Health, deal 2 damage to a random enemy. |
| 143 | ULDA_306 Stolen Titan Secrets | Stolen Thoughts (Pensamientos robados) | At the start of your turn, add a copy of a random card in your opponent's deck to your hand. |
| 144 | DALA_714 THE... Candles? | Umbral Pact (Pacto umbrío) | The first Shadow spell you cast each turn deals 2 damage to the enemy hero and restores 2 Health to yours. |
| 145 | ULDA_406 Murky's Battle Horn | Shieldmaster's Rebuke (Reprimenda del maestro escudero) | Whenever you gain Armor, deal 1 damage to the enemy with the lowest Health. |
| 146 | ULDA_502 Finley's Pith Helmet | Gatekeeper's Plate (Coraza del guardián) | After you play a Taunt minion, gain 3 Armor. |
| 147 | ULDA_038 Explorer Retraining | Practiced Moves (Movimientos ensayados) | Your Combo cards always have Combo active. |
| 148 | DALA_903 Take a Chance | Lucky Pouch (Bolsita de la suerte) | At the start of your turn, add a Coin to your hand. |
| 149 | DALA_717 Case Study | Scavenged Grimoire (Grimorio rescatado) | Whenever you discard a card, draw a card. |
| 150 | ULDA_008 Staff of Scales | Shared Agony (Agonía compartida) | During your turn, whenever your hero takes damage, restore half of it (rounded up). La vida perdida, no la armadura (remix 9.2; antes el mismo daño al rival, lo mismo que da The Demon Seed). |
| 151 | DALA_727 Sow the Seeds | Heart of the Grove (Corazón de la arboleda) | At the end of your turn, if you control 4 or more minions, give them +1/+1. |

Reglas:
- Topes por turno donde un efecto puede alimentarse de otras cartas: Juntos para siempre roba de más 3 veces por turno;
  Gracia abrasadora, Reprimenda y Grimorio, 10.
- Bienes confiscados cuenta los esbirros jugados entre turnos (cada 4.º equipa un arma de cualquier clase).
- Hora desesperada se dispara una sola vez, la primera vez que el héroe queda debajo de 10 tras recibir daño.
- Morral de explorador: solo un Descubrir real que pone su elección en la mano; la otra carta es una al azar de las
  ofrecidas.
- Mira de tirador: pone `STEADY_SHOT_CAN_TARGET` en el jugador; Disparo firme y Disparo de balista (REQ_STEADY_SHOT) pasan
  a pedir objetivo (un esbirro o el héroe enemigo). El cliente lee la misma etiqueta. Otros poderes no cambian.
- Firekeeper's Idol (PVPDR_BAR_Passive22, desde 8.44): invoca un Elemental de llamas 1/2 con +1 de ataque ("Flamed",
  TRLA_176e) y Embestir que puede atacar esbirros ese turno; ya no agrega uno a la mano. Su texto nuevo va en `"passive"`.

## Reliquias nuevas del 8.57

Motor: `RemixRelics857.cs`. Pruebas: `RemixRelics857Proof` (grupo `remix-relics`). Salen de los pools Dragonblood y Wither the
Weak; sus efectos siguen en el motor para las runs guardadas que las tienen.

| n | Cara (id) | Nombre del remix | Texto | Encantamientos usados |
|---|---|---|---|---|
| 158 | PVPDR_AV_Neutralt8 Elemental Chaos | Elemental Momentum (Ímpetu elemental) | If you played an Elemental last turn, your first Elemental this turn costs (2) less. | PVPDR_AV_Neutralp5e1 (jugador) |
| 159 | PVPDR_AV_Passive31 Idols of Elune | Circle of Totems (Círculo de tótems) | At the end of your turn, if you control 2 or more Totems, give your Totems +1/+1. | PVPDR_AV_Passive31e1 (jugador), ULDA_BOSS_39me (+1/+1) |
| 160 | PVPDR_REV_Passive4 Brittle Bones | Restless Bones (Huesos inquietos) | The first time a friendly Undead dies each turn, summon a 1/1 Skeleton with Taunt. (Renews on your turn.) | PVPDR_REV_Passive4e (jugador); el Esqueleto es ICC_026t |
| 161 | PVPDR_TSC_Passive3 Optimized Polarity | Salvage Kit (Kit de chatarrero) | The first time a friendly Mech dies each turn, add a random Spare Part to your hand. (Renews on your turn.) | PVPDR_TSC_Passive3e1 (jugador) |
| 162 | DALA_716 Fly-By | Starship Hangar (Hangar de naves) | Your Starship costs (1) less to launch for each piece in it. | ULDA_102e (jugador) |

| 163 | PVPDR_BAR_Passive04 Avenging Armaments | Radiant Aegis (Égida radiante), 8.88, en lugar de Cloak of Invisibility | After you summon a minion, give it Divine Shield. | PVPDR_BAR_Passive04e1 (jugador) |
| 164 | PVPDR_SCH_Passive06 Mysterious Tome | Trade Secrets (Secretos del oficio), 8.99, Mago | After you play a Secret, put another random Secret into play. | DALA_BOSS_24e (jugador) |
| 165 | PVPDR_BAR_Passive20 Freeze Solid | Coldsnap (Ola de frío), 8.99, Mago | Whenever an enemy is Frozen, deal 2 damage to it. | DALA_BOSS_70e (jugador) |
| 166 | PVPDR_SCH_Passive28 Manastorm | Go Big (A lo grande), 8.99, Mago | The first spell you cast each turn that costs (5) or more refreshes 3 Mana Crystals. | DALA_BOSS_58e2 (jugador) |

Reglas:
- Huesos inquietos y Kit de chatarrero: una vez desde el comienzo de un turno propio hasta el comienzo del siguiente; una
  muerte en el turno del rival gasta la misma vez. El Esqueleto también es No-muerto, pero ese tope corta la cadena.
- Los tipos cuentan los dobles y "todos" (`Card.IsRace`).
- Hangar de naves: `StarshipRules.Cost`, sobre los otros descuentos y nunca por debajo de (0). El costo del lanzamiento va al
  cliente en `STARSHIP_LAUNCH_COST_DISCOUNT` (3640) del jugador, que es de donde lo lee su botón.
- Kit de chatarrero y Hangar de naves no van a un jefe (`treasures.withheld` de `remix/bosses/boss-power.json`).

## Remix 9.2: las de Druida y los bonus en la mano

| N.º | Cara (id) | Nombre del remix | Texto del remix |
|---|---|---|---|
| 167 | PVPDR_AV_Passive35 Cloak of Emerald Dreams | Jade Reflection (Reflejo de jade) | The first Jade Golem you summon each turn summons another. |
| 168 | PVPDR_AV_Passive08 Natural Force | Ancient Bark (Corteza ancestral) | After you summon a minion that costs (7) or more, gain 5 Armor. |

- Salen Iron Roots, Mending Pools y The Hand of Rafaam; siguen en el motor para las runs guardadas. Entra Overtime (169).
- Corteza ancestral mira el costo impreso, y jugar o invocar es un solo evento: una vez por esbirro.
- Las reliquias de bonus fijo (Entrenchment, Captured Flag, Greedy Gains, Meek Mastery, Titanic Ring, E.V.I.L. Promotion) lo
  muestran también en la mano (`MinionsAnywhere`). El total en la mesa es el mismo. No las que dependen del momento.

## 0.1.5: neutrales que no hacían nada

- Sale Resourcefulness (47) y Meek Mastery (67) deja de ofrecerse; las dos siguen en el motor para las runs guardadas. Los jefes
  siguen teniendo Meek Mastery: `"bossOnly"` en `relics.json` la deja en `treasures.passive` y fuera del pool de cada clase.
- Entra Party Replacement (180, PVPDR_SW_Passive_01, rara), con la cara y el texto del cliente. Solo del jugador (`treasures.withheld`
  de `remix/bosses/boss-power.json`). Con la mesa llena no invoca ni sortea. Prueba: `party-replacement` de `engine-proof`.

## 0.1.5: las de clase, una por una

El usuario, 26/12. Todas las nuevas son solo del jugador; los nombres y las caras son provisorios.

| N.º | Cara (id) | Nombre del remix | Clase | Rareza | Texto del remix |
|---|---|---|---|---|---|
| 181 | PVPDR_SCH_Passive16 Pillage the Fallen | Endless Armory (Arsenal sin fin) | Pícaro, Guerrero | épica | Your weapons cost (1). When one breaks, equip another random one. |
| 182 | BRMC_95h Core Hound Puppies | Hound at Heel (Sabueso fiel) | Cazador | rara | When your first Beast attacks each turn, summon a 1/1 Hound with Rush. |
| 183 | FB_Champs_LOOT_333 Level Up! | Silver Vanguard (Vanguardia de plata) | Paladín | común | The first Silver Hand Recruit you summon each turn has Divine Shield and Rush. |
| 184 | PVPDR_AV_Passive15 Guardian Light | Shared Blessing (Bendición compartida) | Paladín | rara | The first time you give a friendly minion Attack or Health each turn, give another random friendly minion +2/+2. |
| 185 | BCON_016 Smoke Bomb | From the Shadows (Desde las sombras) | Pícaro | rara | The first time a friendly Stealth minion attacks each turn, draw a card. |
| 186 | TB_SPT_DPromoSpell1 Lightning | Stormcaller's Reach (Alcance del invocatormentas) | Chamán | rara | After you cast your first Nature spell each turn, deal 2 damage to two random enemies. |
| 187 | PVPDR_AV_Passive17 Imp-credible Trousers | Impish Vengeance (Venganza diablesca) | Brujo | común | Whenever a friendly Imp dies, deal 2 damage to the enemy hero. |
| 188 | PVPDR_AV_Passive33 Heavy Armor | Battle Scars (Cicatrices de batalla) | Guerrero | rara | Whenever a friendly minion survives damage, give it +1 Attack. |
| 189 | PVPDR_AV_Passive21 Draconic Dream | Elixir of Many Forms (Elixir de las mil formas) | neutral | rara | Your minions have all minion types. |
| 190 | PVPDR_SCH_Passive22 Dragonbone Ritual | Starving (Muerto de hambre) | Druida, Cazador | común | The first time a friendly Beast dies each turn, draw a card. |
| 191 | PVPDR_SCH_Passive24 From the Swamp | Cannibalism (Canibalismo) | neutral | común | The first time a friendly minion dies each turn, give another random friendly minion its Attack. |
| 192 | PVPDR_BAR_Passive07 Open the Doorways | Staking A Claim (Reclamar lo propio) | neutral | rara | After your first Discover each turn, also add another of the offered cards to your hand. |

- Illidari Banner (174) pasa a épica y copia el primer esbirro de cada turno invocado sin jugarlo de la mano; nunca la copia que hizo.
- Soul Cage también es de Cazador, y Grave Whispers, de Pícaro. A Guerrero le queda un lugar libre.
- Dejan de ofrecerse (`"bossOnly"`): Starving (10), Invigorating Light (23), Grommash's Armguards (41), Pillage the Fallen (43),
  Cannibalism (78), Lunar Band (84), Staking A Claim (89) y E.V.I.L. Promotion (121). Siguen en el motor con su efecto de antes para los
  jefes que las tienen y las runs guardadas. Starving, Cannibalism y Staking A Claim tienen su versión nueva con otra cara (190 a 192).
- "Cada turno" es el turno de cualquiera de los dos jugadores: Starving y Cannibalism también cuentan una vez en el del rival.
- Una reliquia que no puede hacer nada no gasta su vez: mesa llena, ningún otro esbirro.
- Elixir of Many Forms (`AllTypesRules.cs`) cambia el tipo impreso de los esbirros de su dueño, estén donde estén; el que cambia de
  bando lo pierde. Solo se ofrece si el mazo o una reliquia usa tipos (`"with"` en `suits`).
- Prueba: `remix-relics-015` de `engine-proof`.

## Demon Hunter y Death Knight

| N.º | Cara (id) | Nombre del remix | Clase | Texto del remix |
|---|---|---|---|---|
| 170 | BAR_891t Fury (Rank 2) | Twin Glaives (Gujas gemelas) | Demon Hunter | Your hero's attacks also damage the minions next to the target. |
| 171 | TOY_400t8 Eye Beam | Exile's Focus (Foco del exiliado) | Demon Hunter | After you play a card with its Outcast active, the card at the other end of your hand costs (1) less. |
| 172 | KARA_07_06heroic Demons Loose! | Demon Gate (Portal demoníaco) | Demon Hunter | The first Demon you play each turn that costs (5) or more costs (2) less. |
| 173 | RLK_214t Bound Soul | Soul Cage (Jaula de almas) | Demon Hunter | Whenever a friendly Deathrattle minion dies, deal 2 damage to a random enemy. |
| 174 | TOY_400t3 Twin Slice | Illidari Banner (Estandarte Illidari) | Demon Hunter | The first time you summon a minion each turn without playing it from your hand, summon a copy of it. (Hasta la 0.1.5: +1/+1 a cada uno.) |
| 175 | ICCA01_004 Army of the Dead | Open Graves (Tumbas abiertas) | Death Knight | Your minions leave an extra Corpse. |
| 176 | ICCA01_003 Blood Tap | Crimson Vigor (Vigor carmesí) | Death Knight | The first time your hero is healed each turn, give a random friendly minion +2/+2. |
| 177 | ICCA08_022 Fallen Champions | Grave Whispers (Susurros de la tumba) | Death Knight | The first time a friendly Deathrattle minion dies each turn, draw a card. (Renews on your turn.) |
| 178 | ICCA08_023 Necrotic Plague | Scourge Colossus (Coloso de la Plaga) | Death Knight | After you play an Undead that costs (5) or more, summon a 2/2 Undead with Taunt. |

- Compartidas: Corrupted Felstone también es de Demon Hunter; Coldsnap y Restless Bones, también de Death Knight.
- Exile's Focus mira la mano después del efecto de la carta: si robó, la carta nueva puede ser la de la punta.
- Crimson Vigor no gasta su vez si no hay un esbirro que la reciba.
