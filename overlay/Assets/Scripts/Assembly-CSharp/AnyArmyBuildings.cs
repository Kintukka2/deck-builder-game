using System.Linq;

// Buildings any army can use, in any lane.

// Palisade, Smithy, Barracks: Attack and Defense for this lane.
public class LaneBonus : LaneBuilding
{
	public override int ATKIn(Lane lane)
	{
		return (lane == base.CurrentLane) ? base.Data.Val1 : 0;
	}

	public override int DEFIn(Lane lane)
	{
		return (lane == base.CurrentLane) ? base.Data.Val2 : 0;
	}
}

// Field Hospital.
public class HealLane : LaneBuilding
{
	protected override int Worth
	{
		get { return (Resident == null) ? 0 : base.Data.Val1; }
	}

	public override void StartTurn()
	{
		if (Resident != null)
		{
			HealUp(Resident, base.Data.Val1);
		}
	}
}

// Ballista Tower.
public class DamageOnPlay : LaneBuilding
{
	protected override int Worth
	{
		get { return (Opposite != null && Resident == null) ? base.Data.Val1 + 1 : 1; }
	}

	protected override void Welcome(CreatureScript creature)
	{
		if (Opposite != null)
		{
			Hurt(Opposite, base.Data.Val1);
		}
	}
}

// The rule is in Buildings.KeepsOut.
public class CastleMoat : LaneBuilding
{
	protected override int Worth
	{
		get { return (Opposite == null) ? 4 : 2; }
	}
}

// The rule is in Buildings.FloopDiscount.
public class TrainingYard : LaneBuilding
{
	protected override int Worth
	{
		get { return (Resident == null || Resident.Data.Form.FloopCost == 0) ? 0 : 3; }
	}
}

// Ransom Office. It goes with the creature it pays for.
public class RansomOffice : LaneBuilding
{
	protected override int Worth
	{
		get { return (Resident == null) ? 0 : GameState.CARD_POINT_VALUE + (Resident.InDanger ? Resident.Data.Form.Cost : 0); }
	}

	public override void OnCreatureDied(CardItem creature)
	{
		// A Mourner may have brought it home already.
		if (HandFull || !base.GameInstance.GetDiscardPile(base.Owner).Contains(creature))
		{
			return;
		}
		base.GameInstance.RemoveCardFromDiscardPile(base.Owner, creature);
		base.GameInstance.PlaceCardInHand(base.Owner, creature);
		TriggerEffects();
		base.GameInstance.DiscardCard(base.Owner, base.Data);
		base.GameInstance.RemoveCardFromPlay(base.Owner, base.CurrentLane.Index, CardType.Building);
	}
}

// Royal Stables.
public class MountedBonusOnPlay : LaneBuilding
{
	protected override int Worth
	{
		get { return (Resident == null) ? 3 : 1; }
	}

	public override void Expect(CardItem card, ref int attack, ref int defense, ref int wounds)
	{
		if (Mounts.KindOf(card) != Mount.None)
		{
			attack += base.Data.Val1;
			defense += base.Data.Val2;
		}
	}

	protected override void Welcome(CreatureScript creature)
	{
		if (Mounts.Ready(creature))
		{
			ModifyATK(creature, base.Data.Val1);
			ModifyDEF(creature, base.Data.Val2);
			Say(creature, "+" + base.Data.Val1 + "/+" + base.Data.Val2, UP);
		}
	}
}

// Beacon Tower.
public class AvengeLane : LaneBuilding
{
	protected override int Worth
	{
		get { return (Resident == null) ? 0 : Neighbors.Count() * 2; }
	}

	public override void OnCreatureDied(CardItem creature)
	{
		foreach (CreatureScript neighbor in Neighbors)
		{
			ModifyATK(neighbor, base.Data.Val1);
			Say(neighbor, "+" + base.Data.Val1, UP);
		}
	}
}

// Mercenary Camp.
public class NationBonusOnPlay : LaneBuilding
{
	protected override int Worth
	{
		get { return (Resident == null) ? base.Data.Val1 * ATKPerNation.Count(base.GameInstance, base.Owner) + 1 : 1; }
	}

	public override void Expect(CardItem card, ref int attack, ref int defense, ref int wounds)
	{
		int nations = ATKPerNation.Count(base.GameInstance, base.Owner);
		if (card.Form.Faction != Faction.Universal && !Allies.Any(ally => ally.Data.Form.Faction == card.Form.Faction))
		{
			nations++;
		}
		attack += base.Data.Val1 * nations;
		defense += base.Data.Val1 * nations;
	}

	protected override void Welcome(CreatureScript creature)
	{
		int gain = base.Data.Val1 * ATKPerNation.Count(base.GameInstance, base.Owner);
		if (gain > 0)
		{
			ModifyATK(creature, gain);
			ModifyDEF(creature, gain);
			Say(creature, "+" + gain + "/+" + gain, UP);
		}
	}
}

// Tax Office.
public class MagicOnTurn : LaneBuilding
{
	protected override int Worth
	{
		get { return 5; }
	}

	public override void StartTurn()
	{
		base.GameInstance.AddMagicPoints(base.Owner, base.Data.Val1, false);
		Say(Resident, "+" + base.Data.Val1 + " magic", POINT);
	}
}

// Great Infirmary.
public class HealAllOnTurn : LaneBuilding
{
	protected override int Worth
	{
		get { return Allies.Count() * base.Data.Val1; }
	}

	public override void StartTurn()
	{
		foreach (CreatureScript ally in Allies.ToList())
		{
			HealUp(ally, base.Data.Val1);
		}
	}
}

// The rule is in Buildings.IsArena.
public class Colosseum : LaneBuilding
{
}
