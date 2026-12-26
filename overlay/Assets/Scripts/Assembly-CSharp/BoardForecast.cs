using System;
using System.Collections.Generic;

// How the enemy AI judges the board: it plays out the coming round and values what is left.
// Its creatures attack (it always decides right before its own attack), survivors hit back, and traits,
// matchups and gear count in every hit; crits and dodges count for what they do on average. A "what if" is judged by playing out a changed copy of the board.
// The port's own scoring (GameState.ScoreBoard) only compared attack and health lane by lane.
public static class BoardForecast
{
	private const int CARAVAN_VALUE = 3;    // +1 magic a turn, for about three turns
	private const int UNDYING_VALUE = 3;    // a death still to come back from
	private const int WIN_VALUE = 1000;
	private const int GEAR_VALUE = 5;       // for the rounds after this one; a card in hand is worth 3
	private const float SURE_HIT = 0.1f;    // Falconer's Eye: the blocks it avoids, as a share of the damage

	// The two switches exist for the balance simulator, which plays the different AIs against each other.
	public static bool Enabled = true;      // off: the port's own scoring
	public static bool Traits = true;       // off: plays the round out but knows nothing of traits

	private struct Fighter
	{
		public bool Present;
		public Faction Nation;
		public int Attack;
		public int Defense;
		public int Health;
		public bool HasAttacked;
		public int Lives;               // how often Undying can still save this side's creatures
		public bool Mounted;
		public int FallenAttack;        // once the mount or rider is gone
		public int FallenDefense;
		public Steed Steed;
		public Gear Gear;
		public int GearValue;
		public float Crit;
		public bool NetUsed;
		public int Poison;
		public bool Stunned;
		public int Braced;
		public bool Guarding;
		public bool DoubleWall;
		public bool DoubleBombs;
		public bool Mourning;
		public bool Evading;
		public bool FormedUp;
		public int WallWeight;          // what our own buildings do in its lane: Settle
		public bool AlwaysAmbush;
		public bool Arena;
		public int MeadCover;
		public int ExtraBombs;
		public bool Boots;              // the next Ambush of this side deals double Damage
		public bool Riveted;            // its gear is lost with it
		public bool PaysForHeroHits;
		public bool Returned;           // destroyed next to a Mourner: back in its owner's hand

		public bool CanSurviveDeath
		{
			get { return Mounted || (Traits && NationTraits.Has(Nation, Faction.Swamp) && Lives > 0); }
		}
	}

	// What the buildings of a lane and its side's artifacts mean to whoever fights there. creature is null when it isn't in play yet.
	private static void Settle(ref Fighter fighter, Lane lane, int side, CreatureScript creature)
	{
		fighter.WallWeight = Buildings.WallWeight(lane) + Artifacts.ExtraWall(side, creature);
		fighter.Boots = Artifacts.DoublesAmbush(side);
		fighter.AlwaysAmbush = Buildings.AlwaysAmbush(lane);
		fighter.Arena = Buildings.IsArena(lane);
		fighter.MeadCover = Buildings.MeadCover(lane);
		fighter.ExtraBombs = Buildings.ExtraBombs(lane) + Artifacts.ExtraBombs(side);
		fighter.PaysForHeroHits = Buildings.PaysForHeroHits(lane);
	}

	private static int Lives(GameState game, int side, Mount mount)
	{
		return (mount != Mount.None) ? 0 : (game.UndyingUsed[side] ? 0 : 1) + (Artifacts.Ready(side, Artifact.SecondCoffin) ? 1 : 0);
	}

