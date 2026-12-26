// Marshal of the Wall: all creatures of its nation gain Attack and Defense for each of them in play.
public class BonusPerAlly : CreatureScript
{
	private int gain;

	private bool Ours(Lane lane)
	{
		return lane.HasCreature() && lane.GetCreature().Data.Form.Faction == base.Data.Form.Faction;
	}

	private int Gain
	{
		get { return base.Data.Val1 * base.GameInstance.GetLanes(base.Owner).FindAll(Ours).Count; }
	}

	public override bool CanFloop()
	{
		return true;
	}

	public override void PopulateLaneMods()
	{
		foreach (Lane lane in base.GameInstance.GetLanes(base.Owner).FindAll(Ours))
		{
			CardScript.LaneMods[(int)base.Owner, lane.Index].ATK = Gain;
			CardScript.LaneMods[(int)base.Owner, lane.Index].DEF = Gain;
		}
	}

	public override void Floop()
	{
		gain = Gain;
		foreach (Lane lane in base.GameInstance.GetLanes(base.Owner).FindAll(Ours))
		{
			TargetList.Add(lane.GetCreature());
		}
		DoEffect();
	}

	public override bool DoResult(CardScript target)
	{
		((CreatureScript)target).ATKMod += gain;
		((CreatureScript)target).DEFMod += gain;
		return true;
	}
}
