// Marsh Ranger: returns another of your creatures to your hand, healed and ready to play again.
public class RecallAlly : CreatureScript
{
	private const int MAX_HAND = 7;

	public override bool CanFloop()
	{
		if (base.GameInstance.GetCardsInHand(base.Owner) >= MAX_HAND)
		{
			return false;
		}
		foreach (Lane lane in base.GameInstance.GetLanes(base.Owner))
		{
			if (SelectionFilter(lane))
			{
				return true;
			}
		}
		return false;
	}

	public override bool SelectionFilter(Lane candidate)
	{
		return candidate.HasCreature() && candidate.GetCreature() != this;
	}

	// The AI only recalls a creature that is about to die without winning its fight.
	private CreatureScript DoomedAlly()
	{
		foreach (Lane lane in AITargetSelection(base.Owner, SelectionType.Creature))
		{
			CreatureScript ally = lane.GetCreature();
			if (ally.InDanger)
			{
				return ally;
			}
		}
		return null;
	}

	public override int EvaluateAbility()
	{
		CreatureScript ally = DoomedAlly();
		return (ally == null) ? int.MinValue : base.GameInstance.ScoreBoard() + ally.Data.Form.Cost;
	}

	private void Recall(Lane target)
	{
		TargetList.Add(target.GetCreature());
		DoEffect();
	}

	public override void OnTargetSelected(Lane target)
	{
		Recall(target);
		EndTargetSelection();
	}

	public override void Floop()
	{
		if (base.Owner == PlayerType.User)
		{
			StartTargetSelection(base.Owner, SelectionType.Creature, KFFLocalization.Get("!!PICK_A_CREATURE"));
			return;
		}
		Recall(DoomedAlly().CurrentLane);
	}

	public override bool DoResult(CardScript target)
	{
		base.GameInstance.RemoveCardFromPlay(target.Owner, target.CurrentLane.Index, CardType.Creature);
		base.GameInstance.PlaceCardInHand(target.Owner, target.Data);
		return true;
	}
}