	// Score of player's side minus the other side's. lane and item: as if item were played there.
	public static int Score(GameState game, PlayerType player, CardItem item, Lane lane)
	{
		Fighter[,] board = Read(game);
		int attack = Buildings.ATK(game, player, lane), defense = Buildings.DEF(game, player, lane), wounds = 0;
		LaneBuilding building = Buildings.On<LaneBuilding>(lane);
		if (building != null)
		{
			building.Expect(item, ref attack, ref defense, ref wounds);
		}
		defense += Artifacts.FlagDefense((int)player, item.DEF + defense);
		Artifacts.Expect((int)player, item.DEF + defense, ref attack, ref wounds);
		board[(int)player, lane.Index] = new Fighter
		{
			Present = true,
			Nation = item.Form.Faction,
			Attack = item.ATK + attack,
			Defense = item.DEF + defense,
			Health = item.DEF + defense - wounds,
			Lives = Lives(game, (int)player, Mounts.KindOf(item)),
			Mounted = Mounts.KindOf(item) != Mount.None,
			FallenAttack = Mounts.Survivor(Mounts.KindOf(item), item.OwnATK) + attack,
			FallenDefense = Mounts.Survivor(Mounts.KindOf(item), item.OwnDEF) + defense,
			Steed = (item.Saddled == null) ? Steed.None : item.Saddled.Steed,
			Gear = (item.Riveted == null) ? Gear.None : item.Riveted.Gear,
			GearValue = (item.Riveted == null) ? 0 : item.Riveted.BaseVal1,
			Crit = Gears.CritBonus(item.Riveted),
			Riveted = item.Riveted != null,
			DoubleWall = game.DoubleWall[(int)player],
			DoubleBombs = game.DoubleBombs[(int)player],
			FormedUp = game.FormedUp[(int)player]
		};
		Settle(ref board[(int)player, lane.Index], lane, (int)player, null);
		int[] magic = new int[2];
		magic[(int)player] = -item.Form.DetermineCost(player);
		return Judge(game, (int)player, board, null, new int[2], magic);
	}

	// As if the creature in this lane wore this gear, or rode this mount.
	public static int ScoreGear(GameState game, PlayerType player, CardItem gear, Lane lane)
	{
		Fighter[,] board = Read(game);
		CreatureScript wearer = lane.GetCreature();
		CardItem worn = wearer.GearCard, ridden = wearer.SteedCard;
		bool used = wearer.NetUsed, onFoot = wearer.OnFoot;
		if (gear.Form.Steed != Steed.None)
		{
			wearer.SteedCard = gear;
			wearer.OnFoot = false;
		}
		else
		{
			wearer.GearCard = gear;
			wearer.NetUsed = false;
		}
		board[(int)player, lane.Index] = Read(wearer);
		wearer.GearCard = worn;
		wearer.SteedCard = ridden;
		wearer.OnFoot = onFoot;
		wearer.NetUsed = used;
		int[] magic = new int[2];
		magic[(int)player] = -gear.Form.DetermineCost(player);
		return Judge(game, (int)player, board, null, new int[2], magic);
	}

	// As if the lanes, heroes and magic were changed by these amounts.
	public static int Score(GameState game, PlayerType player, StatMod[,] mods, int[] health, int[] magic)
	{
		Fighter[,] board = Read(game);
		int[,] damage = new int[2, 4];
		for (int side = 0; side < 2; side++)
		{
			for (int i = 0; i < 4; i++)
			{
				// Read every wall before anyone falls: the port deals damage to all targets of one effect.
				damage[side, i] = (mods[side, i].DEF < 0) ? Soften(board, -mods[side, i].DEF, side, i) : -mods[side, i].DEF;
			}
		}
		for (int side = 0; side < 2; side++)
		{
			for (int i = 0; i < 4; i++)
			{
				if (!board[side, i].Present)
				{
					continue;
				}
				board[side, i].Attack = Math.Max(0, board[side, i].Attack + mods[side, i].ATK);
				board[side, i].FallenAttack = Math.Max(0, board[side, i].FallenAttack + mods[side, i].ATK);
				board[side, i].Health -= damage[side, i];
				board[side, i].Defense = Math.Max(board[side, i].Defense, board[side, i].Health);
				if (board[side, i].Health <= 0 && board[side, i].CanSurviveDeath)
				{
					Survive(board, side, i);
				}
				board[side, i].Present = board[side, i].Health > 0;
			}
		}
		return Judge(game, (int)player, board, mods, health, magic);
	}

