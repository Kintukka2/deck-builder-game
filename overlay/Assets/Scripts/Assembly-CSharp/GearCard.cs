// A piece of gear as a card. The port knows three kinds of card, so gear is played like a spell on one of
// your own creatures and then stays on it. What it does there is in Gears.cs.
public class GearCard : SpellScript
{
	private static bool CanWear(Lane lane)
	{
		return lane.HasCreature() && !lane.GetCreature().MarkedForDeath && lane.GetCreature().Health > 0;
	}

	public new static bool CanPlay(PlayerType player, int lane, CardForm card)
	{
		return CardScript.CanPlay(player, lane, card) && BestLane(player, null) != null;
	}

	// The AI never swaps gear; the player may. With no card given: any lane where it could go.
	private static Lane BestLane(PlayerType player, CardItem gear)
	{
		Lane best = null;
		int bestScore = 0;
		foreach (Lane lane in GameState.Instance.GetLanes(player))
		{
			if (!CanWear(lane) || (player == PlayerType.Opponent && lane.GetCreature().GearCard != null))
			{
				continue;
			}
			int score = (gear == null) ? 0 : BoardForecast.ScoreGear(GameState.Instance, player, gear, lane);
			if (best == null || score > bestScore)
			{
				best = lane;
				bestScore = score;
			}
		}
		return best;
	}

	public new static int EvaluateLanePlacement(PlayerType player, Lane lane, CardItem item)
	{
		return BoardForecast.ScoreGear(GameState.Instance, player, item, BestLane(player, item));
	}

	public override bool SelectionFilter(Lane candidate)
	{
		return CanWear(candidate);
	}

	private void Attach(Lane lane)
	{
		TargetList.Add(lane.GetCreature());
		DoEffect();
	}

	public override void OnTargetSelected(Lane target)
	{
		Attach(target);
		EndTargetSelection();
	}

	public override void Cast()
	{
		if (base.Owner == PlayerType.User)
		{
			StartTargetSelection(base.Owner, SelectionType.Creature, KFFLocalization.Get("!!PICK_A_CREATURE"));
			return;
		}
		Attach(BestLane(base.Owner, base.Data));
	}

	public override bool DoResult(CardScript target)
	{
		Gears.Equip((CreatureScript)target, base.Data);
		return true;
	}
}
