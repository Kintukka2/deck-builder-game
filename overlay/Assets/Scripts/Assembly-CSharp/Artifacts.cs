using System;
using System.Collections.Generic;
using System.Linq;

// Artifacts: bonuses for the player's whole army that last until an Expedition ends. Every nation starts with its
// own; elites and the Paymaster have the others. The pictures are Resources/Expedition/<name>.png.
public enum Artifact
{
	None,
	TowerShield,
	MuddyBoots,
	CaravanBell,
	SecondCoffin,
	CrackedHorn,
	CaptainsLedger,
	PracticeMat,
	BombRack,
	RationTin,
	SilverTooth,
	WarMap,
	OldWhetstone,
	DentedHelmet,
	RainBarrel,
	LuckyClaw,
	SpareSaddle,
	MasonsToolbox,
	GeneralsWhistle,
	CarrierPigeon,
	BrokenCrown,
	ButchersHook,
	CursedThrone,
	BlackFlag,
	EmptyChair          // new artifacts go last: saved runs store the number
}

public enum ArtifactRarity
{
	Nation,             // what an army starts with; never found
	Common,
	Uncommon,
	Rare
}

public static class Artifacts
{
	public const int TIN_HEAL = 3;
	public const int TOOTH_SILVER = 10;
	public const int CROWN_HEALTH = 5;
	public const int CHAIR_HEALTH = 10;
	private const int BELL_MAGIC = 2;
	private const int WHETSTONE_ATTACK = 3;
	private const int HELMET_COVER = 4;
	private const int WHISTLE_TURN = 3;
	private const int WHISTLE_CARDS = 2;
	private const int FLAG_ATTACK = 3;
	private const int FLAG_DEFENSE = 2;
	private const int HORN_DAMAGE = 1;

	private class Entry
	{
		public string Name;
		public ArtifactRarity Rarity;
		public LandscapeType Nation = LandscapeType.None;
		public string Text;
		public string Flavor;
	}

	private static Entry Of(LandscapeType nation, string name, string text, string flavor)
	{
		return new Entry { Name = name, Nation = nation, Rarity = ArtifactRarity.Nation, Text = text, Flavor = flavor };
	}

	private static Entry Any(ArtifactRarity rarity, string name, string text, string flavor)
	{
		return new Entry { Name = name, Rarity = rarity, Text = text, Flavor = flavor };
	}