	public static int Score(GameState game, PlayerType player)
	{
		return Judge(game, (int)player, Read(game), null, new int[2], new int[2]);
	}

	// How much the enemy would gain from flooping this creature: what stopping it is worth.
	// Some floops ask what other floops are worth, and blockers on both sides could ask each other
	// forever (in the port that crashed the game), so a question inside a question gets no answer.
	private static bool asking;

	public static int BlockingValue(CreatureScript target)
	{
		if (asking || target.FloopDisabled || !target.CanFloop())
		{
			return 0;
		}
		asking = true;
		try
		{
			return Math.Max(0, target.EvaluateAbility() - Score(GameState.Instance, target.Owner));
		}
		finally
		{
			asking = false;
		}
	}

	// Damage attacker's next attack will do to target, traits included.
	public static int Hit(CreatureScript attacker, CreatureScript target)
	{
		Fighter[,] board = Read(GameState.Instance);
		return Hit(board, (int)attacker.Owner, attacker.CurrentLane.Index, (int)target.Owner, target.CurrentLane.Index);
	}

	private static Fighter Read(CreatureScript creature)
	{
		Mount mount = Mounts.KindOf(creature);
		CardForm riding = Mounts.Riding(creature);
		int attack = Buildings.ATK(creature), defense = Buildings.DEF(creature);
		var fighter = new Fighter
		{
			Present = true,
			Nation = creature.Data.Form.Faction,
			Attack = creature.ATK,
			Defense = creature.DEF,
			Health = creature.Health,
			HasAttacked = creature.HasAttacked,
			Lives = Lives(creature.GameInstance, (int)creature.Owner, mount),
			Mounted = Mounts.Ready(creature),
			FallenAttack = Math.Max(0, (int)((Mounts.Survivor(mount, creature.Data.OwnATK) + creature.ATKMod + attack) * creature.ATKFactor)),
			FallenDefense = Math.Max(1, (int)((Mounts.Survivor(mount, creature.Data.OwnDEF) + creature.DEFMod + defense) * creature.DEFFactor)),
			Steed = (riding == null) ? Steed.None : riding.Steed,
			Gear = creature.Gear,
			GearValue = (creature.GearCard == null) ? 0 : creature.GearCard.Val1,
			Crit = Gears.CritBonus(creature),
			Riveted = creature.GearCard != null && Gears.IsRiveted(creature),
			NetUsed = creature.NetUsed,
			Poison = creature.Poison,
			Stunned = creature.CantAttack,
			Braced = creature.Braced,
			Guarding = creature.Guarding,
			DoubleWall = creature.GameInstance.DoubleWall[(int)creature.Owner],
			DoubleBombs = creature.GameInstance.DoubleBombs[(int)creature.Owner],
			Mourning = creature.Mourning,
			Evading = creature.Evading,
			FormedUp = creature.GameInstance.FormedUp[(int)creature.Owner]
		};
		Settle(ref fighter, creature.CurrentLane, (int)creature.Owner, creature);
		return fighter;
	}

	private static Fighter[,] Read(GameState game)
	{
		Fighter[,] board = new Fighter[2, 4];
		for (int side = 0; side < 2; side++)
		{
			for (int i = 0; i < 4; i++)
			{
				if (game.LaneHasCreature(side, i))
				{
					board[side, i] = Read(game.GetCreature(side, i));
				}
			}
		}
		return board;
	}

	// Neighbors that strengthen the Shield Wall of the creature in this lane.
	private static int Allies(Fighter[,] board, int side, int lane)
	{
		if (!Traits || !NationTraits.Has(board[side, lane].Nation, Faction.Plains))
		{
			return 0;
		}
		int allies = 0;
		for (int i = lane - 1; i <= lane + 1; i += 2)
		{
			if (i >= 0 && i < 4 && board[side, i].Present && board[side, i].Nation == Faction.Plains)
			{
				allies += board[side, i].WallWeight;
			}
		}
		return board[side, lane].DoubleWall ? allies * 2 : allies;
	}

