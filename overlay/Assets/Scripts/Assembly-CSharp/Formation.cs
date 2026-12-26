using System.Linq;

// The Iron Dominion's stances: Iron Pikeman, Royal Guard and Banner Knight. They last until their owner's next turn
// starts, so they cover the opponent's next battle. BoardForecast plays by the same rules.
public static class Formation
{
	private const string DOWN = "FX_Battle_AttackDown";

	// Who really takes a hit in battle that is aimed at this creature: a Royal Guard next to it, the healthier one of two.
	public static CreatureScript Defender(CreatureScript target)
	{
		if (target == null || target.Guarding)
		{
			return target;
		}
		CreatureScript guard = target.CurrentLane.AdjacentLanes.Where(lane => lane != null && lane.HasCreature()).Select(lane => lane.GetCreature())
			.Where(creature => creature.Guarding && creature.Health > 0).OrderByDescending(creature => creature.Health).FirstOrDefault();
		if (guard == null)
		{
			return target;
		}
		NationTraits.Report(guard, "Royal Guard", string.Empty, null);
		return guard;
	}

	// The attacker runs into a braced creature's pike, whether or not its attack got through.
	public static bool Brace(CreatureScript attacker, CreatureScript target)
	{
		if (target == null || target.Braced <= 0 || attacker.ATK <= 0 || attacker.Health <= 0)
		{
			return false;
		}
		attacker.TakeDamage(null, target.Braced);
		NationTraits.Report(attacker, "Pike", "-" + attacker.DamageLastTurn, DOWN);
		return true;
	}

	public static void StartTurn(GameState game, PlayerType player)
	{
		game.DoubleWall[(int)player] = false;
		foreach (Lane lane in game.GetLanes(player))
		{
			if (lane.HasCreature())
			{
				lane.GetCreature().Braced = 0;
				lane.GetCreature().Guarding = false;
			}
		}
	}
}

// A Floop that changes how this creature or its side fights, not a number on a card. The AI judges it by trying it.
public abstract class Stance : CreatureScript
{
	protected abstract bool Taken { get; set; }

	protected abstract string Label { get; }

	public override bool CanFloop()
	{
		return !Taken;
	}

	public override int EvaluateAbility()
	{
		bool before = Taken;
		CardScript.ResetMods();
		CardScript.APMods[(int)base.Owner] = -DetermineFloopCost();
		Taken = true;
		try
		{
			return CardScript.ScoreBoard(base.Owner);
		}
		finally
		{
			Taken = before;
		}
	}

	public override void Floop()
	{
		TargetList.Add(this);
		DoEffect();
	}

	public override bool DoResult(CardScript target)
	{
		Taken = true;
		NationTraits.Report(this, Label, string.Empty, null);
		GearTag.Watch(this);
		return true;
	}
}
