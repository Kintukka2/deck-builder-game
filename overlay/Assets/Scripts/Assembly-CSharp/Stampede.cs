// Spell: your Mounted creatures gain Attack until the turn ends.
public class Stampede : SpellScript
{
	public new static bool CanPlay(PlayerType player, int lane, CardForm card)
	{
		return CardScript.CanPlay(player, lane, card) && GameState.Instance.GetLanes(player).Exists(Runs);
	}

	private static bool Runs(Lane lane)
	{
		return lane.HasCreature() && Mounts.Ready(lane.GetCreature());
	}

	public new static int EvaluateLanePlacement(PlayerType player, Lane lane, CardItem item)
	{
		CardScript.ResetMods();
		foreach (Lane own in GameState.Instance.GetLanes(player))
		{
			if (Runs(own))
			{
				CardScript.LaneMods[(int)player, own.Index].ATK = item.Val1;
			}
		}
		CardScript.APMods[(int)player] = -item.Form.DetermineCost(player);
		return CardScript.ScoreBoard(player);
	}

	public override void Cast()
	{
		foreach (Lane lane in base.GameInstance.GetLanes(base.Owner))
		{
			if (Runs(lane))
			{
				TargetList.Add(lane.GetCreature());
			}
		}
		DoEffect();
	}

	public override bool DoResult(CardScript target)
	{
		NationTraits.GainThisTurn((CreatureScript)target, base.Data.Val1);
		return true;
	}
}