	// The lane of whoever takes a hit aimed at this one: Formation.Defender.
	private static int Defender(Fighter[,] board, int side, int lane)
	{
		int guard = lane;
		for (int i = lane - 1; i <= lane + 1 && !board[side, lane].Guarding; i += 2)
		{
			if (i >= 0 && i < 4 && board[side, i].Present && board[side, i].Guarding && (guard == lane || board[side, i].Health > board[side, guard].Health))
			{
				guard = i;
			}
		}
		return guard;
	}

	// What lasts until this side's turn starts: Formation.StartTurn.
	private static void StartTurn(Fighter[,] board, int side)
	{
		for (int i = 0; i < 4; i++)
		{
			board[side, i].Braced = 0;
			board[side, i].Guarding = board[side, i].DoubleWall = board[side, i].DoubleBombs = board[side, i].Mourning = board[side, i].Evading = board[side, i].FormedUp = false;
		}
	}

	// Attack from War Banners next to this lane.
	private static int Rally(Fighter[,] board, int side, int lane)
	{
		int bonus = 0;
		for (int i = lane - 1; i <= lane + 1; i += 2)
		{
			if (i >= 0 && i < 4 && board[side, i].Present && board[side, i].Gear == Gear.WarBanner)
			{
				bonus += board[side, i].GearValue;
			}
		}
		return bonus;
	}

	private static int Strike(Fighter[,] board, int side, int lane, Faction? target)
	{
		Fighter attacker = board[side, lane];
		int attack = attacker.Attack + ((attacker.Attack > 0) ? Rally(board, side, lane) : 0);
		if (!Traits)
		{
			return attacker.Arena ? Buildings.Arena(attack) : attack;
		}
		int ambush = NationTraits.AmbushBonus(attacker.Nation, attacker.Attack, attacker.HasAttacked && !attacker.AlwaysAmbush);
		float health = (attacker.Defense <= 0) ? 1f : (float)attacker.Health / attacker.Defense;
		attack += NationTraits.WallAttack(attacker.Attack, Allies(board, side, lane))
			+ ambush
			+ NationTraits.RageBonus(attacker.Nation, attacker.Attack, health)
			+ NationTraits.MatchupBonus(attacker.Nation, attacker.Attack, target);
		attack = (ambush > 0 && attacker.Boots) ? attack * 2 : attack;
		return attacker.Arena ? Buildings.Arena(attack) : attack;
	}

	private static int Hit(Fighter[,] board, int side, int lane, int foe, int foeLane)
	{
		return Soften(board, Strike(board, side, lane, board[foe, foeLane].Nation), foe, foeLane);
	}

	// Damage on average, with the attacker's crits and the target's dodges.
	private static int Average(int damage, Fighter attacker, Fighter? target)
	{
		float share = 1f + attacker.Crit;
		if (target.HasValue && attacker.Gear == Gear.FalconersEye)
		{
			share += SURE_HIT;
		}
		else if (target.HasValue && target.Value.Gear == Gear.FeatheredCloak)
		{
			share -= target.Value.GearValue / 100f;
		}
		return (share == 1f) ? damage : Math.Max(1, (int)Math.Round(damage * share));
	}

	// This creature loses health. Whoever is out of health falls from the mount, is Undying, or is gone.
	private static void Hurt(Fighter[,] board, int side, int lane, int damage)
	{
		board[side, lane].Health -= damage;
		if (board[side, lane].Health > 0)
		{
			return;
		}
		if (board[side, lane].CanSurviveDeath)
		{
			Survive(board, side, lane);
		}
		else
		{
			board[side, lane].Present = false;
			board[side, lane].Returned = Mourned(board, side, lane - 1) || Mourned(board, side, lane + 1);
		}
	}

	private static bool Mourned(Fighter[,] board, int side, int lane)
	{
		return lane >= 0 && lane < 4 && board[side, lane].Present && board[side, lane].Mourning;
	}

