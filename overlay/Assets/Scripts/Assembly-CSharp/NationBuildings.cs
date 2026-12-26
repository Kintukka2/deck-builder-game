using System.Collections.Generic;
using System.Linq;

// Buildings that only stand on their own nation's land. Those without a body have their rule in Buildings.

// ---- Iron Dominion ----

// Guard Post: this lane and the ones next to it.
public class NeighborBonus : LaneBuilding
{
	public override int DEFIn(Lane lane)
	{
		return (lane == base.CurrentLane || lane.IsAdjacentTo(base.CurrentLane)) ? base.Data.Val1 : 0;
	}
}

public class Gatehouse : LaneBuilding
{
}

// Siege Workshop.
public class DamageOnTurn : LaneBuilding
{
	protected virtual int Damage
	{
		get { return base.Data.Val1; }
	}

	protected override int Worth
	{
		get { return Damage + ((Opposite == null) ? 1 : 3); }
	}

	public override void StartTurn()
	{
		if (Opposite != null && Damage > 0)
		{
			Hurt(Opposite, Damage);
		}
	}
}

// The Great Keep.
public class SideBonus : LaneBuilding
{
	public override int DEFIn(Lane lane)
	{
		return base.Data.Val1;
	}
}

// ---- Emerald Collective ----

public class HuntersBlind : LaneBuilding
{
	protected override int Worth
	{
		get { return (Resident == null) ? 0 : 3; }
	}
}

// Poison Garden. It bites at the end of this side's battle, like all poison.
public class PoisonOnTurn : LaneBuilding
{
	protected override int Worth
	{
		get { return base.Data.Val1 + ((Opposite == null) ? 1 : 4); }
	}

	public override void StartTurn()
	{
		if (Opposite != null)
		{
			Opposite.Poison = Gears.Poison(Opposite.Poison, base.Data.Val1);
			Say(Opposite, string.Empty, DOWN);
			GearTag.Watch(Opposite);
		}
	}
}

// ---- Ivory Sultanate ----

public class Caravanserai : LaneBuilding
{
	protected override int Worth
	{
		get { return (base.GameInstance.CreatureFactionCount(base.Owner, Faction.Sand) >= NationTraits.CARAVAN_SIZE) ? 5 : 1; }
	}
}

// Grand Bazaar.
public class DrawOnTurn : LaneBuilding
{
	protected override int Worth
	{
		get { return GameState.CARD_POINT_VALUE * 2; }
	}

	public override void StartTurn()
	{
		for (int i = 0; i < base.Data.Val1; i++)
		{
			base.GameInstance.DrawCard(base.Owner);
		}
		Say(Resident, "+" + base.Data.Val1 + " card", POINT);
	}
}

// ---- Pale Covenant ----

// Tidy Graveyard.
public class DEFPerFallen : LaneBuilding
{
	public override int DEFIn(Lane lane)
	{
		return (lane == base.CurrentLane) ? base.Data.Val1 * Fallen.Count : 0;
	}
}

// Open Crypt.
public class ReturnOtherOnDeath : LaneBuilding
{
	protected override int Worth
	{
		get { return (Resident == null) ? 0 : GameState.CARD_POINT_VALUE; }
	}

	public override void OnCreatureDied(CardItem creature)
	{
		List<CardItem> others = Fallen.Where(card => card != creature).ToList();
		if (others.Count == 0 || HandFull)
		{
			return;
		}
		CardItem lucky = others[UnityEngine.Random.Range(0, others.Count)];
		base.GameInstance.RemoveCardFromDiscardPile(base.Owner, lucky);
		base.GameInstance.PlaceCardInHand(base.Owner, lucky);
		TriggerEffects();
	}
}

// Royal Tomb. Whoever rises does so while the turn begins, so the game does not wait for it as for a played card.
public class RaiseOnTurn : LaneBuilding
{
	private List<CardItem> Ready
	{
		get { return Fallen.Where(card => RaiseFallen.CanStand(base.GameInstance, base.Owner, card, base.CurrentLane)).ToList(); }
	}

	protected override int Worth
	{
		get { return (Fallen.Count == 0) ? 1 : 7; }
	}

	public override void StartTurn()
	{
		List<CardItem> ready = Ready;
		if (ready.Count == 0)
		{
			return;
		}
		CardItem card = ready[UnityEngine.Random.Range(0, ready.Count)];
		base.GameInstance.RemoveCardFromDiscardPile(base.Owner, card);
		CreatureScript risen = RaiseFallen.Stand(base.GameInstance, base.Owner, card, base.CurrentLane);
		base.GameInstance.CreaturesSummoned[(int)base.Owner]++;
		if (!CWFloopActionManager.Instant)
		{
			risen.Risen = true;
			base.GameInstance.CreatureManager.Summon((int)base.Owner, base.CurrentLane.Index, card.Form, risen);
		}
		foreach (Lane lane in base.GameInstance.GetLanes(base.Owner))
		{
			foreach (CardScript script in lane.Scripts)
			{
				if (script != null)
				{
					script.OnCardEnterPlay(risen);
				}
			}
		}
		Say(risen, string.Empty, HEAL);
	}
}

