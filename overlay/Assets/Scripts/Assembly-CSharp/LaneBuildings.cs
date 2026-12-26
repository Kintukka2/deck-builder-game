using System;
using System.Collections.Generic;
using System.Linq;

// Our own buildings. What a building always does is looked up whenever it is needed (Buildings, below), so it is right
// after a creature or the building itself has moved, changed sides or gone. What happens at a moment is a method here.
// The effects are in AnyArmyBuildings.cs and NationBuildings.cs, the numbers and texts in patches/023-buildings.sh.
public abstract class LaneBuilding : BuildingScript
{
	protected const string UP = "FX_Battle_AttackUp";
	protected const string GUARD = "FX_Battle_DefenseUp";
	protected const string HEAL = "FX_Battle_HealthUp";
	protected const string POINT = "FX_Battle_PointUp";
	protected const string DOWN = "FX_Battle_AttackDown";

	// Built and not being torn down.
	public bool Standing { get; private set; }

	protected CreatureScript Resident
	{
		get { return base.CurrentLane.GetCreature(); }
	}

	protected CreatureScript Opposite
	{
		get { return base.CurrentLane.OpponentLane.GetCreature(); }
	}

	protected IEnumerable<CreatureScript> Allies
	{
		get { return base.GameInstance.GetLanes(base.Owner).Where(lane => lane.HasCreature()).Select(lane => lane.GetCreature()); }
	}

	protected IEnumerable<CreatureScript> Neighbors
	{
		get { return base.CurrentLane.AdjacentLanes.Where(lane => lane != null && lane.HasCreature()).Select(lane => lane.GetCreature()); }
	}

	// ---- always ----

	// What a creature of the same side in this lane gains.
	public virtual int ATKIn(Lane lane)
	{
		return 0;
	}

	public virtual int DEFIn(Lane lane)
	{
		return 0;
	}

	// ---- at a moment ----

	// A creature has been played in this lane.
	protected virtual void Welcome(CreatureScript creature)
	{
	}

	// One of its owner's creatures has used its Floop.
	public virtual void OnAnyFloop(CreatureScript creature)
	{
	}

	// The creature in this lane has hit the opposing Hero.
	public virtual void OnHeroHit(CreatureScript creature)
	{
	}

	// ---- for the AI ----

	// What Welcome would do to this card.
	public virtual void Expect(CardItem card, ref int attack, ref int defense, ref int wounds)
	{
	}

	// What it should bring in the next turns. The forecast of one round sees everything else.
	protected virtual int Worth
	{
		get { return 0; }
	}

	public int Promise
	{
		get { return Worth; }
	}

	public override void OnCardEnterPlay(CardScript script)
	{
		if (script == this)
		{
			Standing = true;
			TriggerEffects();
		}
		else if (Standing && script is CreatureScript && script.CurrentLane == base.CurrentLane)
		{
			Welcome((CreatureScript)script);
		}
	}

	public override void OnCardLeftPlay(CardScript script)
	{
		if (script == this)
		{
			Standing = false;
		}
	}

	// The board as if it stood there already.
	public new static int EvaluateLanePlacement(PlayerType player, Lane lane, CardItem item)
	{
		GameState game = GameState.Instance;
		var plan = (LaneBuilding)item.Form.InstanceScript();
		plan.Data = item;
		plan.Owner = player;
		plan.CurrentLane = lane;
		plan.GameInstance = game;
		plan.Standing = true;
		CardScript before = lane.Scripts[(int)CardType.Building];
		lane.Scripts[(int)CardType.Building] = plan;
		try
		{
			return game.ScoreBoard() + plan.Worth - item.Form.DetermineCost(player) * GameState.ACTION_POINT_VALUE;
		}
		finally
		{
			lane.Scripts[(int)CardType.Building] = before;
		}
	}

	protected new void TriggerEffects()
	{
		if (!CWFloopActionManager.Instant)
		{
			base.TriggerEffects();
		}
	}

	protected void Say(CreatureScript creature, string detail, string particle)
	{
		TriggerEffects();
		if (creature != null)
		{
			NationTraits.Report(creature, base.Data.Form.Name, detail, particle);
		}
	}

	protected void Hurt(CreatureScript creature, int damage)
	{
		creature.TakeDamage(this, damage);
		Say(creature, "-" + creature.DamageLastTurn, DOWN);
	}

	protected void HealUp(CreatureScript creature, int amount)
	{
		if (creature.Damage > 0)
		{
			creature.Heal(amount);
			Say(creature, "+" + amount, HEAL);
		}
	}

	protected bool HandFull
	{
		get { return base.GameInstance.GetCardsInHand(base.Owner) >= GameState.MAX_HAND; }
	}

