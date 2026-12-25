// Longhouse Berserker: +1 attack for every 2 damage it has taken. Damage only counts once.
public class GrudgeATKBonus : CreatureScript
{
	private int counted;

	private int Gain
	{
		get
		{
			return (base.Damage - counted) / 2;
		}
	}

	public override bool CanFloop()
	{
		return Gain > 0;
	}

	public override void PopulateLaneMods()
	{
		CardScript.LaneMods[(int)base.Owner, base.CurrentLane.Index].ATK = Gain;
	}

	public override void Floop()
	{
		TargetList.Add(this);
		DoEffect();
	}

	public override bool DoResult(CardScript target)
	{
		int gain = Gain;
		counted += gain * 2;
		base.ATKMod += gain;
		return true;
	}
}
