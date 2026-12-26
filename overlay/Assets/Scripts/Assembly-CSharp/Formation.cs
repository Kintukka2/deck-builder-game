using System.Linq;

// The nations' stances: Iron Pikeman, Royal Guard, Banner Knight, Ronin Duelist, Mourner, Smoke Flier and Powder Master.
// They last until their owner's next turn starts, so they cover the opponent's next battle. BoardForecast plays by the same rules.
public static class Formation
{
	private const string DOWN = "FX_Battle_AttackDown";
	private const int MAX_HAND = 7;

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

	// A destroyed creature's card goes to the discard pile, or to its owner's hand if a Mourner stands next to it.
	public static void Bury(GameState game, CreatureScript dead)
	{
		CreatureScript mourner = dead.CurrentLane.AdjacentLanes.Where(lane => lane != null && lane.HasCreature()).Select(lane => lane.GetCreature())
			.FirstOrDefault(creature => creature.Mourning && creature.Health > 0);
		if (mourner == null || game.GetCardsInHand(dead.Owner) >= MAX_HAND)
		{
			game.DiscardCard(dead.Owner, dead.Data);
			return;
		}
		game.PlaceCardInHand(dead.Owner, dead.Data);
		NationTraits.Report(mourner, "Back to hand", string.Empty, null);
	}

	// Half, rounded up, against a creature that evades.
	public static int Evade(int damage)
	{
		return (damage + 1) / 2;
	}

	public static void StartTurn(GameState game, PlayerType player)
	{
		game.DoubleWall[(int)player] = false;
		game.DoubleBombs[(int)player] = false;
		foreach (Lane lane in game.GetLanes(player))
		{
			if (lane.HasCreature())
			{
				lane.GetCreature().Braced = 0;
				lane.GetCreature().Guarding = false;
				lane.GetCreature().Mourning = false;
				lane.GetCreature().Evading = false;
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