	private static void TickPoison(Fighter[,] board, int side)
	{
		for (int i = 0; i < 4; i++)
		{
			if (board[side, i].Present && board[side, i].Poison > 0)
			{
				int amount = board[side, i].Poison--;
				Hurt(board, side, i, amount);
			}
		}
	}

	// What gear does after a hit. The rules are in Gears.AfterFight.
	private static void UseGear(Fighter[,] board, int side, int lane, int foe, int foeLane, int dealt)
	{
		Fighter attacker = board[side, lane];
		if (board[foe, foeLane].Present && attacker.Gear == Gear.VenomFang)
		{
			board[foe, foeLane].Poison = Gears.Poison(board[foe, foeLane].Poison, attacker.GearValue);
		}
		if (board[foe, foeLane].Present && attacker.Gear == Gear.NetLauncher && !attacker.NetUsed)
		{
			board[foe, foeLane].Stunned = true;
			board[side, lane].NetUsed = true;
		}
		if (board[foe, foeLane].Gear == Gear.SpikedBarding)
		{
			Hurt(board, side, lane, Soften(board, board[foe, foeLane].GearValue, side, lane));
		}
		Drain(board, side, lane, dealt);
	}

	private static void Drain(Fighter[,] board, int side, int lane, int dealt)
	{
		if (board[side, lane].Present && board[side, lane].Gear == Gear.VampiricBanner)
		{
			board[side, lane].Health = Math.Min(board[side, lane].Defense, board[side, lane].Health + Gears.Heal(dealt, board[side, lane].GearValue));
		}
	}

	// The mount falls, or Undying: that works once per side, so nobody else there can use it afterwards.
	private static void Survive(Fighter[,] board, int side, int lane)
	{
		if (board[side, lane].Mounted)
		{
			board[side, lane].Mounted = false;
			board[side, lane].Steed = Steed.None;
			board[side, lane].Poison = 0;
			board[side, lane].Attack = board[side, lane].FallenAttack;
			board[side, lane].Health = board[side, lane].Defense = board[side, lane].FallenDefense;
			return;
		}
		board[side, lane].Health = 1;
		for (int i = 0; i < 4; i++)
		{
			board[side, i].Lives--;
		}
	}

	// What is left of damage to this creature after a Smoke Flier's dodging, an Ankylosaur's hide, Form Up, a Mead Hall and the Shield Wall.
	private static int Soften(Fighter[,] board, int damage, int side, int lane)
	{
		int allies = Allies(board, side, lane);
		damage = board[side, lane].Evading ? Formation.Evade(damage) : damage;
		damage = (board[side, lane].Steed == Steed.Ankylosaur) ? Mounts.Hide(damage) : damage;
		damage = board[side, lane].FormedUp ? Formation.Cover(damage) : damage;
		damage = (board[side, lane].Health < board[side, lane].Defense) ? Buildings.Mead(damage, board[side, lane].MeadCover) : damage;
		return (allies == 0) ? damage : NationTraits.WallDamage(damage, allies);
	}