	private static readonly Dictionary<Artifact, Entry> All = new Dictionary<Artifact, Entry>
	{
		{ Artifact.TowerShield, Of(LandscapeType.Plains, "Tower Shield", "The first creature you play each battle counts twice for Shield Wall.",
			"It takes two people to carry it, and a good deal more to get past it.") },
		{ Artifact.MuddyBoots, Of(LandscapeType.Emerald, "Muddy Boots", "Your first Ambush each battle deals double Damage.",
			"The patrol walked past twice and found nothing but a pair of boots.") },
		{ Artifact.CaravanBell, Of(LandscapeType.Sand, "Caravan Bell", "Start each battle with 2 more Magic Points.",
			"When the lead animal wears it, the whole road knows that there is water for sale.") },
		{ Artifact.SecondCoffin, Of(LandscapeType.Swamp, "Second Coffin", "Undying works twice each battle.",
			"\"We ordered two, just in case.\" - gravedigger") },
		{ Artifact.CrackedHorn, Of(LandscapeType.Frostfang, "Cracked Horn", "Your creatures take 1 Damage when you play them.",
			"It cracked on the night it called three villages out into the snow.") },
		{ Artifact.CaptainsLedger, Of(LandscapeType.Sapphire, "Captain's Ledger", "Your first Plunder each battle draws 1 more card.",
			"Everything on these pages used to belong to someone else.") },
		{ Artifact.PracticeMat, Of(LandscapeType.Corn, "Practice Mat", "Your first Floop each battle costs 0 Magic Points.",
			"Forty years of morning bows have worn two hollows where the knees go.") },
		{ Artifact.BombRack, Of(LandscapeType.Cotton, "Bomb Rack", "Bombing Run deals 1 more Damage.",
			"\"Count them before you take off, and again if you land hard.\" - ground crew") },

		{ Artifact.RationTin, Any(ArtifactRarity.Common, "Ration Tin", "Heal 3 more after each win.",
			"The label says chicken, but the bone inside is as long as your arm.") },
		{ Artifact.SilverTooth, Any(ArtifactRarity.Common, "Silver Tooth", "Gain 10 more Silver after each win.",
			"An old mercenary left it to the company, because it was all he had.") },
		{ Artifact.WarMap, Any(ArtifactRarity.Common, "War Map", "Draw 1 more card at the start of each battle.",
			"The red line is the way they came, and the cross is where they lost the road.") },
		{ Artifact.OldWhetstone, Any(ArtifactRarity.Common, "Old Whetstone", "The first creature you play each battle gains +3 Attack.",
			"You can hear it on the night before a battle, all along the row of tents.") },
		{ Artifact.DentedHelmet, Any(ArtifactRarity.Common, "Dented Helmet", "The first attack on your Hero each battle deals 4 less Damage.",
			"The last owner walked away from the stone that made that dent.") },
		{ Artifact.RainBarrel, Any(ArtifactRarity.Common, "Rain Barrel", "The first time you run out of cards each battle, hunger deals no Damage.",
			"It stands under the corner of the cook's tent, and it has never been empty.") },
		{ Artifact.LuckyClaw, Any(ArtifactRarity.Common, "Lucky Claw", "Card rewards show 4 cards.",
			"\"It works. I have only lost the one hand.\" - mercenary") },
		{ Artifact.SpareSaddle, Any(ArtifactRarity.Common, "Spare Saddle", "Mounts cost 1 less Magic Point.",
			"It was cut to fit any animal, and so far none of them like it.") },

		{ Artifact.MasonsToolbox, Any(ArtifactRarity.Uncommon, "Mason's Toolbox", "Buildings cost 1 less Magic Point.",
			"The hammer in it is older than the town hall it built.") },
		{ Artifact.GeneralsWhistle, Any(ArtifactRarity.Uncommon, "General's Whistle", "Draw 2 cards at the start of your third turn.",
			"Two short notes mean forward, and nobody has ever heard the one for retreat.") },
		{ Artifact.CarrierPigeon, Any(ArtifactRarity.Uncommon, "Carrier Pigeon", "Your first Spell each battle costs 0 Magic Points.",
			"It has crossed the front line eleven times and is still afraid of thunder.") },
		{ Artifact.BrokenCrown, Any(ArtifactRarity.Uncommon, "Broken Crown", "Elites and the boss start with 5 less health.",
			"The king threw it at the messenger, and then he sent for the goldsmith.") },
		{ Artifact.ButchersHook, Any(ArtifactRarity.Uncommon, "Butcher's Hook", "Heal your Hero 1 point when you destroy a creature.",
			"The camp cook wants it back, so remember to wash it.") },

		{ Artifact.CursedThrone, Any(ArtifactRarity.Rare, "Cursed Throne", "Gain 1 more Magic Point each turn. You no longer heal after wins.",
			"Everyone who sat in it was given a kingdom, and none of them slept again.") },
		{ Artifact.BlackFlag, Any(ArtifactRarity.Rare, "Black Flag", "Your creatures have +3 Attack and -2 Defense.",
			"When it goes up, the other side knows that there will be no prisoners.") },
		{ Artifact.EmptyChair, Any(ArtifactRarity.Rare, "Empty Chair", "Draw 1 more card each turn. Your maximum health drops by 10.",
			"They set it by the fire every night, although she is not coming back.") }
	};

	public static string Name(Artifact artifact)
	{
		return All[artifact].Name;
	}

	public static string Text(Artifact artifact)
	{
		return All[artifact].Text;
	}

	public static string Flavor(Artifact artifact)
	{
		return All[artifact].Flavor;
	}

	public static ArtifactRarity Rarity(Artifact artifact)
	{
		return All[artifact].Rarity;
	}

	public static bool Exists(Artifact artifact)
	{
		return All.ContainsKey(artifact);
	}

	public static Artifact StartOf(LandscapeType nation)
	{
		return All.First(entry => entry.Value.Nation == nation).Key;
	}

