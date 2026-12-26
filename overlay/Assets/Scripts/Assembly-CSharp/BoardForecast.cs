using System;
using System.Collections.Generic;

// How the enemy AI judges the board: it plays out the coming round and values what is left.
// Its creatures attack (it always decides right before its own attack), survivors hit back, and traits
// and matchups count in every hit. A "what if" is judged by playing out a changed copy of the board.
// The port's own scoring (GameState.ScoreBoard) only compared attack and health lane by lane.
public static class BoardForecast
{
	private const int CARAVAN_VALUE = 3;    // +1 magic a turn, for about three turns
	private const int UNDYING_VALUE = 3;    // a death still to come back from
	private const int WIN_VALUE = 1000;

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
		public bool UndyingUsed;
		public bool Mounted;
		public int FallenAttack;        // once the mount or rider is gone
		public int FallenDefense;

		public bool CanSurviveDeath
		{
			get { return Mounted || (Traits && NationTraits.Has(Nation, Faction.Swamp) && !UndyingUsed); }
		}
	}

	// Score of player's side minus the other side's. lane and item: as if item were played there.
	public static int Score(GameState game, PlayerType player, CardItem item, Lane lane)
	{
		Fighter[,] board = Read(game);
		board[(int)player, lane.Index] = new Fighter
		{
			Present = true,
			Nation = item.Form.Faction,
			Attack = item.ATK,
			Defense = item.DEF,
			Health = item.DEF,
			UndyingUsed = game.UndyingUsed[(int)player] || item.Form.Mount != Mount.None,
			Mounted = item.Form.Mount != Mount.None,
			FallenAttack = Mounts.Survivor(item.Form.Mount, item.ATK),
			FallenDefense = Mounts.Survivor(item.Form.Mount, item.DEF)
		};
		int[] magic = new int[2];
		magic[(int)player] = -item.Form.DetermineCost(player);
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
				damage[side, i] = (mods[side, i].DEF < 0) ? Wall(-mods[side, i].DEF, Allies(board, side, i)) : -mods[side, i].DEF;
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
		return Hit(Read(attacker), Allies(board, (int)attacker.Owner, attacker.CurrentLane.Index), Read(target), Allies(board, (int)target.Owner, target.CurrentLane.Index));
	}

	private static Fighter Read(CreatureScript creature)
	{
		Mount mount = creature.Data.Form.Mount;
		return new Fighter
		{
			Present = true,
			Nation = creature.Data.Form.Faction,
			Attack = creature.ATK,
			Defense = creature.DEF,
			Health = creature.Health,
			HasAttacked = creature.HasAttacked,
			UndyingUsed = creature.GameInstance.UndyingUsed[(int)creature.Owner] || mount != Mount.None,
			Mounted = Mounts.Ready(creature),
			FallenAttack = Math.Max(0, (int)((Mounts.Survivor(mount, creature.Data.ATK) + creature.ATKMod) * creature.ATKFactor)),
			FallenDefense = Math.Max(1, (int)((Mounts.Survivor(mount, creature.Data.DEF) + creature.DEFMod) * creature.DEFFactor))
		};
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
				allies++;
			}
		}
		return allies;
	}

	private static int Strike(Fighter attacker, int allies, Faction? target)
	{
		if (!Traits)
		{
			return attacker.Attack;
		}
		float health = (attacker.Defense <= 0) ? 1f : (float)attacker.Health / attacker.Defense;
		return attacker.Attack
			+ NationTraits.WallAttack(attacker.Attack, allies)
			+ NationTraits.AmbushBonus(attacker.Nation, attacker.Attack, attacker.HasAttacked)
			+ NationTraits.RageBonus(attacker.Nation, attacker.Attack, health)
			+ NationTraits.MatchupBonus(attacker.Nation, attacker.Attack, target);
	}

	private static int Hit(Fighter attacker, int attackerAllies, Fighter target, int targetAllies)
	{
		return Wall(Strike(attacker, attackerAllies, target.Nation), targetAllies);
	}

	// The mount falls, or Undying: that works once per side, so nobody else there can use it afterwards.
	private static void Survive(Fighter[,] board, int side, int lane)
	{
		if (board[side, lane].Mounted)
		{
			board[side, lane].Mounted = false;
			board[side, lane].Attack = board[side, lane].FallenAttack;
			board[side, lane].Health = board[side, lane].Defense = board[side, lane].FallenDefense;
			return;
		}
		board[side, lane].Health = 1;
		for (int i = 0; i < 4; i++)
		{
			board[side, i].UndyingUsed = true;
		}
	}

	private static int Wall(int damage, int allies)
	{
		return (allies == 0) ? damage : NationTraits.WallDamage(damage, allies);
	}

	// One side's attack phase, in the order the game does it.
	private static void Attack(Fighter[,] board, int side, int[] hero, int[] cards)
	{
		int foe = 1 - side;
		for (int i = 0; i < 4; i++)
		{
			int lane = (side == 0) ? i : 3 - i;
			Fighter attacker = board[side, lane];
			if (!attacker.Present || attacker.Attack <= 0)
			{
				continue;
			}
			Fighter target = board[foe, 3 - lane];
			if (!target.Present)
			{
				hero[foe] -= Strike(attacker, Allies(board, side, lane), null);
			}
			else
			{
				target.Health -= Hit(attacker, Allies(board, side, lane), target, Allies(board, foe, 3 - lane));
				bool saved = target.Health <= 0 && target.CanSurviveDeath;
				target.Present = target.Health > 0 || saved;
				board[foe, 3 - lane] = target;
				if (saved)
				{
					Survive(board, foe, 3 - lane);
				}
				if (Traits && NationTraits.Has(attacker.Nation, Faction.Sapphire) && !target.Present)
				{
					cards[side]++;
				}
				if (Traits && NationTraits.Has(attacker.Nation, Faction.Cotton))
				{
					hero[foe] -= NationTraits.BOMB_DAMAGE;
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
		int score = 0;
		for (int side = 0; side < 2; side++)
		{
			hero[side] = game.GetHealth(side) + healthMod[side];
			cards[side] = game.GetCardsInHand(side);
		}
		if (GameDataScript.GetInstance().Turn > 1)      // nobody attacks on the first turn
		{
			Attack(board, me, hero, cards);
			if (hero[foe] <= 0)
			{
				return WIN_VALUE;
			}
		}
		Attack(board, foe, hero, cards);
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
				if (!board[side, i].Present)
				{
					value += (mods == null) ? 0 : mods[side, i].EmptyLaneScore;
					continue;
				}
				value += Strike(board[side, i], Allies(board, side, i), null) + board[side, i].Health;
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