// ---- Frostfang Clans ----

// Fighting Pit.
public class FightOnPlay : LaneBuilding
{
	protected override int Worth
	{
		get { return (Resident == null) ? 3 : 1; }
	}

	public override void Expect(CardItem card, ref int attack, ref int defense, ref int wounds)
	{
		attack += base.Data.Val2;
		wounds += base.Data.Val1;
	}

	protected override void Welcome(CreatureScript creature)
	{
		creature.TakeDamage(null, base.Data.Val1);
		ModifyATK(creature, base.Data.Val2);
		Say(creature, "+" + base.Data.Val2, UP);
	}
}

public class MeadHall : LaneBuilding
{
}

// ---- Sapphire Armada ----

// Fish Market.
public class MagicOnVictory : LaneBuilding
{
	protected override int Worth
	{
		get { return (Resident == null || Opposite == null) ? 1 : 3; }
	}

	public override void OnCreatureWon()
	{
		// Striking back in the opponent's turn: the magic for the next turn has been counted out already.
		if (Resident != null && Gears.Counterattack(Resident))
		{
			base.GameInstance.AddMagicPoints(base.Owner, base.Data.Val1, false);
		}
		else
		{
			base.GameInstance.AddBonusPoints(base.Owner, base.Data.Val1);
		}
		Say(Resident, "+" + base.Data.Val1 + " magic", POINT);
	}
}

public class SmugglersCove : LaneBuilding
{
	public override void OnHeroHit(CreatureScript creature)
	{
		base.GameInstance.DrawCard(base.Owner);
		Say(creature, "+1 card", POINT);
	}
}

// Cannon Fort.
public class DamagePerCardOnTurn : DamageOnTurn
{
	protected override int Damage
	{
		get { return base.Data.Val1 * base.GameInstance.GetCardsInHand(base.Owner); }
	}
}

// ---- Jade Dynasty ----

// Mountain Dojo: one Floop more each turn, whoever stands in this lane.
public class FloopAgain : LaneBuilding
{
	private bool used;

	protected override int Worth
	{
		get { return (Resident == null || Resident.Data.Form.FloopCost == 0) ? 1 : 5; }
	}

	public override void StartTurn()
	{
		used = false;
	}

	public override void OnCreatureFlooped()
	{
		if (!used && Resident != null)
		{
			used = true;
			Resident.Flooped = false;
			Say(Resident, string.Empty, null);
		}
	}
}

// Hall of Masters.
public class BonusOnAnyFloop : LaneBuilding
{
	protected override int Worth
	{
		get { return (Resident == null) ? 1 : 1 + Allies.Count() * 2; }
	}

	public override void OnAnyFloop(CreatureScript creature)
	{
		if (Resident != null)
		{
			ModifyATK(Resident, base.Data.Val1);
			ModifyDEF(Resident, base.Data.Val1);
			Say(Resident, "+" + base.Data.Val1 + "/+" + base.Data.Val1, UP);
		}
	}
}

// Palace of a Thousand Steps.
public class SidePalace : LaneBuilding
{
	protected override int Worth
	{
		get { return 1 + Allies.Count() * 2; }
	}
}

// ---- Skybound Order ----

// Kite Tower.
public class DrawOnPlay : LaneBuilding
{
	protected override int Worth
	{
		get { return (Resident == null) ? GameState.CARD_POINT_VALUE + 1 : 1; }
	}

	protected override void Welcome(CreatureScript creature)
	{
		base.GameInstance.DrawCard(base.Owner);
		Say(creature, "+1 card", POINT);
	}
}

public class LaunchTower : LaneBuilding
{
	protected override int Worth
	{
		get { return (Resident == null) ? 0 : 3; }
	}
}

// Bomb Factory.
public class HeroDamageOnTurn : LaneBuilding
{
	protected override int Worth
	{
		get { return base.Data.Val1 * 3; }
	}

	public override void StartTurn()
	{
		CWBattleSequenceController.GetInstance().result = string.Empty;     // or an old crit would double it
		base.GameInstance.DealDamage(!base.Owner, base.Data.Val1);
		Say(Resident, "-" + base.Data.Val1, null);
	}
}
