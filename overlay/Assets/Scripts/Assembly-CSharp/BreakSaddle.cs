using System.Collections.Generic;

// Spell: the mount of an opposing creature is destroyed, as if the creature had been. Beasts have no mount to lose.
public class BreakSaddle : SpellScript
{
	private static bool Rides(Lane lane)
	{
		return lane.HasCreature() && !lane.GetCreature().MarkedForDeath && Mounts.Ready(lane.GetCreature()) && Mounts.KindOf(lane.GetCreature()) == Mount.Rider;
	}

	public new static bool CanPlay(PlayerType player, int lane, CardForm card)
	{
		return CardScript.CanPlay(player, lane, card) && GameState.Instance.GetLanes(!player).Exists(Rides);
	}

	// The creature that loses the most, seen from the side that plays the card.
	private static Lane Best(PlayerType player, CardForm card, out int score)
	{
		Lane best = null;
		score = int.MinValue;
		foreach (Lane lane in GameState.Instance.GetLanes(!player))
		{
			if (!Rides(lane))
			{
				continue;
			}
			CreatureScript creature = lane.GetCreature();
			CardScript.ResetMods();
			CardScript.LaneMods[(int)(!player), lane.Index].ATK = Mounts.Survivor(Mount.Rider, creature.Data.OwnATK) - creature.BaseATK;
			CardScript.LaneMods[(int)(!player), lane.Index].DEF = Mounts.Survivor(Mount.Rider, creature.Data.OwnDEF) + creature.DEFMod - creature.Health;
			CardScript.APMods[(int)player] = -card.DetermineCost(player);
			int result = CardScript.ScoreBoard(player);
			if (best == null || result > score)
			{
				best = lane;
				score = result;
			}
		}
		return best;
	}

	public new static int EvaluateLanePlacement(PlayerType player, Lane lane, CardItem item)
	{
		int score;
		Best(player, item.Form, out score);
		return score;
	}

	public override bool SelectionFilter(Lane candidate)
	{
		return Rides(candidate);
	}

	private void Break(Lane lane)
	{
		TargetList.Add(lane.GetCreature());
		DoEffect();
	}

	public override void OnTargetSelected(Lane target)
	{
		Break(target);
		EndTargetSelection();
	}

	public override void Cast()
	{
		if (base.Owner == PlayerType.User)
		{
			StartTargetSelection(!base.Owner, SelectionType.Creature, KFFLocalization.Get("!!PICK_A_CREATURE"));
			return;
		}
		int score;
		Break(Best(base.Owner, base.Data.Form, out score));
	}

	public override bool DoResult(CardScript target)
	{
		Mounts.TryFall((CreatureScript)target);
		return true;
	}
}