	// One side's attack phase, in the order the game does it.
	private static void Attack(Fighter[,] board, int side, int[] hero, int[] cards, bool[] helmet)
	{
		int foe = 1 - side;
		for (int i = 0; i < 4; i++)
		{
			int lane = (side == 0) ? i : 3 - i;
			Fighter attacker = board[side, lane];
			if (!attacker.Present || attacker.Attack <= 0 || attacker.Stunned)
			{
				continue;
			}
			Fighter target = board[foe, 3 - lane];
			if (!target.Present)
			{
				int damage = Average(Strike(board, side, lane, null), attacker, null);
				if (helmet[foe])
				{
					helmet[foe] = false;
					damage = Artifacts.Helmet(damage);
				}
				hero[foe] -= damage;
				Drain(board, side, lane, damage);
				cards[side] += (attacker.PaysForHeroHits && damage > 0) ? 1 : 0;
			}
			else
			{
				int hit = Defender(board, foe, 3 - lane);
				int dealt = Average(Hit(board, side, lane, foe, hit), attacker, board[foe, hit]);
				Hurt(board, foe, hit, dealt);
				if (Traits && NationTraits.Has(attacker.Nation, Faction.Sapphire) && !board[foe, hit].Present)
				{
					cards[side]++;
				}
				if (Traits && NationTraits.Has(attacker.Nation, Faction.Cotton))
				{
					hero[foe] -= NationTraits.Bombs(attacker.DoubleBombs) + attacker.ExtraBombs;
				}
				if (attacker.Steed == Steed.Pterosaur)
				{
					hero[foe] -= Mounts.DIVE;
				}
				UseGear(board, side, lane, foe, hit, dealt);
				if (target.Braced > 0 && board[side, lane].Present)
				{
					Hurt(board, side, lane, Soften(board, target.Braced, side, lane));
				}
			}
			if (attacker.Boots && NationTraits.AmbushBonus(attacker.Nation, attacker.Attack, attacker.HasAttacked && !attacker.AlwaysAmbush) > 0)
			{
				for (int j = 0; j < 4; j++)
				{
					board[side, j].Boots = false;
				}
			}
			board[side, lane].HasAttacked = true;
		}
	}

	private static int Judge(GameState game, int me, Fighter[,] board, StatMod[,] mods, int[] healthMod, int[] magicMod)
	{
		int foe = 1 - me;
		int[] hero = new int[2];
		int[] cards = new int[2];
		bool[] helmet = { Artifacts.Ready(0, Artifact.DentedHelmet), Artifacts.Ready(1, Artifact.DentedHelmet) };
		int score = 0;
		for (int side = 0; side < 2; side++)
		{
			hero[side] = game.GetHealth(side) + healthMod[side];
			cards[side] = game.GetCardsInHand(side);
		}
		if (GameDataScript.GetInstance().Turn > 1)      // nobody attacks on the first turn
		{
			Attack(board, me, hero, cards, helmet);
			if (hero[foe] <= 0)
			{
				return WIN_VALUE;
			}
			TickPoison(board, foe);
		}
		StartTurn(board, foe);
		Attack(board, foe, hero, cards, helmet);
		TickPoison(board, me);
		StartTurn(board, me);
		if (hero[me] <= 0)
		{
			score -= WIN_VALUE / 2;
		}
		for (int side = 0; side < 2; side++)
		{
			int value = hero[side] + cards[side] * GameState.CARD_POINT_VALUE + (game.GetMagicPoints(side) + magicMod[side]) * GameState.ACTION_POINT_VALUE;
			int caravan = 0;
			bool undying = false;
			for (int i = 0; i < 4; i++)
			{
				Fighter fighter = board[side, i];
				if (!fighter.Present)
				{
					// Gear goes back to hand, and so does whoever fell next to a Mourner.
					value += (fighter.Gear != Gear.None && !fighter.Riveted) ? GameState.CARD_POINT_VALUE : 0;
					value += fighter.Returned ? GameState.CARD_POINT_VALUE : 0;
					value += (mods == null) ? 0 : mods[side, i].EmptyLaneScore;
					continue;
				}
				value += Strike(board, side, i, null) + fighter.Health;
				value -= Math.Min(fighter.Health, fighter.Poison * (fighter.Poison + 1) / 2);
				value += (fighter.Gear != Gear.None) ? GEAR_VALUE : 0;
				value += board[side, i].Mounted ? board[side, i].FallenAttack + board[side, i].FallenDefense : 0;
				undying |= !board[side, i].Mounted && board[side, i].CanSurviveDeath;
				caravan += NationTraits.Has(board[side, i].Nation, Faction.Sand) ? 1 : 0;
			}
			if (Traits && caravan >= NationTraits.CARAVAN_SIZE)
			{
				value += CARAVAN_VALUE;
			}
			value += undying ? UNDYING_VALUE : 0;
			score += (side == me) ? value : -value;
		}
		return score;
	}
}
