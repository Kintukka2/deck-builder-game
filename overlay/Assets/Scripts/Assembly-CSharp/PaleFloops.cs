using System.Collections.Generic;
using System.Linq;

// The Pale Covenant: whatever dies comes back, or feeds somebody.

// Grave Knight: Attack for each creature in its owner's discard pile.
public class ATKPerFallen : NationFloop
{
	private int Fallen
	{
		get { return base.GameInstance.GetDiscardPile(base.Owner).Count(card => card.Form.Type == CardType.Creature); }
	}

	protected override IEnumerable<CreatureScript> Targets
	{
		get { return OnlyIf(Fallen > 0); }
	}

	public override void PopulateLaneMods()
	{
		Expect(this, base.Data.Val1 * Fallen, 0);
	}

	public override bool DoResult(CardScript target)
	{
		base.ATKMod += base.Data.Val1 * Fallen;
		return true;
	}
}

// Mourner: a creature next to it that is destroyed goes to its owner's hand. The rule is in Formation.Bury.
public class MournAdjacent : Stance
{
	protected override bool Taken
	{
		get { return base.Mourning; }
		set { base.Mourning = value; }
	}

	protected override string Label
	{
		get { return "Mourning"; }
	}

	public override bool CanFloop()
	{
		return !Taken && base.CurrentLane.AdjacentLanes.Any(lane => lane != null && lane.HasCreature());
	}
}

// Corpse Stitcher: takes a neighbor apart and keeps half of what is left of it.
public class StitchAdjacent : ChoiceFloop
{
	protected override bool OwnSide
	{
		get { return true; }
	}

	protected override bool Fits(CreatureScript creature)
	{
		return Adjacent.Contains(creature);
	}

	protected override int Worth(CreatureScript creature)
	{
		CardScript.ResetMods();
		Expect(this, creature.ATK / 2, creature.Health / 2);
		Lane lane = creature.CurrentLane;
		lane.Scripts[(int)CardType.Creature] = null;
		try
		{
			return Score();
		}
		finally
		{
			lane.Scripts[(int)CardType.Creature] = creature;
		}
	}

	public override bool DoResult(CardScript target)
	{
		CreatureScript body = (CreatureScript)target;
		base.ATKMod += body.ATK / 2;
		base.DEFMod += body.Health / 2;
		base.GameInstance.RemoveCardFromPlay(body.Owner, body.CurrentLane.Index, CardType.Creature);
		base.GameInstance.DiscardCard(body.Owner, body.Data);
		return true;
	}
}

// Lich Abbot: Undying can save another creature after it has been used.
public class RenewUndying : Stance
{
	protected override bool Taken
	{
		get { return !base.GameInstance.UndyingUsed[(int)base.Owner]; }
		set { base.GameInstance.UndyingUsed[(int)base.Owner] = !value; }
	}

	protected override string Label
	{
		get { return "Undying again"; }
	}
}

// The Pale King: a creature from the discard pile stands up in an empty lane next to him.
public class RaiseFallen : NationFloop
{
	// The Royal Tomb and Night of the Open Graves raise by the same rules.
	public static bool CanStand(GameState game, PlayerType owner, CardItem card, Lane lane)
	{
		return lane != null && !lane.HasCreature() && !lane.Disabled && card.Form.Type == CardType.Creature
			&& (card.Form.Faction == Faction.Universal || game.IsLaneOfLandscapeType(owner, lane.Index, (LandscapeType)card.Form.Faction));
	}

	private Lane[] Room(CardItem card)
	{
		return base.CurrentLane.AdjacentLanes.Where(lane => CanStand(base.GameInstance, base.Owner, card, lane)).ToArray();
	}

	private List<CardItem> Fallen
	{
		get { return base.GameInstance.GetDiscardPile(base.Owner).Where(card => Room(card).Length > 0).ToList(); }
	}

	protected override IEnumerable<CreatureScript> Targets
	{
		get { return OnlyIf(Fallen.Count > 0); }
	}

	public static CreatureScript Stand(GameState game, PlayerType owner, CardItem card, Lane lane)
	{
		CreatureScript risen = (CreatureScript)card.Form.InstanceScript();
		risen.Data = card;
		risen.CurrentLane = lane;
		risen.Owner = owner;
		risen.GameInstance = game;
		risen.Fresh = true;
		lane.Scripts[(int)CardType.Creature] = risen;
		Gears.Arrive(risen);
		risen.Damage = risen.DEF - 1;
		return risen;
	}

	// From the discard pile into this lane, without anybody waiting for its model as for a played card.
	public static CreatureScript Raise(GameState game, PlayerType owner, CardItem card, Lane lane)
	{
		game.RemoveCardFromDiscardPile(owner, card);
		CreatureScript risen = Stand(game, owner, card, lane);
		game.CreaturesSummoned[(int)owner]++;
		if (!CWFloopActionManager.Instant)
		{
			risen.Risen = true;
			game.CreatureManager.Summon((int)owner, lane.Index, card.Form, risen);
		}
		foreach (Lane own in game.GetLanes(owner))
		{
			foreach (CardScript script in own.Scripts)
			{
				if (script != null)
				{
					script.OnCardEnterPlay(risen);
				}
			}
		}
		return risen;
	}

	// The average of everybody who could stand up.
	public override int EvaluateAbility()
	{
		CardScript.ResetMods();
		List<int> scores = new List<int>();
		foreach (CardItem card in Fallen)
		{
			Lane lane = Room(card)[0];
			Stand(base.GameInstance, base.Owner, card, lane);
			scores.Add(Score());
			lane.Scripts[(int)CardType.Creature] = null;
		}
		return (scores.Count == 0) ? int.MinValue : (int)scores.Average();
	}

	// GameState.DoResultSummon without the hand and the cost.
	public override bool DoResult(CardScript target)
	{
		List<CardItem> fallen = Fallen;
		if (fallen.Count == 0)
		{
			return true;
		}
		CardItem card = fallen[UnityEngine.Random.Range(0, fallen.Count)];
		Lane[] room = Room(card);
		Lane lane = room[UnityEngine.Random.Range(0, room.Length)];
		base.GameInstance.RemoveCardFromDiscardPile(base.Owner, card);
		CreatureScript risen = Stand(base.GameInstance, base.Owner, card, lane);
		base.GameInstance.CreaturesSummoned[(int)base.Owner]++;
		if (CWFloopActionManager.Instant)
		{
			if (base.GameInstance.CreatureManager != null)
			{
				risen.FinishSummoning();
			}
			return true;
		}
		// Once its model has risen, SummonScript tells the game to go on, as after playing a card.
		risen.OnSummon();
		BattlePhaseManager phases = BattlePhaseManager.GetInstance();
		phases.AddCardToHistory(card.Form.ID);
		base.GameInstance.CreatureManager.Summon((int)base.Owner, lane.Index, card.Form, risen);
		phases.Phase = (base.Owner == PlayerType.User) ? BattlePhase.P1SetupAction : BattlePhase.P2SetupAction;
		UICamera.useInputEnabler = false;
		return false;
	}
}
