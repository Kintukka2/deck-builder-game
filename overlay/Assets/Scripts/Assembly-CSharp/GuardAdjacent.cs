using System.Linq;

// Royal Guard: takes the hits aimed at its neighbors in the next battle.
public class GuardAdjacent : Stance
{
	protected override bool Taken
	{
		get { return base.Guarding; }
		set { base.Guarding = value; }
	}

	protected override string Label
	{
		get { return "On guard"; }
	}

	public override bool CanFloop()
	{
		return !Taken && base.CurrentLane.AdjacentLanes.Any(lane => lane != null && lane.HasCreature());
	}
}
