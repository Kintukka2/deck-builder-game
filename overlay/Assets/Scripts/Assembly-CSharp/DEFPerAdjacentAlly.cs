using System.Linq;

// Wall Captain: Defense for each creature of its own nation next to it.
public class DEFPerAdjacentAlly : CreatureScript
{
	private int Gain
	{
		get
		{
			return base.Data.Val1 * base.CurrentLane.AdjacentLanes.Count(lane => lane != null && lane.HasCreature() && lane.GetCreature().Data.Form.Faction == base.Data.Form.Faction);
		}
	}

	public override bool CanFloop()
	{
		return Gain > 0;
	}

	public override void PopulateLaneMods()
	{
		CardScript.LaneMods[(int)base.Owner, base.CurrentLane.Index].DEF = Gain;
	}

	public override void Floop()
	{
		TargetList.Add(this);
		DoEffect();
	}

	public override bool DoResult(CardScript target)
	{
		base.DEFMod += Gain;
		return true;
	}
}
