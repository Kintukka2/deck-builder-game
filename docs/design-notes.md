# Design notes

Working notes from the research and planning sessions. Private experiment: a desktop
roguelite deck-builder, prototyped on top of a local copy of a Card Wars port, to be
rewritten piece by piece. These notes are the decisions so far, not a finished design.

## Vision

A roguelite deck-builder in the Card Wars lane format, themed as medieval armies riding
dinosaurs (painterly 70s–80s fantasy-paperback look). Tape to Tape's run structure supplies
the roguelite layer.

## Eight nations (all in from the start)

| Nation | Look | Mounts | Home terrain |
|---|---|---|---|
| Iron Dominion | Crusader knights, red and black, fortress walls | Armored T-rex, Triceratops | Plains / fortress |
| Emerald Collective | Forest rangers, treehouse towers | Raptors | Forest |
| Ivory Sultanate | Desert domes, caravans | Brachiosaurs with howdah towers | Desert |
| Pale Covenant | Necromancers, green fire | Skeletal T-rex, Triceratops, Stegosaurus | Graveyard / night |
| Frostfang Clans | Vikings | Feathered dinos, woolly rhino | Snow / mountain |
| Sapphire Armada | Coastal warfare, ships | Spinosaurus | Coast / river |
| Jade Dynasty | Samurai, pagodas | Ostrich-like dinos | Highlands |
| Skybound Order | Goggled airmen, bombs | Pteranodons | Air |

Plan: nations replace Card Wars' five factions and landscapes. A nation's cards can only be
played in a lane of its terrain; neutral and mercenary cards play anywhere at a premium.

## Ten unit roles (card types / keywords shared by every nation)

Tyrant Riders (shock cavalry), Flankers (raptor cavalry), Breachers (Triceratops, break
defenses), Royal Guard (elite Allosaurus), Skyback (pteranodon air), Powderbacks (cannon
Ankylosaurus), Marsh Rangers (Plesiosaur amphibious), Shade Agents (stealth raptors), Siege
Corps (Brachiosaur tower), River Reapers (Spinosaurus heavy cavalry). Each nation gets about
6 of the 10, two of them signature.

## Core mechanic: mount and rider

A unit is a mount (body: health, attack, movement) plus a rider (tactical ability). When the
mount dies, the rider survives as a weaker foot unit. Enables mount-swapping and
rider-only or mount-only effects. Pale Covenant: the mount outlives the rider.

First version, in `Mounts.cs`; which cards are mounted is data (`patches/010-mounts.sh`):

- When a mounted creature should die, it falls once instead. The rider gets up unhurt with 1/3 of the
  card's attack and health and keeps its floop. Damage beyond what killed the mount is lost.
- Pale Covenant: the beast fights on with 1/2 and can't floop. This replaces Undying on those cards.
- Bonuses and penalties carry over. Kill traits such as Plunder count only the final death. Returning
  the card to a hand brings the whole unit back, mounted.
- Every mounted card says MOUNTED in its text. The four Pale ones (Bone Raptor to Bone Tyrant) are beasts, all others are riders.
- The enemy AI counts the second life. The look is the same model, smaller, until there is art.
- Balance is parked: with mounts, Emerald, Frostfang and Sapphire win about 60% in the simulator.
- Mount cards put a rider back in the saddle, see "Mount cards and the Stablemaster".

## Gear

Cards you play on your own creature. One mount and one piece of gear per creature: gear belongs to the unit,
buildings to the lane. Rules in `Gears.cs`, numbers and texts in `patches/011-gear.sh`.

| Gear | Cost | Effect |
|---|---|---|
| Falconer's Eye | 1 | never misses, can't be blocked or dodged |
| Duelist's Lance | 2 | +15% crit chance (crits do double damage) |
| Feathered Cloak | 2 | +15% dodge |
| Venom Fang | 2 | poison: 3 damage, then 2, then 1 |
| Net Launcher | 2 | first hit stuns: the target can't attack on its next turn |
| Spiked Barding | 1 | attackers take 2 damage |
| Vampiric Banner | 2 | heals a third of the damage dealt |
| War Banner | 1 | neighbors get +2 attack |

- When the wearer dies, leaves play or changes gear, the gear goes back to its owner's hand (lost if the hand
  is full). A rider or beast that survives a mount fall keeps the gear and loses the poison.
- When you attack, gear changes the size of the crit and miss areas on the battle ring; when you defend, the
  block area. Where the game has no ring (enemy attacks, auto-battle) only the gear's bonus is rolled as dice,
  so fights without gear are exactly as before. Crit and dodge bonuses stop at a third.
- Poison bites at the end of the other side's battle, just before the victim's turn. A new dose refreshes it,
  it doesn't stack. The net works once each time it is put on, and not when hitting back.
- The enemy AI plays gear, and picks the creature it helps most. It never replaces gear already worn.
- A creature that can't attack no longer starts a ring. An attacker that dies in its own attack is now removed.
- The look is a line of text under the health bar and a borrowed spell picture, until there is art.

Where the ideas come from:

- Gear survives its bearer and returns to hand: [Legends of Runeterra](https://outof.games/realms/legends-of-runeterra/cards/keywords/equipment).
- Poison that fades by one each turn: [Slay the Spire](https://slaythespire.wiki.gg/wiki/Debuffs).
- Gear that changes what a unit does rather than its numbers, and thorns: [Wildfrost charms](https://wildfrostwiki.com/Charms).
- Equipment as cards placed on a unit: [Monster Train 2](https://store.steampowered.com/app/2742830/Monster_Train_2/).
- For the run: charms fixed to a card for the whole run (Wildfrost), and team-wide artifacts
  ([Tape to Tape](https://store.steampowered.com/app/1566200/Tape_to_Tape)).

## Next

Named recipes at the Forge: certain pairs make a card that exists nowhere else. Then starting decks unlocked by
playing, and balance.

Later: the campaign becomes a story mode with one chapter per nation. Until then it stays as it is, for
collecting cards and practising.

## The Expedition (roguelite run)

A separate mode, started with the Expedition button on the main menu and the battle menu. It has its own map,
deck and save file (`expedition.json`) and never touches coins, quests or the campaign. Only the chest at the end
of a run adds to the collection.

- Pick a nation: 12 cards (its cheap creatures, one big one, Spiked Barding, War Banner), 45 health, a commander.
- The map has 8 steps: 6 with branches, then always one camp and the boss. A run is 4 to 7 fights, with at most three
  quiet stops before the camp.
- Battle: one of three cards. Elite: tougher, and one of two artifacts as well. Armory: gear without a fight.
- Stablemaster: one of three mounts, without a fight. At least one on every map.
- Paymaster and Forge: see below. Both are on every map, after two fights at the earliest.
- Silver: 20 for a battle, 40 for an elite, 10 for leaving a card reward. It ends with the run.
- Camp: heal 30%, or train one creature (+30% attack and health).
- Wounds carry over, with 6 health back after a win. Losing a fight ends the run.
- Out of cards: the discard pile is shuffled back in and hunger costs 2 health, then 4, then 6. No gems.
- Leaving a fight through the pause menu lets you start that fight again.
- The pages are built from the game's own buttons, frames, card frames and board until the art overhaul.
  `RunWidgets.Art` fetches a piece by its name in the port's atlases (`patches/012-expedition.sh` makes them loadable);
  a missing piece falls back to a plain box. The big red button is BATTLE! with its painted word covered.
- Cards on these pages copy the original card (`DeckCard.prefab`): Attack and Defense in the bottom corners, stars
  between them, the text straight under the name, the original font. Keywords, worn gear and flavor text are explained
  in a box beside an enlarged card, here and in battle (`CardNotes.cs`).
- All text follows [card-text.md](card-text.md).

## The second set (eight test cards)

Made to try out the writing rules. `patches/016-set2.sh` adds them, `NationStarterPack` gives them to every save.

| Card | Kind | Cost | Effect |
|---|---|---|---|
| Thorn Whisperer | Emerald rider | 3 | Floop: an opposing creature cannot use its Floop next turn |
| Mammoth Breaker | Frostfang rider | 4 | Floop: 3 damage to all opposing creatures |
| Reef Smuggler | Sapphire rider | 2 | Floop: the opponent gets 1 less magic next turn |
| Raptor Roost | Building | 1 | More Attack when the creature in its lane uses its Floop |
| Bone Cairn | Building | 1 | 3 damage to the opposing Hero when your creature there is destroyed |
| Supply Train | Spell | 3 | Draw 2 cards |
| Stampede | Spell | 3 | Mounted creatures gain Attack this turn (`Stampede.cs`) |
| Break the Saddle | Spell | 2 | Destroys an opposing mount, the rider fights on (`BreakSaddle.cs`); Pale beasts have no saddle to break |

A creature's borrowed picture must come from the nation it is based on (`VisualBase`), or the card is blank.
`NationCheck` tests that every new card's picture exists.
- Commanders and arenas are borrowed from the campaign's quests, the boss is always the Ice King's arena.

What it borrows, and from where:

| Idea | From |
|---|---|
| Paths that never cross, an easy first step, no early or back-to-back elites, always a camp before the boss | [Slay the Spire's map](https://slaythespire.wiki.gg/wiki/Map_Locations) |
| Heal 30% or improve one card | [Slay the Spire's rest sites](https://slaythespire.wiki.gg/wiki/Rest_Sites), [Inscryption's campfire](https://inscryption.fandom.com/wiki/Act_I) |
| One of three cards, and rare ones getting likelier until one shows up | [Slay the Spire's cards](https://slaythespire.wiki.gg/wiki/Cards) |
| Every stop shows its enemy and reward before you choose | [Monster Train](https://www.pcgamer.com/monster-train-is-a-deckbuilder-that-tries-to-do-it-all-and-actually-pulls-it-off) |
| Elite fights that give something lasting | [Tape to Tape](https://www.shacknews.com/article/151132/tape-to-tape-review-score) |

Ideas kept for later: named recipes at the Forge, unlocks after a lost run (Tape to Tape), three acts.

The rules and all numbers are in `RunRules.cs`, the map in `RunMap.cs`, the screens in `RunScreen.cs`. The numbers
are rough: the AI playing its cards well but choosing paths and rewards at random wins about 54% of its runs (40% before artifacts and the new stops) and loses the first fight 1% of the time.

### Artifacts

Bonuses for the whole army that last until the run ends. A nation starts with its own. An elite offers one of two,
the Paymaster sells one of two. Half of those are common, a third uncommon, a sixth rare. In battle they stand in a
column on the left, jump when they do something and go grey when they are used up.

| Artifact | Kind | Effect |
|---|---|---|
| Tower Shield | Iron | The first creature you play each battle counts twice for Shield Wall |
| Muddy Boots | Emerald | Your first Ambush each battle deals double Damage |
| Caravan Bell | Ivory | Start each battle with 2 more Magic Points |
| Second Coffin | Pale | Undying works twice each battle |
| Cracked Horn | Frostfang | Your creatures take 1 Damage when you play them, which starts their Blood Rage |
| Captain's Ledger | Sapphire | Your first Plunder each battle draws 1 more card |
| Practice Mat | Jade | Your first Floop each battle is free |
| Bomb Rack | Skybound | Bombing Run deals 1 more Damage |
| Ration Tin | Common | Heal 3 more after each win |
| Silver Tooth | Common | 10 more Silver after each win |
| War Map | Common | 1 more card at the start of each battle |
| Old Whetstone | Common | The first creature you play each battle gains +3 Attack |
| Dented Helmet | Common | The first attack on your Hero each battle deals 4 less |
| Rain Barrel | Common | The first hunger each battle deals no Damage |
| Lucky Claw | Common | Card rewards show 4 cards |
| Spare Saddle | Common | Mounts cost 1 less |
| Mason's Toolbox | Uncommon | Buildings cost 1 less |
| General's Whistle | Uncommon | 2 cards at the start of your third turn |
| Carrier Pigeon | Uncommon | Your first Spell each battle is free (gear and mounts are not Spells here) |
| Broken Crown | Uncommon | Elites and the boss start with 5 less health |
| Butcher's Hook | Uncommon | Heal 1 when you destroy a creature |
| Cursed Throne | Rare | 1 more Magic Point each turn, but no healing after wins |
| Black Flag | Rare | Your creatures have +3 Attack and -2 Defense |
| Empty Chair | Rare | 1 more card each turn, but 10 less maximum health |

`Artifacts.cs` has the words and the effects, `ArtifactBar.cs` the column in battle. The enemy AI reckons with them
(`BoardForecast.cs`). A new artifact goes at the end of the list, because saved runs store its number, and needs a
picture.

### The Paymaster

A card leaves your army for good: 25 Silver, then 40, then 55. As often as you can pay, but never below 8 cards. The
price stays up for the rest of the run, as at [Slay the Spire's merchant](https://slaythespire.wiki.gg/wiki/The_Merchant)
(75 gold, 25 more each time). Or buy one of two artifacts for 60.

### The Forge

One fusion a visit, for 30 Silver. The second card is used up.

| Cards | Result |
|---|---|
| Two of the same creature | A Veteran: 60% more Attack and Defense, same cost. It keeps the training, mount and gear of both. Once |
| A creature and gear | It wears that gear in every battle, free. The gear never goes back to your hand. One piece |
| Two different creatures | The first keeps its Attack, Defense and trait, and gets the Floop of the second. Once |

Two copies in one come from [Inscryption's Mycologists](https://primagames.com/gaming/inscryption-map-symbols-act-1-guide),
passing on an ability from [Monster Train](https://baalorlord.tv/commands/infuse). The pages are in `RunStops.cs`.
The numbers for Silver, prices and fusions are at the top of `RunRules.cs`, all first guesses.

### Our own pictures

The artifacts, Silver, the stop icons, the Paymaster and the smith are ours. `art/expedition/draw.py` draws them, in
the thick outlines and flat colours of the game. Run it again after a change; it needs Python, and Node with Playwright.
The sounds are the port's (`patches/025-expedition-stops.sh`), its code changes are in the `.patch` of that name.

### Mount cards and the Stablemaster

| Mount | Magic | What it gives |
|---|---|---|
| Swift Raptor | 1 | +3 attack |
| War Triceratops | 2 | +8 health |
| Armored Ankylosaur | 2 | +3 health, takes 2 less from every hit |
| Storm Pterosaur | 2 | +2 attack, fighting a creature also hits the enemy hero for 2 |
| Tyrannosaur | 3 | +6 attack, +6 health |

A mount offers a choice. **Take the card**: play it on any creature that can ride (not beasts) in a fight, also to
put a fallen rider back in the saddle; a mount that is replaced goes back to hand. **Saddle a creature**: it rides
that mount in every fight of the run, for no magic. When a mount falls, its rider fights on at 1/3.
The rules are in `Mounts.cs`, the numbers in `patches/013-stables.sh`.

### Chests: what a run unlocks

| How far | Chest | Inside |
|---|---|---|
| Won a fight | Supply | 2 cards |
| Reached the camp | War | 3 cards, one uncommon or better, one mount or gear |
| Won the run | Royal | 4 cards, one rare, one mount, 25% gold versions, and the nation's commander the first time |

Chests are kept in `expedition-record.json` until opened, with the number of wins per nation. Mount cards are only
found this way. The card box is opened to 500, the port's own maximum, so chests always fit.

| Idea | From |
|---|---|
| Every run counts towards unlocks, won or lost | [Slay the Spire](https://saschb2b.github.io/game-mechanics/games/slay-the-spire/ascension) |
| An upgrade fixed to one card for the rest of the run | [Wildfrost's charms](https://wildfrostwiki.com/Charms) |
| Mounts and riders as separate cards | [Magic's Saddle](https://mtg.wiki/page/Saddle) |

## Replacing the original cards, nation by nation

One nation at a time, our own set takes the place of the original creatures everywhere: enemy decks, quests, chests,
recipes, Expeditions and the player's collection. All eight nations are done.

How it works (`CardSwap.cs`): the old rows stay in `db_Creatures.json` because older patches need them, but
`CardDataManager` does not load them and answers with the new card when an old name is asked for. So no deck, chest or
save has to be rewritten. For more cards: add them in a new patch script and their list to `CardSwap`.

- An old card becomes a new one of the same cost, gold stays gold. Holiday cards become gold cards. The three Obsidian
  cards (cost 0) become gold cards of cost 5.
- If a saved deck ends up with more than four copies of a card, the extra ones become other new cards of similar cost.
- Before the first save with old cards is converted it is copied to `game.before-new-cards.json`, next to `game.json`.
- Two recipes for the same new card: only the first is kept.

### Iron Dominion (`patches/019-iron.sh`)

| Card | Cost | Attack/Defense | Floop | Replaces |
|---|---|---|---|---|
| Shield Squire | 1 | 2/7 | (2) neighbors +2 Defense | Angel Eye, Cool Dog |
| Wall Crossbowman | 1 | 4/4 | (1) 2 damage across | Grape Slimey, Manowar Elf |
| Quartermaster | 1 | 1/6 | (1) 2 magic next turn | Poultrygeist |
| Iron Pikeman | 2 | 4/13 | (2) its next attacker takes 4 (`BraceSelf`) | Axey |
| Field Surgeon | 2 | 3/12 | (2) heals neighbors 4 | Ancient Scholar |
| Wall Captain | 2 | 5/11 | (2) +3 Defense per Iron neighbor (`DEFPerAdjacentAlly`) | Dragon Claw |
| Triceratops Breacher, mounted | 3 | 10/17 | (2) destroys the building across | Cow Ghost, Wizard Elf |
| Drill Sergeant | 3 | 7/19 | (3) uses a neighbor's Floop | Ghost, Punk Cat |
| Banner Knight, mounted | 4 | 13/20 | (3) doubles Shield Wall (`DoubleShieldWall`) | Elf Marauder, Struzan Jinn |
| Royal Guard, mounted | 4 | 10/25 | (2) takes its neighbors' hits (`GuardAdjacent`) | Dragon Foot, Ghost Hag |
| Tyrannosaur Knight, mounted | 5 | 20/24 | (4) 5 damage across and beside | Elf Chief |
| Marshal of the Wall | 5 | 12/34 | (4) all Iron +1/+1 per Iron creature (`BonusPerAlly`) | Diamond Dan, Embarrassing Bard, Knight of Obesity |

Gold cards have half as much Attack and Defense again. Pikeman, Royal Guard and Banner Knight take a stance that lasts
until their owner's next turn starts, so it covers the opponent's next battle; the rules are in `Formation.cs`, and
`BoardForecast` plays by them too. A pike also hurts an attacker that is blocked or misses.

First balance reading, 40 games per pairing at 25 health: Iron wins 39%, the lowest of the eight (Skybound 40%).
Neither the Marshal nor the Banner Knight is too strong there. Not tuned: balance is parked.

### The other seven nations (`patches/020-nations.sh`, `patches/020-nations.patch`)

Pale, Ivory, Skybound and Jade have twelve new creatures each, which replace the originals there. Emerald, Frostfang and
Sapphire never had originals; they got five more cards, which makes twelve as well, and gold versions of their first
seven. Every nation now has 12 creatures with a gold version each, costs 1-1-1-2-2-2-3-3-4-4-5-5.
A save with originals of these nations is copied to `game.before-nations.json` before it is converted.

"Replaces" lists the old cards by their internal names. The effects named in brackets are new, 28 in all, and play on the nation's trait. They are in
`PaleFloops.cs`, `IvoryFloops.cs`, `SkyboundFloops.cs`, `JadeFloops.cs` and `WildFloops.cs`. Mourner, Smoke Flier,
Ronin Duelist and Powder Master take a stance that lasts until their owner's next turn starts (`Formation.cs`).

#### Pale Covenant

| Card | Cost | Attack/Defense | Floop | Replaces |
|---|---|---|---|---|
| Bone Picker | 1 | 2/6 | (2) Return a creature from your Discard Pile to your hand. | GrayEyeBat, OrangeSlimey |
| Restless Squire | 1 | 4/3 | (1) Destroy this creature and gain 3 Magic Points this turn. | SpikedMaceStump, WanderingBaldMan |
| Candle Bearer | 1 | 3/5 | (1) Creature in opposing lane loses 2 Attack. | BanshePrincess, TeethLeaf |
| Grave Knight | 2 | 6/11 | (2) Gain +1 Attack for each creature in your Discard Pile. (`ATKPerFallen`) | BogBum, SnappyDresser |
| Mourner | 2 | 3/13 | (2) When an adjacent creature is destroyed next Battle Phase, return it to your hand. (`MournAdjacent`) | GreenMerman |
| Bone Raptor, mounted | 2 | 8/9 | (2) Deal 4 Damage to any opposing creature. | Herculeye, HotEyeBat |
| Corpse Stitcher | 3 | 6/18 | (2) Destroy an adjacent creature and gain half its Attack and Defense. (`StitchAdjacent`) | BansheQueen, FlySwatter, GreenMermaid, ManWitch, REAL_FlySwatter |
| Skeletal Triceratops, mounted | 3 | 11/16 | (3) Deal 3 Damage to creature in opposing lane for every 2 cards in your Discard Pile. | RecordThug, RedEyeling, TreeEvil |
| Lich Abbot | 4 | 9/24 | (3) Undying can save one more of your creatures this battle. (`RenewUndying`) | BogbansheAngel, BogfrogBomb, ChestBurster |
| Skeletal Stegosaurus, mounted | 4 | 15/17 | (4) Deal 3 Damage to all opposing creatures. | DarkAngel, ExtraordinarySpider, SteakChop |
| Bone Tyrant, mounted | 5 | 22/22 | (4) Deal 5 Damage to creature in opposing lane and to the opposing Hero. | MaizeWalker, PirateBear, RainbowBarfer |
| The Pale King | 5 | 13/31 | (5) Put a random creature from your Discard Pile into an adjacent empty lane with 1 Defense. (`RaiseFallen`) | DrDeath, Unicyclops |

#### Ivory Sultanate

| Card | Cost | Attack/Defense | Floop | Replaces |
|---|---|---|---|---|
| Water Carrier | 1 | 2/6 | (2) Gain 1 Magic Point next turn for each Ivory creature you have. (`MagicPerAlly`) | AngelOfSand, MsMummy |
| Dune Scout | 1 | 4/4 | (1) Creature in opposing lane loses 2 Defense. | SandEyeBat, SkeletalHand |
| Tent Guard | 1 | 3/6 | (1) Gain +2 Defense. | CactusBall |
| Oasis Healer | 2 | 3/13 | (3) Heal all your creatures 3 points. | AngelOfVanilla, LimeSlimey |
| Toll Collector | 2 | 6/11 | (2) Opponent gets 1 less Magic Point next turn. You get 1 more. (`TakeMagic`) | BeachMum |
| Sandstorm Caller | 2 | 5/12 | (3) Creature in opposing lane cannot attack next Battle Phase. | SandSnake |
| Howdah Archers, mounted | 3 | 9/19 | (3) Deal 1 Damage to all opposing creatures for each Ivory creature you have. (`DamageAllPerAlly`) | MudAngel, SandFoot |
| Caravan Master | 3 | 7/20 | (1) Spend all your Magic Points. This creature gains +1 Attack and +2 Defense for each. (`SpendMagic`) | SandJackal, WallOfSand |
| Carnotaur Lancer, mounted | 4 | 18/17 | (3) Any opposing creature loses 6 Defense. | SandKnight, Sandwitch |
| Walking Tower, mounted | 4 | 10/27 | (3) This creature and adjacent creatures gain +5 Defense. | Fummy, LadyScarab |
| Brachiosaur Fortress, mounted | 5 | 17/28 | (4) Deal 4 Damage to all opposing creatures. | CactusThug, SandShark |
| The Golden Sultan | 5 | 12/33 | (3) Your Ivory creatures gain +1 Attack and +1 Defense for every 2 Magic Points you have left. (`BonusPerMagic`) | LostGolem, Pieclops |

#### Skybound Order

| Card | Cost | Attack/Defense | Floop | Replaces |
|---|---|---|---|---|
| Bomb Apprentice | 1 | 4/4 | (2) Deal 1 Damage to the opposing Hero for each Skybound creature you have. (`DamageHeroPerAlly`) | Flufflapillar, SoftEyeling |
| Cloud Medic | 1 | 2/6 | (1) Heal one of your creatures 3 points. | AngelHeart, BlueberryDjini |
| Kite Scout | 1 | 3/5 | (2) Draw 1 card. | FairyShepard |
| Wing Gunner | 2 | 7/9 | (2) Deal 3 Damage to any opposing creature. | CottonEyeBat, PapercutTiger, REAL_PapercutTiger, SnakeMint |
| Smoke Flier | 2 | 5/12 | (1) Damage to this creature is halved until your next turn. (`EvadeSelf`) | FatGoat |
| Rope Rescuer | 2 | 4/13 | (1) Return another of your creatures to your hand. | MusicMallard, SnuggleTree |
| Dive Bomber, mounted | 3 | 13/14 | (3) Deal this creature's Attack as Damage to any opposing creature. This creature cannot attack this turn. (`DiveStrike`) | BadRose, DogBoy, FuriousHen, WellDressedWolf |
| Powder Master | 3 | 8/18 | (2) Your Bombing Runs deal double Damage next Battle Phase. (`DoubleBombs`) | Cow, Pentacutie |
| Storm Glider, mounted | 4 | 15/19 | (3) Deal 4 Damage to creature in opposing lane and its adjacent creatures. | Fluffantry, HateBird, SackOfPain, SgtMushroom |
| Airship Gunner | 4 | 12/23 | (3) Deal 4 Damage to creature in opposing lane and to the opposing Hero. | DrStuffenstein, FarmerTom, REAL_DrStuffenstein, TravelinWizard |
| Thunder Pteranodon, mounted | 5 | 19/23 | (4) Deal 3 Damage to all opposing creatures and to the opposing Hero. (`DamageAllAndHero`) | Cottonpult, FuriousRooster, NiceBird |
| Wing Commander | 5 | 13/32 | (4) All your creatures gain +3 Attack. | CottonsaurusRex, KingFluff, MotherFluffBucket |

#### Jade Dynasty

Floop costs before Discipline, which takes 1 off.

| Card | Cost | Attack/Defense | Floop | Replaces |
|---|---|---|---|---|
| Rice Field Guard | 1 | 3/5 | (2) Gain +1 Attack. | BurningBush, Cornball |
| Tea Master | 1 | 1/7 | (2) Heal adjacent creatures 2 points. | CornWorm |
| Swift Courier, mounted | 1 | 4/3 | (3) Draw 1 card. | CareCrow |
| Ronin Duelist | 2 | 9/9 | (3) When creature in opposing lane attacks next Battle Phase, deal half this creature's Attack as Damage to it. (`Riposte`) | ArcherDan, HuskerKnight |
| Sword Student | 2 | 6/11 | (2) Gain +2 Attack for each other Floop ability you used this turn. | CornDog |
| Calm Monk | 2 | 3/14 | (3) Any opposing creature loses 3 Attack. | CornWall |
| Dojo Master | 3 | 6/20 | (2) An adjacent creature can use its Floop ability again this turn. (`ReadyAdjacent`) | CornEyeBat, Sludger |
| Gallimimus Archer, mounted | 3 | 12/13 | (4) Deal 5 Damage to any opposing creature. | CornRonin, PatchyThePumpkin |
| Blade Dancer | 4 | 16/18 | (5) Double this creature's Attack next Battle Phase. (`FocusATK`) | FieldReaper, GhostStalker |
| Glaive Rider, mounted | 4 | 15/19 | (4) Deal 4 Damage to creature in opposing lane. It loses 4 Attack. | Cornataur, MermaidYellow |
| Grandmaster | 5 | 12/33 | (4) Your Jade creatures gain +1 Attack and +1 Defense for each Floop ability you used this turn. (`BonusPerFloop`) | CornLord, HuskerGiant |
| Jade Shogun, mounted | 5 | 20/25 | (4) Deal 3 Damage to any opposing creature for each Floop ability you used this turn. (`DamagePerFloop`) | CaptainTaco, LegionOfEarlings |

#### Emerald Collective, five more

| Card | Cost | Attack/Defense | Floop |
|---|---|---|---|
| Fern Stalker | 1 | 4/4 | (1) Ambush works again on this creature's next attack. (`AmbushAgain`) |
| Herb Gatherer | 1 | 2/6 | (1) Heal adjacent creatures 2 points. |
| Snare Setter | 2 | 6/11 | (2) Creature in opposing lane loses 3 Attack. |
| Vine Assassin | 4 | 14/19 | (3) Destroy any opposing creature with 8 or less Defense. (`Assassinate`) |
| Mother of the Wood, mounted | 5 | 15/28 | (3) Ambush works again on the next attack of all your Emerald creatures. (`AmbushAll`) |

#### Frostfang Clans, five more

| Card | Cost | Attack/Defense | Floop |
|---|---|---|---|
| Ice Fisher | 1 | 4/5 | (1) Deal 2 Damage to creature in opposing lane. |
| Mead Brewer | 1 | 2/7 | (1) Heal one of your creatures 3 points. |
| Oath Keeper | 2 | 6/13 | (2) Deal 1 Damage to each of your creatures. They gain +2 Attack. (`BloodOath`) |
| Scarred Veteran | 3 | 11/16 | (2) Deal Damage to creature in opposing lane equal to the Damage on this creature. |
| Storm Jarl, mounted | 5 | 18/24 | (3) Your damaged creatures gain +4 Attack. (`ATKBonusDamaged`) |

#### Sapphire Armada, five more

| Card | Cost | Attack/Defense | Floop |
|---|---|---|---|
| Deck Swabber | 1 | 3/5 | (2) Discard a random card from your hand, then draw 2 cards. (`Barter`) |
| Harbor Lookout | 1 | 4/5 | (1) Deal 2 Damage to creature in opposing lane. |
| Boarding Officer | 3 | 9/17 | (2) Creature in opposing lane loses 3 Attack. This creature gains the same amount. (`StealATK`) |
| Press Gang Captain | 4 | 12/22 | (3) Opponent discards a random card. Draw 1 card. (`RaidHand`) |
| Leviathan Rider, mounted | 5 | 18/26 | (4) Deal 2 Damage to creature in opposing lane for each card in your hand. |

First balance reading, 30 games per pairing at 25 health: Sapphire 63%, Emerald 59%, Frostfang 57%, Skybound 53%,
Pale 48%, Iron 44%, Ivory 38%, Jade 38%. The Pale King and the Grave Knight are not too strong. The enemy hardly ever
uses the Corpse Stitcher, because half a creature is seldom worth a whole one to it. Not tuned: balance is parked.

Playing them on screen turned up an original bug: opening a chest very quickly after your own attack made the enemy
skip its turn. `patches/021-chest.patch` fixes it.

### Mercenaries (`patches/022-mercenaries.sh`, `patches/022-mercenaries.patch`)

Twelve creatures, each with a gold version, replace the 57 original mercenary cards. A mercenary plays in any lane, so it
pays for that: no trait, and about a quarter less Attack and Defense than a nation's creature of the same cost.
The effects named in brackets are new and in `MercenaryFloops.cs`; two of them reward a deck of several nations.

| Card | Cost | Attack/Defense | Floop | Replaces |
|---|---|---|---|---|
| Hired Blade | 1 | 4/2 | (1) Deal 2 Damage to creature in opposing lane. | Ninja, TravelinSkeleton, XMAS_SnowMan |
| Camp Cook | 1 | 1/5 | (1) Heal adjacent creatures 2 points. | Pig, SugarImp |
| Smooth Talker | 1 | 2/4 | (2) Creature in opposing lane cannot use its Floop ability next turn. | IceIceBaby, Mouthball |
| Old Campaigner | 2 | 5/8 | (1) Gain +1 Attack for each different nation among your creatures. (`ATKPerNation`) | FreezyJ, GreenSnakey, XMAS_ChadBear |
| Bounty Hunter | 2 | 6/7 | (2) Deal 3 Damage to creature in opposing lane. If that destroys it, gain 2 Magic Points this turn. (`Bounty`) | DevilEye, WhiteNinja |
| Field Barber | 2 | 2/11 | (1) Heal one of your creatures 4 points. | PeachDjini |
| Egg Smuggler | 3 | 5/15 | (3) An adjacent creature becomes Mounted. (`HatchMount`) | Earl, FutureScholar, IceKnight |
| Raptor Outrider, mounted | 3 | 9/11 | (2) Deal 4 Damage to any opposing creature. | FuriousChick, GhostNinja, GiantFoot |
| Turncoat | 4 | 9/17 | (3) Swap Attack with creature in opposing lane. (`SwapATK`) | Phyllis, Quadurai, HW_PolterClops |
| Siege Crew, mounted | 4 | 12/14 | (3) Deal 4 Damage to creature in opposing lane and its adjacent creatures. | Pickler, Rocktopus, XMAS_RainbowGnome |
| Free Company Captain | 5 | 11/25 | (4) Your creatures gain +1 Attack and +1 Defense for each different nation among them. (`BonusPerNation`) | PorcelainGuardian, TheMariachi, HW_UniKnight, GL_FisherFish |
| Unpaid Tyrannosaur, mounted | 5 | 18/17 | (1) Spend all your Magic Points. Deal 2 Damage to creature in opposing lane for each. (`SpendMagicDamage`) | TheDrooler, XMAS_Paladim, GL_BrainGooey |

- Mercenaries themselves do not count as a nation.
- A creature that got its mount from the Egg Smuggler shows "Hatchling". Its mount works like any other: when it is
  destroyed, the rider fights on.
- Gold cards become gold cards; the holiday cards, which had no plain version, become gold as well.
- A save with original mercenaries is copied to `game.before-mercenaries.json` before it is converted.

### Buildings (`patches/023-buildings.sh`, `patches/023-buildings.patch`)

Thirty-six buildings: fourteen for any army, twenty-two that only stand on their own nation's land. With Raptor Roost and Bone Cairn
they replace the 27 originals. The split between nations is uneven on purpose. There are no gold versions. Rarity is the cost, so rewards
treat 3 as uncommon and 4 as rare. Pictures and models are borrowed.

| Nation | Building | Cost | Effect | Replaces |
|---|---|---|---|---|
| Any army | Palisade | 1 | Creature in this lane gains +6 Defense. | BlueCastle, ElfTeePee, Pyramidia, Sphinx, FruitCake |
| Any army | Smithy | 1 | Creature in this lane gains +3 Attack. | RedDome, RedCastle, RedParthenon, SiloOfTruth |
| Any army | Barracks | 1 | Creature in this lane gains +2 Attack and +3 Defense. | SandCastle, GhostCastle, CaveOfSolitude, CandyIgloo |
| Any army | Field Hospital | 1 | Creature in this lane heals 4 Damage at the start of your turn. | NicelandsTower, ComfyCave, SandPyramid |
| Any army | Ballista Tower | 1 | When you play a creature in this lane, deal 4 Damage to creature in opposing lane. | PalaceOfBone, SpiritTower |
| Any army | Castle Moat | 1 | Opponent cannot play creatures that cost more than 3 in opposing lane. | ShadowPyramid |
| Any army | Training Yard | 1 | Floop ability of creature in this lane costs 1 less Magic Point. | Stonehenge, SchoolHouse, HauntedWindmill |
| Any army | Ransom Office | 1 | When your creature in this lane is destroyed, return it to your hand and discard this Building. | Mausoleum, PuffyCastle |
| Any army | Royal Stables | 2 | When you play a Mounted creature in this lane, it gains +3 Attack and +4 Defense. |  |
| Any army | Beacon Tower | 2 | When your creature in this lane is destroyed, adjacent creatures gain +3 Attack. |  |
| Any army | Mercenary Camp | 2 | When you play a creature in this lane, it gains +2 Attack and +2 Defense for each nation among your creatures. |  |
| Any army | Tax Office | 3 | Gain 1 Magic Point at the start of your turn. |  |
| Any army | Great Infirmary | 3 | All your creatures heal 3 Damage at the start of your turn. |  |
| Any army | Colosseum | 4 | Attacks of creatures in this lane and opposing lane deal double Damage. |  |
| Iron Dominion | Guard Post | 1 | Creature in this lane and adjacent creatures gain +2 Defense. |  |
| Iron Dominion | Gatehouse | 2 | Creature in this lane counts twice for Shield Wall. |  |
| Iron Dominion | Siege Workshop | 3 | Deal 3 Damage to creature in opposing lane at the start of your turn. |  |
| Iron Dominion | The Great Keep | 4 | All your creatures gain +5 Defense. |  |
| Emerald Collective | Hunter's Blind | 2 | Ambush works on every attack of creature in this lane. |  |
| Emerald Collective | Poison Garden | 3 | Creature in opposing lane gets POISON 3 at the start of your turn. |  |
| Ivory Sultanate | Caravanserai | 2 | Your Caravan gives 1 more Magic Point each turn. |  |
| Ivory Sultanate | Grand Bazaar | 3 | Draw 1 card at the start of your turn. |  |
| Pale Covenant | Tidy Graveyard | 1 | Creature in this lane gains +1 Defense for each creature in your Discard Pile. |  |
| Pale Covenant | Open Crypt | 2 | When your creature in this lane is destroyed, return another random one from your Discard Pile to your hand. |  |
| Pale Covenant | Royal Tomb | 4 | Each turn, if this lane is empty, put a random creature from your Discard Pile into it with 1 Defense. |  |
| Frostfang Clans | Fighting Pit | 1 | When you play a creature in this lane, deal 2 Damage to it. It gains +3 Attack. |  |
| Frostfang Clans | Mead Hall | 2 | Creature in this lane takes 3 less Damage while damaged. |  |
| Sapphire Armada | Fish Market | 1 | When your creature in this lane destroys a creature, gain 2 Magic Points next turn. |  |
| Sapphire Armada | Smuggler's Cove | 2 | When your creature in this lane damages the opposing Hero, draw 1 card. |  |
| Sapphire Armada | Cannon Fort | 3 | Deal 1 Damage to creature in opposing lane for each card in your hand at the start of your turn. |  |
| Jade Dynasty | Mountain Dojo | 2 | Creature in this lane can use its Floop ability twice each turn. |  |
| Jade Dynasty | Hall of Masters | 3 | Creature in this lane gains +1 Attack and +1 Defense each time one of your creatures uses a Floop ability. |  |
| Jade Dynasty | Palace of a Thousand Steps | 4 | Floop abilities of all your creatures cost 1 less Magic Point. |  |
| Skybound Order | Kite Tower | 1 | When you play a creature in this lane, draw 1 card. |  |
| Skybound Order | Launch Tower | 2 | Bombing Run of creature in this lane deals 2 more Damage. |  |
| Skybound Order | Bomb Factory | 3 | Deal 2 Damage to the opposing Hero at the start of your turn. |  |

Raptor Roost also replaces SunPyramid; Bone Cairn replaces Obelisx and Autoplucker.

- What a building always does is looked up when it is needed (`Buildings` in `LaneBuildings.cs`) and never stored on the creature, so it
  stays right when either of them moves or leaves. A creature kept alive only by a building's Defense is destroyed with the building.
- What a building does at a moment is a method of its class (`AnyArmyBuildings.cs`, `NationBuildings.cs`).
- Mountain Dojo readies its lane once a turn, whoever stands there, so Dojo, Palace and Hall together never Floop forever.
- Ransom Office and Open Crypt do nothing with a full hand of seven. Ransom Office then stays in its lane.
- Royal Tomb only raises creatures that may stand on that land. They rise while the turn begins and can be used that turn.
- Colosseum doubles once, even with one on each side of the lanes.
- Expeditions offer your own nation's buildings and those for any army. Starting and enemy decks have creatures only.
- The AI counts what a building does this round plus a small amount for later turns (`Worth`). It still spends its magic on creatures
  first: with two of a building in its deck it builds about once in five games. Valuing them higher didn't win it more games.
  Two of a building in place of two creatures win 40 to 52% against the same nation without (`SIM_MODE=buildings`).
- A save with original buildings is copied to `game.before-buildings.json` before it is converted.

### Spells (`patches/024-spells.sh`, `patches/024-spells.patch`)

Thirty-six spells: seventeen for any army, nineteen that need at least one lane of their nation's land, anywhere on your side. They replace
the 48 originals. Rarity is the cost, as with buildings, and there are no gold versions. Pictures and effects are borrowed.

| Nation | Spell | Cost | Effect | Replaces |
|---|---|---|---|---|
| Any army | Forced March | 1 | Move one of your creatures to an adjacent empty lane. | DarkPortal, WitchWay, BananaButt |
| Any army | Retreat | 1 | Return one of your creatures to your hand. | Teleport, PortalToNowhere, UFOabduction |
| Any army | Sell the Silver | 1 | Discard your hand. Gain 4 Magic Points. | Migraine, HotDogRain, ZazosMagicSeeds |
| Any army | Early Retirement | 1 | Destroy one of your creatures. Gain 4 Magic Points. | ThroneOfDoom, ThroneOfGloom, FieldOfNightmares |
| Any army | Boiling Oil | 1 | Deal 4 Damage to any opposing creature. | PsychicTempest, GrapeButt, ScrollOfBadBreath, ScrollOfFreshBreath |
| Any army | Arrow Storm | 2 | Deal 2 Damage to all opposing creatures. | ClairvoyantDaggerStorm, FallingStar |
| Any army | The King's Surgeon | 2 | Heal one of your creatures 10 points. | FountainOfForgiveness, SuperHug, BloodTransfusion |
| Any army | Sack of Bees | 2 | Choose an opposing creature. It cannot attack next turn. | PumaClaw, BoneWand, SnakeEyeRing |
| Any army | Borrowed Armor | 2 | Swap the Attack and Defense of one of your creatures. | CoughSyrup |
| Any army | Change of Plans | 2 | Shuffle your hand into your deck. Draw 5 cards. | CrystalBall |
| Any army | Digging Party | 2 | Return a Spell or Building from your Discard Pile to your hand. | IncredibleEgg, UnemptyCoffin |
| Any army | Battering Ram | 2 | Destroy any opposing Building. | CornScepter, TomeOfAnkhs |
| Any army | War Drums | 3 | Your creatures gain +3 Attack this turn. | BriefPower, ElfBlood, StrawberryButt, WizardRawk, LonelyHearts |
| Any army | Small Meteor | 3 | Deal 6 Damage to all creatures, including yours. | CerebralBloodstorm, PieStorm, Volcano, SkullJuice |
| Any army | Cut the Bridge | 4 | Opponent cannot play creatures next turn. | SpiritTorch, DoorOfStrength, UltimateMagicHands |
| Any army | Double Rations | 4 | All your creatures can use their Floop abilities again this turn. | TaxReduction, BlackholePendant |
| Any army | The King's Assassin | 5 | Destroy any opposing creature. | BubblegumButt, KungFuPower, SubliminalStrength, XMAS_MagicHotDogPie |
| Iron Dominion | Requisition Form | 1 | Put a random Building from your deck into your hand. |  |
| Iron Dominion | Form Up | 2 | Your creatures take 2 less Damage until your next turn. |  |
| Iron Dominion | Everyone Digs | 3 | Your creatures gain +4 Defense. |  |
| Emerald Collective | Poisoned Well | 2 | All opposing creatures get POISON 2. |  |
| Emerald Collective | Back into the Trees | 2 | Ambush works again on the next attack of all your Emerald creatures. |  |
| Ivory Sultanate | Collect the Tolls | 1 | Gain 1 Magic Point for each of your creatures. |  |
| Ivory Sultanate | Generous Offer | 3 | Return any opposing creature to its owner's hand. |  |
| Pale Covenant | Wake-up Call | 2 | Return a creature from your Discard Pile to your hand. |  |
| Pale Covenant | Black Candle | 2 | Destroy one of your creatures. Deal Damage equal to its Attack to any opposing creature. |  |
| Pale Covenant | Night of the Open Graves | 5 | Put random creatures from your Discard Pile into your empty lanes with 1 Defense. |  |
| Frostfang Clans | Spiced Mead | 2 | Deal 2 Damage to all your creatures. They gain +3 Attack. |  |
| Frostfang Clans | Ax-Throwing Contest | 3 | Each of your damaged creatures deals 3 Damage to creature in opposing lane. |  |
| Sapphire Armada | Message in a Bottle | 1 | Draw 1 card for each creature destroyed since your last turn. |  |
| Sapphire Armada | Boarding Party | 2 | Take a random card from your opponent's hand. |  |
| Sapphire Armada | Broadside | 3 | Deal 1 Damage to all opposing creatures for each card in your hand. |  |
| Jade Dynasty | Master's Lesson | 1 | One of your creatures can use its Floop ability again this turn. |  |
| Jade Dynasty | Perfect Morning | 4 | Floop abilities of your creatures cost 0 Magic Points this turn. |  |
| Skybound Order | Tailwind | 1 | Move one of your creatures to any empty lane. It gains +3 Attack this turn. |  |
| Skybound Order | Drop Everything | 3 | Deal 2 Damage to the opposing Hero for each of your creatures. |  |

- Each spell is a class named after its card (`AnyArmySpells.cs`, `NationSpells.cs`) on top of `OwnSpell.cs`. It says when it works, what
  happens and what it is worth. The AI's thinking runs the same code on the real board and puts everything back.
- Destroying a creature with a spell counts like any other death: riders get up and Undying works.
- Borrowed Armor never kills. A wounded creature keeps at least 1 Defense.
- Message in a Bottle counts since your last turn. You play cards before you fight, so "this turn" would nearly always be zero.
- Digging Party can't return another Digging Party, gear or mounts.
- Forced March and Tailwind may move a creature onto any land.
- Expeditions offer your own nation's spells and those for any army.
- The AI casts each spell rarely, 0 to 0.4 times a game with two in its deck, because creatures come first. Such decks win 35 to 58%
  against the same nation without (`SIM_MODE=spells`, 40 games each, so these numbers are rough).
- Two faults of the port, fixed here: the panel that slides in for a spell showed sample text instead of the card
  (`PanelManagerBattle.cs`), and a few effects were never cleaned up (`CWDestroyObject.cs`).
- A save with original spells is copied to `game.before-spells.json` before it is converted.

## Battle rules (from Card Wars, to adapt)

- 4 lanes per side; lane i faces enemy lane 3-i. One creature slot and one building slot per lane.
- Hero HP; an unblocked creature hits the hero directly when its opposing lane is empty.
- Cards cost points (0–5), points cap at 10. Hand 5 to start, max 7. Deck min 10, max 4 copies.
- Once-per-turn creature ability ("floop") costs points. Rename to "order".
- Leader with a cooldown ability (3–5 turns) becomes the commander.
- Optional timing ring for Hit/Crit/Miss, with auto-resolve. Same idea as Tape to Tape's skill layer.
- Deck-out: reshuffle and take damage (supply pressure).
- AI: score every legal play by resulting board value and take the best.
- Stat scale: keep Card Wars' numbers (ATK ~3, DEF ~13). DEF acts as health.

## Roguelite layer (from Tape to Tape and the genre research)

- Three acts, each ending in a boss warlord from one nation. Target run 45–90 minutes.
- Nations are the starting squads; unlock the others over time.
- Mercenary route: recruit from other nations mid-run.
- Camp pit stops with characters: Stablemaster (mounts), Drillmaster (train), Chronicler
  (talents), Field Surgeon, corrupt quartermaster (bribe), sacrifice a unit for a permanent bonus.
- Commander order usable once or twice a battle.
- Meta-progression widens options, it does not raise raw stats. Hades-style difficulty dial.
- Hidden pity counters on rare drops. Optional battle objectives for bonus loot.
- Chests can sit on lanes during battle and are looted after.

## Chests, quality and fusion

- Three chest tiers (working names): Supply, War, Royal.
- Nation chests guarantee a card from one nation (Card Wars' "Carnival" chests).
- Card quality: Standard, Gilded, Relic, plus one more rare tier (names to decide).
- Luck resource earned in play replaces gems (reroll or lock a slot when opening).
- Forge pit stop: fixed recipes of 1–3 ingredient cards make a named result for a cost.
  Recipes unlock by progress and show as silhouettes until found. Rider plus mount fuse into a
  named unit; two nations' cards can fuse into a hybrid mercenary.
- No real-money tiers, stamina timers or gem sinks.

## Prototype mapping: Card Wars factions to our nations

The port has five landscapes/factions. Stage 1 re-themes them as five nations (names and
colours only, no code change, in `patches/001-nation-names.sh`). Stage 2 adds the other three,
keeping the existing enum numbers stable because scenes and prefabs store them as raw numbers.

| Port internal name | Nation (stage 1) | Why |
|---|---|---|
| Plains | Iron Dominion | Open ground, armies |
| Sand | Ivory Sultanate | Desert |
| Swamp | Pale Covenant | Dark, graveyard feel |
| Cotton | Skybound Order | Clouds |
| Corn | Jade Dynasty | Golden highlands |
| Universal | Mercenary | Plays in any lane |
| Emerald (new) | Emerald Collective | Forest rangers |
| Frostfang (new) | Frostfang Clans | Snow, mountain |
| Sapphire (new) | Sapphire Armada | Coast, river |

Stage 2 adds the three new nations as new `Faction` / `LandscapeType` values (numbers 6, 7, 8,
so `Universal` and `None` stay at 5 and the numbers stored in scenes stay valid). Until they have
art, each new nation borrows an original landscape's look: Emerald uses Corn, Frostfang uses
Cotton, Sapphire uses Plains (see `NationExtensions.VisualBase`). Game rules use the real type.

Known leftovers:  the 3D landscapes, lane highlight effects, card art and card names are still
the original Card Wars art until the art pass.

## Stage 3: first cards for the new nations (placeholders)

`patches/003-new-nation-cards.sh` adds 18 creatures, 6 per new nation, cloned from existing
creatures (same stats, effects and art, new names), plus a 12-card enemy deck
`Nations_Test_Deck` (Emerald / Frostfang / Sapphire lanes) that quest 2 now fights. Winning
drops the new cards into your collection.

| Nation | Cards (cost order) | Cloned from faction |
|---|---|---|
| Emerald Collective | Emerald Scout, Treetop Archer, Raptor Flanker, Shade Agent, Warden of the Grove, Canopy Sentinel | Corn |
| Frostfang Clans | Frostfang Raider, Rimefeather Charger, Longhouse Berserker, Woolly Rhino Guard, Glacier Warchief, Skald of the North | Cotton |
| Sapphire Armada | Sapphire Marine, Spinosaur Reaver, Tide Captain, Armada Gunner, Admiral of the Deep, Marsh Ranger | Plains |

Their floops are listed under "Floops of the new nations".
Quest 2 has since moved to a gentler deck (`Nations_Quest2_Deck`); `Nations_Test_Deck` is kept
for the battle test. `NationStarterPack` gives the player one of each of the 18 cards if they own none.

## Nation identities

One always-on trait per nation, for every card of that nation, in `NationTraits.cs`:

| Nation | Trait | Rule |
|---|---|---|
| Iron Dominion | Shield Wall | +2 attack and -1 damage taken per Iron neighbor (an attack always does at least 1) |
| Emerald Collective | Ambush | first attack +33% |
| Ivory Sultanate | Caravan | 2 or more in play give +1 magic each turn |
| Pale Covenant | Undying | once per battle, your first creature to die survives on 1 health |
| Frostfang Clans | Blood Rage | +50% attack while hurt |
| Sapphire Armada | Plunder | defeating a creature in combat draws a card |
| Jade Dynasty | Discipline | floop costs 1 less, never below 1 |
| Skybound Order | Bombing Run | fighting a creature also hits the enemy hero for 2 |

Matchups are data (`db_RPS.json`): +25% damage, at least 1, no penalty the other way. In the ring
Iron, Frostfang, Emerald, Skybound, Ivory, Jade, Pale, Sapphire each nation beats the next two.

Pale cards with a beast have that instead of Undying (see "Core mechanic: mount and rider").

The enemy AI plans around all of this: for each card it could play, `BoardForecast` plays out the next
round with the real trait and matchup rules (its attacks, then the survivors' attacks back) and picks
the best result. It wins about 60% against the port's own AI with equal decks.

When a trait or matchup fires, `NationTraitEffect` floats its name over the creature in the nation's
colour, with one of the port's own particles. Discipline has no effect: it is already in the floop cost.

## Floops of the new nations

Set in `patches/008-new-floops.sh`. Costs are before Discipline. `GrudgeATKBonus` and `RecallAlly` are
our own effects; the rest reuse the port's. Animations are the port's in every case.

| Card | ATK/DEF | Cost | Floop |
|---|---|---|---|
| Emerald Scout | 2/5 | 1 | the enemy across cannot floop next turn |
| Treetop Archer | 6/7 | 2 | 4 damage to any enemy creature |
| Canopy Sentinel | 4/14 | 2 | protects one of your creatures from the next attack |
| Raptor Flanker | 10/13 | 2 | 4 damage to the enemy across and its neighbors |
| Shade Agent | 15/16 | 3 | next battle, attacks on the enemy across hit its hero instead |
| Warden of the Grove | 14/28 | 3 | +3 attack for your Emerald creatures |
| Frostfang Raider | 4/7 | 1 | 3 damage to the enemy across, 2 to itself |
| Rimefeather Charger | 8/12 | 1 | +3 attack, 3 damage to itself |
| Skald of the North | 7/11 | 2 | +2 attack for its neighbors |
| Longhouse Berserker | 10/16 | 2 | +1 attack per 2 damage taken, each damage counted once |
| Woolly Rhino Guard | 12/20 | 3 | +5 defense for itself and its neighbors |
| Glacier Warchief | 16/24 | 4 | nothing can be played in the lane across next turn |
| Sapphire Marine | 2/7 | 2 | +1 attack |
| Marsh Ranger | 9/9 | 1 | returns another of your creatures to your hand |
| Spinosaur Reaver | 7/14 | 2 | 3 damage to the enemy across, heals itself 3 |
| Tide Captain | 10/18 | 3 | returns the enemy across to its owner's hand |
| Armada Gunner | 14/23 | 3 | 3 damage to the enemy across and the enemy hero |
| Admiral of the Deep | 16/32 | 3 | draws 2 cards |

## Balance

`tools/balance.sh` plays thousands of quick battles without animation, every nation against every
other, using the real rules, cards and enemy AI on both sides. Win rates, before and after tuning:

| Nation | Before (40 HP) | After, 20 HP | After, 40 HP | After, 70 HP |
|---|---|---|---|---|
| Iron Dominion | 33% | 53% | 47% | 49% |
| Emerald Collective | 60% | 53% | 45% | 46% |
| Ivory Sultanate | 52% | 49% | 50% | 43% |
| Pale Covenant | 80% | 55% | 54% | 47% |
| Frostfang Clans | 41% | 40% | 48% | 54% |
| Sapphire Armada | 35% | 38% | 50% | 64% |
| Jade Dynasty | 51% | 61% | 51% | 41% |
| Skybound Order | 47% | 50% | 54% | 56% |

Tuning was the trait numbers above, new Frostfang and Sapphire stats (`008-new-floops.sh`), and about
12% less attack for Pale creatures (`009-balance.sh`). Tuned at 40 HP: in short battles Jade is ahead,
in long ones Sapphire.

- The side going first wins 72-78% of these battles, whatever the nations. Not fixed yet.
- Decks are creatures only, with commander abilities off. Spells, buildings, commanders and human
  play are not measured.

## Offline only

The game makes no connections: no sign-in, no save upload, no content downloads, no tracking. The switch is
`Offline.cs`; `patches/014-offline.*` makes every place that used the network ask it, and takes the port author's
server out of `server_settings.json`. The original game's Kochava tracking is off regardless of the switch.

- The save is `game.json` in Unity's data folder for the game, the same file as before.
- `game.backup.json` is the save as it was when the game last started. If `game.json` can't be read, the backup
  takes its place and the broken file is kept as `game.broken.json`.
- Card files the old server sent earlier are ignored, because they would hide ours.
- Deck Wars says "Connection Failed"; the account transfer buttons are hidden.
- The save is not copied to other computers. For that, run a server of our own, put its address in
  `server_settings.json` and set `Offline.On` to false.

## Automated battle test

`tools/battle-test.sh` plays a real battle from boot to combat with a fresh save and reports
creature damage, exceptions and pictures. It fails if creatures never damage each other or
anything throws. With `BOT_DECK_BUILDER=1` it first builds a deck
and picks landscapes in the deck builder. It plays the player's floops too. `NationCheck.Run` checks the trait rules, and that the AI's forecast equals the real damage. It plays gear on the player's
creatures, and `BOT_RING=Hit|Crit|Miss` taps the battle ring. `BOT_RUN=Swamp` plays an Expedition of that nation
through its own screens instead. `BOT_CAST=Spell_NC7_ArrowStorm,...` casts each of those spells once and takes a picture after it.
Not covered yet: the commander ability and the shop. Note that the port replaces Unity's `Debug` class with one that
prints nothing, so use `UnityEngine.Debug` when a message has to appear.

## Workflow

- The Card Wars port is a decompiled commercial game: reference and prototype base only, never
  published. Everything is replaced over time; the clean rewrite is the fallback.
- `overlay/` holds only the files we change. `setup.sh` builds `unity-project/` from the pinned
  port commit plus the overlay. `tools/capture.sh` copies edits made in Unity back into `overlay/`.
- Unity version: see `UNITY_VERSION`. The Unity Editor can't be run in the cloud session unless
  sign-in and a license are set up there; otherwise the local machine is the build loop.

## Open questions

- Balance work is parked until more of the game exists.
- Going first is a big advantage: give the second player extra magic?
- Names for the third chest tier and the fourth quality tier.
- Timing ring: keep, or auto-resolve only?
- Run length target: 45 or 90 minutes.
- Tone: serious war-painting, or lighter?
