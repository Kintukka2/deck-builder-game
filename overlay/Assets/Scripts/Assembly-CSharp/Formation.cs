using System.Linq;

// The nations' stances: Iron Pikeman, Royal Guard, Banner Knight, Ronin Duelist, Mourner, Smoke Flier and Powder Master.
// They last until their owner's next turn starts, so they cover the opponent's next battle. BoardForecast plays by the same rules.
// Also what several of our effects do to a creature's place on the board.
public static class Formation
{
	private const string DOWN = "FX_Battle_AttackDown";
	private const int MAX_HAND = 7;
	public const int COVER = 2;       // Form Up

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
		game.FallenSince[0]++;
		game.FallenSince[1]++;
		Artifacts.Fallen(game, dead);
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

	// Form Up. A hit that would do something always does at least 1.
	public static int Cover(int damage)
	{
		return Buildings.Mead(damage, COVER);
	}

	// Another lane of its own side, on the board only: its model stays where it is.
	public static void Place(CreatureScript creature, Lane to)
	{
		creature.CurrentLane.Scripts[(int)CardType.Creature] = null;
		creature.CurrentLane = to;
		to.Scripts[(int)CardType.Creature] = creature;
	}

	// The same with its model, which rises anew in the other lane. It has not been played, so nothing greets it.
	public static void Move(CreatureScript creature, Lane to)
	{
		Lane from = creature.CurrentLane;
		Place(creature, to);
		if (CWFloopActionManager.Instant)
		{
			return;
		}
		CreatureManagerScript models = creature.GameInstance.CreatureManager;
		UnityEngine.Vector3 way = models.Spawn_Points[(int)creature.Owner, to.Index, 0].position - models.Spawn_Points[(int)creature.Owner, from.Index, 0].position;
		foreach (UnityEngine.GameObject effect in creature.FXList.Values.Where(effect => effect != null))
		{
			effect.transform.position += way;
		}
		models.RemoveInstance((int)creature.Owner, from.Index, CardType.Creature);
		creature.Risen = true;
		models.Summon((int)creature.Owner, to.Index, creature.Data.Form, creature);
		Mounts.ShowFallen(creature);
		GearTag.Watch(creature);
	}

	// Back to its owner's hand, or to the discard pile when that is full.
	public static void ReturnToHand(CardScript card)
	{
		GameState game = card.GameInstance;
		game.RemoveCardFromPlay(card.Owner, card.CurrentLane.Index, card.Data.Form.Type);
		if (game.GetCardsInHand(card.Owner) < MAX_HAND)
		{
			game.PlaceCardInHand(card.Owner, card.Data);
		}
		else
		{
			game.DiscardCard(card.Owner, card.Data);
		}
	}

	public static void StartTurn(GameState game, PlayerType player)
	{
		game.FormedUp[(int)player] = false;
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
