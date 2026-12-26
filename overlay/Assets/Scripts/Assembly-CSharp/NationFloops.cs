using System;
using System.Collections.Generic;
using System.Linq;

// What the nations' own Floop effects share. Each nation's are in its own file: PaleFloops, IvoryFloops and so on.
// An effect says whom it touches (Targets), what it does to each of them (DoResult), and what the AI should expect
// from it (PopulateLaneMods, or EvaluateAbility where numbers on the board don't say it).
public abstract class NationFloop : CreatureScript
{
	protected abstract IEnumerable<CreatureScript> Targets { get; }

	protected List<CreatureScript> Creatures(PlayerType side)
	{
		return base.GameInstance.GetLanes(side).Where(lane => lane.HasCreature()).Select(lane => lane.GetCreature()).ToList();
	}

	// Its owner's creatures of the same nation, itself included.
	protected List<CreatureScript> Kin
	{
		get { return Creatures(base.Owner).Where(creature => creature.Data.Form.Faction == base.Data.Form.Faction).ToList(); }
	}

	protected IEnumerable<CreatureScript> Adjacent
	{
		get { return base.CurrentLane.AdjacentLanes.Where(lane => lane != null && lane.HasCreature()).Select(lane => lane.GetCreature()); }
	}

	protected IEnumerable<CreatureScript> OnlyIf(bool condition)
	{
		return condition ? new CreatureScript[] { this } : new CreatureScript[0];
	}

	// Magic Points that are left once this Floop is paid.
	protected int MagicLeft
	{
		get { return Math.Max(0, base.GameInstance.GetMagicPoints(base.Owner) - DetermineFloopCost()); }
	}

	// For PopulateLaneMods.
	protected static void Expect(CreatureScript creature, int attack, int defense)
	{
		CardScript.LaneMods[(int)creature.Owner, creature.CurrentLane.Index].ATK += attack;
		CardScript.LaneMods[(int)creature.Owner, creature.CurrentLane.Index].DEF += defense;
	}

	protected static void ExpectDamage(CreatureScript creature, int damage)
	{
		Expect(creature, 0, -Math.Min(creature.Health, damage));
	}

	protected void ExpectHeroDamage(int damage)
	{
		CardScript.HealthMods[(int)(!base.Owner)] = -Math.Min(base.GameInstance.GetHealth(!base.Owner), damage);
	}

	// Score of the board after this Floop is paid, with whatever has been expected since ResetMods.
	protected int Score(int extraMagic = 0)
	{
		CardScript.APMods[(int)base.Owner] = extraMagic - DetermineFloopCost();
		return CardScript.ScoreBoard(base.Owner);
	}

	public override bool CanFloop()
	{
		return Targets.Any();
	}

	public override void Floop()
	{
		foreach (CreatureScript target in Targets)
		{
			TargetList.Add(target);
		}
		DoEffect();
	}
}

// A Floop whose owner picks one creature. The AI tries every choice and takes the best.
public abstract class ChoiceFloop : NationFloop
{
	protected virtual bool OwnSide
	{
		get { return false; }
	}

	protected abstract bool Fits(CreatureScript creature);

	// The board's score if this creature is chosen.
	protected virtual int Worth(CreatureScript creature)
	{
		CardScript.ResetMods();
		ExpectFrom(creature);
		return Score();
	}

	protected virtual void ExpectFrom(CreatureScript creature)
	{
	}

	private PlayerType Side
	{
		get { return OwnSide ? base.Owner : !base.Owner; }
	}

	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Creatures(Side).Where(Fits); }
	}

	public override bool SelectionFilter(Lane candidate)
	{
		return candidate.HasCreature() && candidate.GetCreature().Owner == Side && Fits(candidate.GetCreature());
	}

	public override int EvaluateAbility()
	{
		return Targets.Select(Worth).DefaultIfEmpty(int.MinValue).Max();
	}

	private void Choose(CreatureScript creature)
	{
		TargetList.Add(creature);
		DoEffect();
	}

	public override void OnTargetSelected(Lane target)
	{
		Choose(target.GetCreature());
		EndTargetSelection();
	}

	public override void Floop()
	{
		if (base.Owner == PlayerType.User)
		{
			StartTargetSelection(Side, SelectionType.Creature, KFFLocalization.Get(OwnSide ? "!!PICK_A_CREATURE" : "!!TAP_CREATURE_TO_ATTACK"));
			return;
		}
		Choose(Targets.OrderByDescending(Worth).First());
	}
}
