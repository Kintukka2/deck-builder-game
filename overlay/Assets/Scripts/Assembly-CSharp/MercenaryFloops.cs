using System;
using System.Collections.Generic;
using System.Linq;

// Mercenaries: soldiers for hire. They play in any lane, have no trait and lower numbers, and like mixed company and magic.

// Old Campaigner: Attack for each nation on its side.
public class ATKPerNation : NationFloop
{
	// Mercenaries belong to no nation.
	public static int Count(GameState game, PlayerType player)
	{
		return game.GetLanes(player).Where(lane => lane.HasCreature()).Select(lane => lane.GetCreature().Data.Form.Faction)
			.Where(nation => nation != Faction.Universal).Distinct().Count();
	}

	private int Gain
	{
		get { return base.Data.Val1 * Count(base.GameInstance, base.Owner); }
	}

	protected override IEnumerable<CreatureScript> Targets
	{
		get { return OnlyIf(Gain > 0); }
	}

	public override void PopulateLaneMods()
	{
		Expect(this, Gain, 0);
	}

	public override bool DoResult(CardScript target)
	{
		base.ATKMod += Gain;
		return true;
	}
}

// Bounty Hunter: paid only for the finished job. A rider who gets up again is not finished.
public class Bounty : NationFloop
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return (base.Enemy == null) ? new CreatureScript[0] : new[] { base.Enemy }; }
	}

	public override int EvaluateAbility()
	{
		CardScript.ResetMods();
		ExpectDamage(base.Enemy, base.Data.Val1);
		return Score((base.Enemy.Health <= base.Data.Val1 && !Mounts.Ready(base.Enemy)) ? base.Data.Val2 : 0);
	}

	public override bool DoResult(CardScript target)
	{
		CreatureScript wanted = (CreatureScript)target;
		wanted.TakeDamage(this, base.Data.Val1);
		if (wanted.Health <= 0)
		{
			base.GameInstance.AddMagicPoints(base.Owner, base.Data.Val2, false);
			NationTraits.Report(this, "Bounty", "+" + base.Data.Val2, null);
		}
		return true;
	}
}

// Egg Smuggler: a neighbor without a mount gets one. It adds no Attack or Defense, but the rider will fight on.
public class HatchMount : ChoiceFloop
{
	protected override bool OwnSide
	{
		get { return true; }
	}

	protected override bool Fits(CreatureScript creature)
	{
		return Adjacent.Contains(creature) && Mounts.CanRide(creature.Data.Form) && !Mounts.Ready(creature);
	}

	protected override int Worth(CreatureScript creature)
	{
		bool hatched = creature.Hatched, onFoot = creature.OnFoot;
		CardScript.ResetMods();
		creature.Hatched = true;
		creature.OnFoot = false;
		int score = Score();
		creature.Hatched = hatched;
		creature.OnFoot = onFoot;
		return score;
	}

	public override bool DoResult(CardScript target)
	{
		Mounts.Hatch((CreatureScript)target);
		return true;
	}
}

// Turncoat: its Attack for the opponent's.
public class SwapATK : NationFloop
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return (base.Enemy == null || base.Enemy.ATK == base.ATK) ? new CreatureScript[0] : new[] { base.Enemy }; }
	}

	public override void PopulateLaneMods()
	{
		int more = base.Enemy.ATK - base.ATK;
		Expect(this, more, 0);
		Expect(base.Enemy, -more, 0);
	}

	private static void Change(CreatureScript creature, int by)
	{
		if (creature.ATKFactor > 0f)
		{
			creature.ATKMod += (int)Math.Round(by / creature.ATKFactor);
		}
	}

	public override bool DoResult(CardScript target)
	{
		CreatureScript other = (CreatureScript)target;
		int more = other.ATK - base.ATK;
		Change(this, more);
		Change(other, -more);
		return true;
	}
}

// Free Company Captain: everybody gains for each nation on its side.
public class BonusPerNation : NationFloop
{
	private int gain;

	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Creatures(base.Owner).Where(creature => ATKPerNation.Count(base.GameInstance, base.Owner) > 0); }
	}

	public override void PopulateLaneMods()
	{
		int each = base.Data.Val1 * ATKPerNation.Count(base.GameInstance, base.Owner);
		foreach (CreatureScript target in Targets)
		{
			Expect(target, each, each);
		}
	}

	public override void Floop()
	{
		gain = base.Data.Val1 * ATKPerNation.Count(base.GameInstance, base.Owner);
		base.Floop();
	}

	public override bool DoResult(CardScript target)
	{
		((CreatureScript)target).ATKMod += gain;
		((CreatureScript)target).DEFMod += gain;
		return true;
	}
}

// Unpaid Tyrannosaur: everything its owner has left, as Damage.
public class SpendMagicDamage : NationFloop
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return (base.Enemy == null || MagicLeft == 0) ? new CreatureScript[0] : new[] { base.Enemy }; }
	}

	public override int EvaluateAbility()
	{
		int spent = MagicLeft;
		CardScript.ResetMods();
		ExpectDamage(base.Enemy, base.Data.Val1 * spent);
		return Score(-spent);
	}

	// CanFloop looked at the magic before the Floop was paid. Here it has been.
	public override void Floop()
	{
		TargetList.Add(base.Enemy);
		DoEffect();
	}

	public override bool DoResult(CardScript target)
	{
		int spent = base.GameInstance.GetMagicPoints(base.Owner);
		base.GameInstance.AddMagicPoints(base.Owner, -spent, false);
		((CreatureScript)target).TakeDamage(this, base.Data.Val1 * spent);
		return true;
	}
}
