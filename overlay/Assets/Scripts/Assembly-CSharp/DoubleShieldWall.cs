// Banner Knight: Shield Wall counts double for its whole side until its owner's next turn.
public class DoubleShieldWall : Stance
{
	protected override bool Taken
	{
		get { return base.GameInstance.DoubleWall[(int)base.Owner]; }
		set { base.GameInstance.DoubleWall[(int)base.Owner] = value; }
	}

	protected override string Label
	{
		get { return "Shield Wall x2"; }
	}

	private static bool InWall(Lane lane)
	{
		return lane.HasCreature() && NationTraits.WallAllies(lane.GetCreature()) > 0;
	}

	public override bool CanFloop()
	{
		return !Taken && base.GameInstance.GetLanes(base.Owner).Exists(InWall);
	}

	public override void Floop()
	{
		foreach (Lane lane in base.GameInstance.GetLanes(base.Owner))
		{
			if (InWall(lane))
			{
				TargetList.Add(lane.GetCreature());
			}
		}
		DoEffect();
	}

	public override bool DoResult(CardScript target)
	{
		Taken = true;
		NationTraits.Report((CreatureScript)target, Label, string.Empty, null);
		return true;
	}
}
