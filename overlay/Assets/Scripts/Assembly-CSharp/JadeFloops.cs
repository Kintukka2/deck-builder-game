using System;
using System.Collections.Generic;
using System.Linq;

// The Jade Dynasty: cheap Floops, and rewards for using many of them in one turn.
public static class Discipline
{
	// Floops of this turn, counting the one that asks. planned: it has not been used yet.
	public static int Count(CreatureScript asker, bool planned)
	{
		return Math.Max(1, asker.GameInstance.GetFloopCountTurn(asker.Owner) + (planned ? 1 : 0));
	}
}

// Ronin Duelist: whoever attacks it in the next battle takes half its Attack.
public class Riposte : Stance
{
	protected override bool Taken
	{
		get { return base.Braced > 0; }
		set { base.Braced = value ? base.ATK / 2 : 0; }
	}

	protected override string Label
	{
		get { return "Riposte"; }
	}

	public override bool CanFloop()
	{
		return !Taken && base.ATK / 2 > 0;
	}
}

// Dojo Master: a creature next to it that has used its Floop can use it again.
public class ReadyAdjacent : ChoiceFloop
{
	protected override bool OwnSide
	{
		get { return true; }
	}

	// Not one that calls on others: two of them could keep asking each other.
	protected override bool Fits(CreatureScript creature)
	{
		return creature.Flooped && !(creature is ReadyAdjacent) && !(creature is FloopAdjacent) && !creature.FloopDisabled && !creature.FloopBlocked
			&& Adjacent.Contains(creature) && creature.CanFloop();
	}

	// Worth what the second Floop is worth, if there is magic for both.
	protected override int Worth(CreatureScript creature)
	{
		return (MagicLeft < creature.DetermineFloopCost()) ? int.MinValue : creature.EvaluateAbility() - DetermineFloopCost() * GameState.ACTION_POINT_VALUE;
	}

	public override bool DoResult(CardScript target)
	{
		target.Flooped = false;
		NationTraits.Report((CreatureScript)target, "Ready again", string.Empty, null);
		return true;
	}
}

// Blade Dancer: twice its Attack for one battle.
public class FocusATK : NationFloop
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return OnlyIf(base.ATK > 0 && !base.CantAttack); }
	}

	// The forecast also counts Attack for the battles after this one, and there this is gone.
	public override int EvaluateAbility()
	{
		CardScript.ResetMods();
		Expect(this, base.ATK, 0);
		return Score() - base.ATK;
	}

	public override bool DoResult(CardScript target)
	{
		NationTraits.GainThisTurn(this, base.ATK);
		return true;
	}
}

// Grandmaster: his nation grows with each Floop of this turn.
public class BonusPerFloop : NationFloop
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Kin; }
	}

	public override void PopulateLaneMods()
	{
		int gain = base.Data.Val1 * Discipline.Count(this, true);
		foreach (CreatureScript target in Targets)
		{
			Expect(target, gain, gain);
		}
	}

	public override bool DoResult(CardScript target)
	{
		int gain = base.Data.Val1 * Discipline.Count(this, false);
		((CreatureScript)target).ATKMod += gain;
		((CreatureScript)target).DEFMod += gain;
		return true;
	}
}

// Jade Shogun: damage to anyone for each Floop of this turn.
public class DamagePerFloop : ChoiceFloop
{
	protected override bool Fits(CreatureScript creature)
	{
		return true;
	}

	protected override void ExpectFrom(CreatureScript creature)
	{
		ExpectDamage(creature, base.Data.Val1 * Discipline.Count(this, true));
	}

	public override bool DoResult(CardScript target)
	{
		((CreatureScript)target).TakeDamage(this, base.Data.Val1 * Discipline.Count(this, false));
		return true;
	}
}
