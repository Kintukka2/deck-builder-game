// A piece of gear, or a mount, as a card. The port knows three kinds of card, so gear is played like a spell on one of
// your own creatures and then stays on it. What it does there is in Gears.cs and Mounts.cs.
public class GearCard : SpellScript
{
	private static bool Fits(Lane lane, CardForm card)
	{
		return lane.HasCreature() && !lane.GetCreature().MarkedForDeath && lane.GetCreature().Health > 0
			&& (card.Steed == Steed.None || Mounts.CanRide(lane.GetCreature().Data.Form));
	}

	private static bool Taken(CreatureScript creature, CardForm card)
	{
		return ((card.Steed == Steed.None) ? creature.GearCard : creature.SteedCard) != null;
	}

	public new static bool CanPlay(PlayerType player, int lane, CardForm card)
	{
		return CardScript.CanPlay(player, lane, card) && BestLane(player, card, null) != null;
	}

	// The AI never swaps; the player may. With no item given: any lane where it could go.
	private static Lane BestLane(PlayerType player, CardForm card, CardItem gear)
	{
		Lane best = null;
		int bestScore = 0;
		foreach (Lane lane in GameState.Instance.GetLanes(player))
		{
			if (!Fits(lane, card) || (player == PlayerType.Opponent && Taken(lane.GetCreature(), card)))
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
		return BoardForecast.ScoreGear(GameState.Instance, player, item, BestLane(player, item.Form, item));
	}

	public override bool SelectionFilter(Lane candidate)
	{
		return Fits(candidate, base.Data.Form);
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
		Attach(BestLane(base.Owner, base.Data.Form, base.Data));
	}

	public override bool DoResult(CardScript target)
	{
		if (base.Data.Form.Steed != Steed.None)
		{
			Mounts.Saddle((CreatureScript)target, base.Data);
		}
		else
		{
			Gears.Equip((CreatureScript)target, base.Data);
		}
		return true;
	}
}