	// What can be found on the road.
	public static IEnumerable<Artifact> Found
	{
		get { return All.Where(entry => entry.Value.Rarity != ArtifactRarity.Nation).Select(entry => entry.Key); }
	}

	// ---- in battle ----
	// Only the player of an Expedition has any. What is used up comes back with the next battle.

	private static readonly List<Artifact> carried = new List<Artifact>();
	private static readonly HashSet<Artifact> spent = new HashSet<Artifact>();
	private static int owner = -1;
	private static int turns;
	private static bool playedCreature;
	private static CreatureScript first;        // the first creature played this battle

	// Raised whenever an artifact does something, with a word or two about what. For the bar on the battle screen.
	public static event Action<Artifact, string> Used;

	public static void Begin(IEnumerable<Artifact> artifacts, PlayerType side)
	{
		End();
		carried.AddRange(artifacts);
		owner = (int)side;
	}

	public static void End()
	{
		carried.Clear();
		spent.Clear();
		owner = -1;
		turns = 0;
		playedCreature = false;
		first = null;
	}

	// The balance simulator lets the two sides change places every turn.
	public static void SwapSeats()
	{
		owner = (owner < 0) ? owner : 1 - owner;
	}

	public static bool Has(int side, Artifact artifact)
	{
		return side == owner && carried.Contains(artifact);
	}

	public static bool Ready(int side, Artifact artifact)
	{
		return Has(side, artifact) && !spent.Contains(artifact);
	}

	// Nothing left to do in this battle.
	public static bool IsSpent(Artifact artifact)
	{
		return spent.Contains(artifact);
	}

	private static void Tell(Artifact artifact, string what)
	{
		if (Used != null)
		{
			Used(artifact, what);
		}
	}

	// True once a battle.
	private static bool Spend(int side, Artifact artifact, string what)
	{
		if (!Ready(side, artifact))
		{
			return false;
		}
		spent.Add(artifact);
		Tell(artifact, what);
		return true;
	}

	// After everything else at the start of a turn, also the ordinary draw.
	public static void StartTurn(GameState game, PlayerType player)
	{
		int side = (int)player;
		if (side != owner)
		{
			return;
		}
		turns++;
		if (turns == 1)
		{
			if (Spend(side, Artifact.CaravanBell, "+" + BELL_MAGIC + " Magic"))
			{
				game.AddMagicPoints(player, BELL_MAGIC, false);
			}
			if (Spend(side, Artifact.WarMap, "+1 card"))
			{
				game.DrawCard(player);
			}
		}
		if (Has(side, Artifact.CursedThrone))
		{
			game.AddMagicPoints(player, 1, false);
			Tell(Artifact.CursedThrone, "+1 Magic");
		}
		if (Has(side, Artifact.EmptyChair))
		{
			game.DrawCard(player);
			Tell(Artifact.EmptyChair, "+1 card");
		}
		if (turns == WHISTLE_TURN && Spend(side, Artifact.GeneralsWhistle, "+" + WHISTLE_CARDS + " cards"))
		{
			for (int i = 0; i < WHISTLE_CARDS; i++)
			{
				game.DrawCard(player);
			}
		}
	}

	// Right after a creature was played from the hand.
	public static void Played(CreatureScript creature)
	{
		int side = (int)creature.Owner;
		if (side != owner)
		{
			return;
		}
		if (Has(side, Artifact.CrackedHorn) && creature.Health > HORN_DAMAGE)
		{
			creature.Damage += HORN_DAMAGE;
			Tell(Artifact.CrackedHorn, "-" + HORN_DAMAGE);
		}
		if (playedCreature)
		{
			return;
		}
		playedCreature = true;
		first = creature;
		if (Spend(side, Artifact.OldWhetstone, "+" + WHETSTONE_ATTACK + " Attack"))
		{
			creature.ATKMod += WHETSTONE_ATTACK;
		}
		if (Has(side, Artifact.TowerShield) && NationTraits.Has(creature.Data.Form.Faction, Faction.Plains))
		{
			Tell(Artifact.TowerShield, "x2 Shield Wall");
		}
	}