	protected List<CardItem> Fallen
	{
		get { return base.GameInstance.GetDiscardPile(base.Owner).Where(card => card.Form.Type == CardType.Creature).ToList(); }
	}
}

// Questions the rules and the AI ask about our buildings.
public static class Buildings
{
	public static T On<T>(Lane lane) where T : LaneBuilding
	{
		T building = (lane == null) ? null : lane.GetBuilding() as T;
		return (building != null && building.Standing) ? building : null;
	}

	private static IEnumerable<T> All<T>(GameState game, PlayerType side) where T : LaneBuilding
	{
		return game.GetLanes(side).Select(On<T>).Where(building => building != null);
	}

	private static int Sum<T>(GameState game, PlayerType side, Func<T, int> what) where T : LaneBuilding
	{
		int sum = 0;
		for (int i = 0; i < 4; i++)
		{
			T building = On<T>(game.GetLane(side, i));
			sum += (building == null) ? 0 : what(building);
		}
		return sum;
	}

	public static int ATK(GameState game, PlayerType side, Lane lane)
	{
		return (game == null || lane == null) ? 0 : Sum<LaneBuilding>(game, side, building => building.ATKIn(lane)) + Artifacts.FlagAttack((int)side);
	}

	public static int DEF(GameState game, PlayerType side, Lane lane)
	{
		return (game == null || lane == null) ? 0 : Sum<LaneBuilding>(game, side, building => building.DEFIn(lane));
	}

	public static int ATK(CreatureScript creature)
	{
		return ATK(creature.GameInstance, creature.Owner, creature.CurrentLane);
	}

	public static int DEF(CreatureScript creature)
	{
		int extra = DEF(creature.GameInstance, creature.Owner, creature.CurrentLane);
		return extra + Artifacts.FlagDefense((int)creature.Owner, creature.BaseDEF + creature.DEFMod + extra);
	}

	// Castle Moat across from this lane.
	public static bool KeepsOut(Lane lane, CardForm card)
	{
		CastleMoat moat = On<CastleMoat>(lane.OpponentLane);
		return moat != null && card.Type == CardType.Creature && card.Cost > moat.Data.Val1;
	}

	// Training Yard and Palace of a Thousand Steps.
	public static int FloopDiscount(CardScript creature)
	{
		TrainingYard yard = On<TrainingYard>(creature.CurrentLane);
		return ((yard == null) ? 0 : yard.Data.Val1) + Sum<SidePalace>(creature.GameInstance, creature.Owner, palace => palace.Data.Val1);
	}

	// Colosseum in this lane or across from it.
	public static bool IsArena(Lane lane)
	{
		return lane != null && (On<Colosseum>(lane) != null || On<Colosseum>(lane.OpponentLane) != null);
	}

	public static int Arena(int damage)
	{
		return damage * 2;
	}

	// How many creatures the one in this lane is, for its neighbors' Shield Wall.
	public static int WallWeight(Lane lane)
	{
		return (On<Gatehouse>(lane) != null) ? 2 : 1;
	}

	public static bool AlwaysAmbush(Lane lane)
	{
		return On<HuntersBlind>(lane) != null;
	}

	public static int CaravanBonus(GameState game, PlayerType side)
	{
		return Sum<Caravanserai>(game, side, inn => inn.Data.Val1);
	}

	public static int MeadCover(Lane lane)
	{
		MeadHall hall = On<MeadHall>(lane);
		return (hall == null) ? 0 : hall.Data.Val1;
	}

	// A hit that would do something always does at least 1.
	public static int Mead(int amount, int cover)
	{
		return (amount <= 1) ? amount : Math.Max(1, amount - cover);
	}

	public static int ExtraBombs(Lane lane)
	{
		LaunchTower tower = On<LaunchTower>(lane);
		return (tower == null) ? 0 : tower.Data.Val1;
	}

	public static bool PaysForHeroHits(Lane lane)
	{
		return On<SmugglersCove>(lane) != null;
	}

	// ---- told by the game ----

	// GameState.FloopCard. The creature may have left play with its Floop.
	public static void AfterFloop(GameState game, CardScript script)
	{
		var creature = script as CreatureScript;
		if (creature == null)
		{
			return;
		}
		if (creature.CurrentLane.HasBuilding() && creature.CurrentLane.GetCreature() == creature)
		{
			creature.CurrentLane.GetBuilding().OnCreatureFlooped();
		}
		foreach (LaneBuilding building in All<LaneBuilding>(game, creature.Owner).ToList())
		{
			building.OnAnyFloop(creature);
		}
	}

	public static void AfterHeroHit(CreatureScript creature, int damage)
	{
		LaneBuilding building = On<LaneBuilding>(creature.CurrentLane);
		if (building != null && damage > 0)
		{
			building.OnHeroHit(creature);
		}
	}
}
