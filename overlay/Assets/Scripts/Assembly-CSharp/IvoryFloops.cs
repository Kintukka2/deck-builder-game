using System.Collections.Generic;

// The Ivory Sultanate: magic is money. It earns more, takes the opponent's and turns what is left into strength.

// Water Carrier: magic next turn for each creature of its nation.
public class MagicPerAlly : NationFloop
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return OnlyIf(true); }
	}

	private int Gain
	{
		get { return base.Data.Form.BaseVal1 * Kin.Count; }
	}

	public override int EvaluateAbility()
	{
		CardScript.ResetMods();
		return Score(Gain);
	}

	public override bool DoResult(CardScript target)
	{
		base.GameInstance.AddBonusPoints(base.Owner, Gain);
		return true;
	}
}

// Toll Collector: some of the opponent's magic for next turn becomes its owner's.
public class TakeMagic : NationFloop
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return OnlyIf(base.GameInstance.GetMagicPoints(!base.Owner) >= base.Data.Form.BaseVal1); }
	}

	public override int EvaluateAbility()
	{
		CardScript.ResetMods();
		CardScript.APMods[(int)(!base.Owner)] = -base.Data.Form.BaseVal1;
		return Score(base.Data.Form.BaseVal1);
	}

	public override bool DoResult(CardScript target)
	{
		base.GameInstance.AddMagicPoints(!base.Owner, -base.Data.Form.BaseVal1, false);
		base.GameInstance.AddBonusPoints(base.Owner, base.Data.Form.BaseVal1);
		return true;
	}
}

// Howdah Archers: damage to the whole other side for each creature of its nation.
public class DamageAllPerAlly : NationFloop
{
	private int Volley
	{
		get { return base.Data.Val1 * Kin.Count; }
	}

	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Creatures(!base.Owner); }
	}

	public override void PopulateLaneMods()
	{
		foreach (CreatureScript target in Targets)
		{
			ExpectDamage(target, Volley);
		}
	}

	public override bool DoResult(CardScript target)
	{
		((CreatureScript)target).TakeDamage(this, Volley);
		return true;
	}
}

// Caravan Master: everything its owner has left, for Attack and Defense.
public class SpendMagic : NationFloop
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return OnlyIf(MagicLeft > 0); }
	}

	public override int EvaluateAbility()
	{
		int spent = MagicLeft;
		CardScript.ResetMods();
		Expect(this, base.Data.Val1 * spent, base.Data.Val2 * spent);
		return Score(-spent);
	}

	// CanFloop looked at the magic before the Floop was paid. Here it has been.
	public override void Floop()
	{
		TargetList.Add(this);
		DoEffect();
	}

	public override bool DoResult(CardScript target)
	{
		int spent = base.GameInstance.GetMagicPoints(base.Owner);
		base.GameInstance.AddMagicPoints(base.Owner, -spent, false);
		base.ATKMod += base.Data.Val1 * spent;
		base.DEFMod += base.Data.Val2 * spent;
		return true;
	}
}

// The Golden Sultan: his nation grows with the magic he did not spend.
public class BonusPerMagic : NationFloop
{
	private int gain;

	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Kin; }
	}

	private int Gain(int magic)
	{
		return magic / base.Data.Form.BaseVal2 * base.Data.Val1;
	}

	public override bool CanFloop()
	{
		return Gain(MagicLeft) > 0;
	}

	public override void PopulateLaneMods()
	{
		foreach (CreatureScript target in Targets)
		{
			Expect(target, Gain(MagicLeft), Gain(MagicLeft));
		}
	}

	public override void Floop()
	{
		gain = Gain(base.GameInstance.GetMagicPoints(base.Owner));
		base.Floop();
	}

	public override bool DoResult(CardScript target)
	{
		((CreatureScript)target).ATKMod += gain;
		((CreatureScript)target).DEFMod += gain;
		return true;
	}
}
