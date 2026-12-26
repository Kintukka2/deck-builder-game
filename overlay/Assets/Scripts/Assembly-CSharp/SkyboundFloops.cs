using System.Collections.Generic;
using System.Linq;

// The Skybound Order: it reaches the hero over the heads of the army, and is hard to hit.

// Bomb Apprentice: damage to the hero for each creature of its nation.
public class DamageHeroPerAlly : NationFloop
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return OnlyIf(true); }
	}

	public override void PopulateLaneMods()
	{
		ExpectHeroDamage(base.Data.Val1 * Kin.Count);
	}

	public override void Floop()
	{
		CWFloopActionManager.GetInstance().DoEffect(this, !base.Owner);
	}

	public override bool DoResult(CardScript target)
	{
		base.GameInstance.DealDamage(!base.Owner, base.Data.Val1 * Kin.Count);
		return true;
	}
}

// Smoke Flier: takes half damage until its owner's next turn.
public class EvadeSelf : Stance
{
	protected override bool Taken
	{
		get { return base.Evading; }
		set { base.Evading = value; }
	}

	protected override string Label
	{
		get { return "Evading"; }
	}
}

// Dive Bomber: its attack lands on anyone now, and it has none left for the battle.
public class DiveStrike : ChoiceFloop
{
	public override bool CanFloop()
	{
		return base.ATK > 0 && !base.CantAttack && base.CanFloop();
	}

	protected override bool Fits(CreatureScript creature)
	{
		return true;
	}

	protected override int Worth(CreatureScript creature)
	{
		CardScript.ResetMods();
		ExpectDamage(creature, base.ATK);
		bool before = base.CantAttack;
		base.CantAttack = true;
		try
		{
			return Score();
		}
		finally
		{
			base.CantAttack = before;
		}
	}

	public override bool DoResult(CardScript target)
	{
		((CreatureScript)target).TakeDamage(this, base.ATK);
		base.CantAttack = true;
		return true;
	}
}

// Powder Master: Bombing Run hits twice as hard in the coming battle.
public class DoubleBombs : Stance
{
	protected override bool Taken
	{
		get { return base.GameInstance.DoubleBombs[(int)base.Owner]; }
		set { base.GameInstance.DoubleBombs[(int)base.Owner] = value; }
	}

	protected override string Label
	{
		get { return "Bombing Run x2"; }
	}
}

// Thunder Pteranodon: damage to all opposing creatures and once to the hero.
public class DamageAllAndHero : NationFloop
{
	private bool heroHit;

	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Creatures(!base.Owner); }
	}

	public override bool CanFloop()
	{
		return true;
	}

	public override void PopulateLaneMods()
	{
		foreach (CreatureScript target in Targets)
		{
			ExpectDamage(target, base.Data.Val1);
		}
		ExpectHeroDamage(base.Data.Val1);
	}

	public override void Floop()
	{
		heroHit = false;
		if (Targets.Any())
		{
			base.Floop();
		}
		else
		{
			CWFloopActionManager.GetInstance().DoEffect(this, !base.Owner);
		}
	}

	public override bool DoResult(CardScript target)
	{
		if (target != null)
		{
			((CreatureScript)target).TakeDamage(this, base.Data.Val1);
		}
		if (!heroHit)
		{
			heroHit = true;
			base.GameInstance.DealDamage(!base.Owner, base.Data.Val1);
		}
		return true;
	}
}