	// What playing this card would add: for the AI's forecast.
	public static void Expect(int side, int defense, ref int attack, ref int wounds)
	{
		wounds += (Has(side, Artifact.CrackedHorn) && defense - wounds > HORN_DAMAGE) ? HORN_DAMAGE : 0;
		attack += (Ready(side, Artifact.OldWhetstone) && !playedCreature) ? WHETSTONE_ATTACK : 0;
	}

	// Tower Shield. creature is null for one that is only being thought about.
	public static int ExtraWall(int side, CreatureScript creature)
	{
		return (Has(side, Artifact.TowerShield) && ((creature == null) ? !playedCreature : creature == first)) ? 1 : 0;
	}

	public static bool DoublesAmbush(int side)
	{
		return Ready(side, Artifact.MuddyBoots);
	}

	public static void Ambushed(int side)
	{
		Spend(side, Artifact.MuddyBoots, "x2 Damage");
	}

	public static int ExtraBombs(int side)
	{
		return Has(side, Artifact.BombRack) ? 1 : 0;
	}

	// Second Coffin: this time Undying isn't used up.
	public static bool SparesUndying(int side)
	{
		return Spend(side, Artifact.SecondCoffin, "Undying");
	}

	public static void Plundered(GameState game, PlayerType player)
	{
		if (Spend((int)player, Artifact.CaptainsLedger, "+1 card"))
		{
			game.DrawCard(player);
		}
	}

	public static int FlagAttack(int side)
	{
		return Has(side, Artifact.BlackFlag) ? FLAG_ATTACK : 0;
	}

	// Never kills: a creature keeps at least 1 Defense.
	public static int FlagDefense(int side, int defense)
	{
		return Has(side, Artifact.BlackFlag) ? -Math.Min(FLAG_DEFENSE, Math.Max(0, defense - 1)) : 0;
	}

	// An attack on the Hero.
	public static int Helmet(int damage)
	{
		return Math.Max(0, damage - HELMET_COVER);
	}

	public static int GuardHero(PlayerType hero, int damage)
	{
		if (damage <= 0 || !Spend((int)hero, Artifact.DentedHelmet, "-" + (damage - Helmet(damage)) + " Damage"))
		{
			return damage;
		}
		return Helmet(damage);
	}

	public static bool StopsHunger(PlayerType player)
	{
		return Spend((int)player, Artifact.RainBarrel, "No hunger");
	}

	// A creature of the other side was destroyed.
	public static void Fallen(GameState game, CreatureScript dead)
	{
		PlayerType killer = !dead.Owner;
		if (Has((int)killer, Artifact.ButchersHook) && game.GetHealth(killer) > 0 && game.GetHealth(killer) < game.GetMaxHealth(killer))
		{
			game.SetHealth(killer, game.GetHealth(killer) + 1);
			GameDataScript.GetInstance().UpdateText();
			Tell(Artifact.ButchersHook, "+1 health");
		}
	}

	// ---- what things cost ----

	// Gear and mounts are spells to the port, but not to the player.
	private static bool IsSpell(CardForm card)
	{
		return card.Type == CardType.Spell && card.Gear == Gear.None && card.Steed == Steed.None;
	}

	public static int Cost(PlayerType player, CardForm card, int cost)
	{
		int side = (int)player;
		if (side != owner)
		{
			return cost;
		}
		if (IsSpell(card) && Ready(side, Artifact.CarrierPigeon))
		{
			return 0;
		}
		bool cheaper = (card.Steed != Steed.None && Has(side, Artifact.SpareSaddle)) || (card.Type == CardType.Building && Has(side, Artifact.MasonsToolbox));
		return cheaper ? Math.Max(0, cost - 1) : cost;
	}

	// Once the cost of a card has been paid.
	public static void Paid(PlayerType player, CardForm card)
	{
		if (IsSpell(card))
		{
			Spend((int)player, Artifact.CarrierPigeon, "Free Spell");
		}
	}

	public static int FloopCost(PlayerType player, int cost)
	{
		return Ready((int)player, Artifact.PracticeMat) ? 0 : cost;
	}

	public static void Flooped(PlayerType player)
	{
		Spend((int)player, Artifact.PracticeMat, "Free Floop");
	}
}
