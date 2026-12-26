using System;
using System.Collections.Generic;
using System.Linq;

// The nineteen spells of the nations. They need one lane of their nation's land. Each is named after its card.

// ---- Iron Dominion ----

public class RequisitionForm : TableSpell
{
	private List<CardItem> Stored
	{
		get { return base.GameInstance.GetDeck(base.Owner).GetCards().Where(card => card.Form.Type == CardType.Building).ToList(); }
	}

	protected override bool Works
	{
		get { return Stored.Count > 0; }
	}

	protected override int Worth()
	{
		CardScript.ResetMods();
		return Score(GameState.CARD_POINT_VALUE);
	}

	protected override void Happen()
	{
		CardItem card = Stored[UnityEngine.Random.Range(0, Stored.Count)];
		base.GameInstance.GetDeck(base.Owner).RemoveCard(card);
		Take(card);
	}
}

// The rule is in Formation.Cover. It covers creatures that arrive later, too.
public class FormUp : WideSpell
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return base.GameInstance.FormedUp[(int)base.Owner] ? new List<CreatureScript>() : Creatures(base.Owner); }
	}

	protected override int Worth()
	{
		return ScoreIf(() => base.GameInstance.FormedUp[(int)base.Owner] = true, () => base.GameInstance.FormedUp[(int)base.Owner] = false);
	}

	public override bool DoResult(CardScript target)
	{
		base.GameInstance.FormedUp[(int)base.Owner] = true;
		GearTag.Watch((CreatureScript)target);
		return true;
	}
}

public class EveryoneDigs : WideSpell
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Creatures(base.Owner); }
	}

	protected override void ExpectFor(CreatureScript creature)
	{
		Expect(creature, 0, base.Data.Val1);
	}

	public override bool DoResult(CardScript target)
	{
		((CreatureScript)target).DEFMod += base.Data.Val1;
		return true;
	}
}

// ---- Emerald Collective ----

public class PoisonedWell : WideSpell
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Creatures(Foe); }
	}

	private void Drink(CreatureScript creature)
	{
		creature.Poison = Gears.Poison(creature.Poison, base.Data.Val1);
	}

	protected override int Worth()
	{
		List<CreatureScript> all = Targets.ToList();
		List<int> before = all.Select(creature => creature.Poison).ToList();
		return ScoreIf(() => all.ForEach(Drink), () => { for (int i = 0; i < all.Count; i++) { all[i].Poison = before[i]; } });
	}

	public override bool DoResult(CardScript target)
	{
		Drink((CreatureScript)target);
		GearTag.Watch((CreatureScript)target);
		return true;
	}
}

public class BackIntoTheTrees : WideSpell
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Creatures(base.Owner).Where(creature => creature.HasAttacked && creature.Data.Form.Faction == base.Data.Form.Faction); }
	}

	protected override int Worth()
	{
		List<CreatureScript> all = Targets.ToList();
		return ScoreIf(() => all.ForEach(creature => creature.HasAttacked = false), () => all.ForEach(creature => creature.HasAttacked = true));
	}

	public override bool DoResult(CardScript target)
	{
		((CreatureScript)target).HasAttacked = false;
		NationTraits.Report((CreatureScript)target, "Hidden", string.Empty, null);
		return true;
	}
}

// ---- Ivory Sultanate ----

public class CollectTheTolls : TableSpell
{
	private int Toll
	{
		get { return base.Data.Val1 * Creatures(base.Owner).Count; }
	}

	protected override bool Works
	{
		get { return Toll > 0 && (base.Owner == PlayerType.User || CanSpend(Toll, true)); }
	}

	protected override int Worth()
	{
		CardScript.ResetMods();
		return Score(Toll);
	}

	protected override void Happen()
	{
		base.GameInstance.AddMagicPoints(base.Owner, Toll, false);
	}
}

public class GenerousOffer : ChoiceSpell
{
	protected override int WorthOf(CreatureScript creature)
	{
		return ScoreWithout(creature, -GameState.CARD_POINT_VALUE);
	}

	public override bool DoResult(CardScript target)
	{
		Formation.ReturnToHand(target);
		return true;
	}
}

// ---- Pale Covenant ----

public class WakeUpCall : FetchSpell
{
	public override bool CardFilter(CardItem item)
	{
		return item.Form.Type == CardType.Creature;
	}
}

// First who burns, then who gets hurt.
public class BlackCandle : OwnSpell
{
	private CreatureScript gift;
	private int flame;

	private IEnumerable<CreatureScript> Gifts
	{
		get { return Creatures(base.Owner).Where(creature => creature.ATK > 0); }
	}

	protected override bool Works
	{
		get { return Gifts.Any() && Creatures(Foe).Any(); }
	}

	private int WorthOf(CreatureScript given, CreatureScript victim)
	{
		CardScript.ResetMods();
		ExpectDestroyed(given);
		Expect(victim, 0, -given.ATK);
		return Score();
	}

	private IEnumerable<KeyValuePair<CreatureScript, CreatureScript>> Pairs
	{
		get { return Gifts.SelectMany(given => Creatures(Foe).Select(victim => new KeyValuePair<CreatureScript, CreatureScript>(given, victim))).ToList(); }
	}

	protected override int Worth()
	{
		return Pairs.Max(pair => WorthOf(pair.Key, pair.Value));
	}

	public override bool SelectionFilter(Lane candidate)
	{
		return candidate.HasCreature() && ((gift == null) ? Gifts : Creatures(Foe)).Contains(candidate.GetCreature());
	}

	public override void OnTargetSelected(Lane target)
	{
		EndTargetSelection();
		if (gift != null)
		{
			Burn(gift, target.GetCreature());
			return;
		}
		gift = target.GetCreature();
		StartTargetSelection(Foe, SelectionType.Creature, KFFLocalization.Get("!!TAP_CREATURE_TO_ATTACK"));
	}

	private void Burn(CreatureScript given, CreatureScript victim)
	{
		gift = given;
		flame = given.ATK;
		DoEffectOn(new[] { given, victim });
	}

	public override void Cast()
	{
		if (base.Owner == PlayerType.User)
		{
			StartTargetSelection(base.Owner, SelectionType.Creature, KFFLocalization.Get("!!PICK_A_SACRIFICE"));
			return;
		}
		KeyValuePair<CreatureScript, CreatureScript> best = Pairs.OrderByDescending(pair => WorthOf(pair.Key, pair.Value)).First();
		Burn(best.Key, best.Value);
	}

	public override bool DoResult(CardScript target)
	{
		if (target == gift)
		{
			Destroy(gift);
		}
		else
		{
			Hit((CreatureScript)target, this, flame);
		}
		return true;
	}
}

// Raised by the Royal Tomb's rules: on land they could be played on, and nobody waits for their models.
public class OpenGraves : TableSpell
{
	private List<CardItem> Ready(Lane lane)
	{
		return base.GameInstance.GetDiscardPile(base.Owner).Where(card => RaiseFallen.CanStand(base.GameInstance, base.Owner, card, lane)).ToList();
	}

	protected override bool Works
	{
		get { return EmptyLanes(base.Owner).Any(lane => Ready(lane).Count > 0); }
	}

	// As if the first who can stand up did.
	protected override int Worth()
	{
		List<Lane> filled = new List<Lane>();
		List<CardItem> used = new List<CardItem>();
		Action rise = () =>
		{
			foreach (Lane lane in EmptyLanes(base.Owner))
			{
				CardItem card = Ready(lane).FirstOrDefault(fallen => !used.Contains(fallen));
				if (card != null)
				{
					RaiseFallen.Stand(base.GameInstance, base.Owner, card, lane);
					used.Add(card);
					filled.Add(lane);
				}
			}
		};
		return ScoreIf(rise, () => filled.ForEach(lane => lane.Scripts[(int)CardType.Creature] = null));
	}

	protected override void Happen()
	{
		foreach (Lane lane in EmptyLanes(base.Owner))
		{
			List<CardItem> ready = Ready(lane);
			if (ready.Count > 0)
			{
				RaiseFallen.Raise(base.GameInstance, base.Owner, ready[UnityEngine.Random.Range(0, ready.Count)], lane);
			}
		}
	}
}

// ---- Frostfang Clans ----

public class SpicedMead : WideSpell
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Creatures(base.Owner); }
	}

	protected override void ExpectFor(CreatureScript creature)
	{
		Expect(creature, base.Data.Val2, -base.Data.Val1);
	}

	public override bool DoResult(CardScript target)
	{
		Hit((CreatureScript)target, this, base.Data.Val1);
		((CreatureScript)target).ATKMod += base.Data.Val2;
		return true;
	}
}

public class AxThrowingContest : WideSpell
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Creatures(base.Owner).Where(creature => creature.Damage > 0).Select(creature => creature.Enemy).Where(enemy => enemy != null && enemy.Health > 0); }
	}

	protected override void ExpectFor(CreatureScript creature)
	{
		Expect(creature, 0, -base.Data.Val1);
	}

	public override bool DoResult(CardScript target)
	{
		Hit((CreatureScript)target, this, base.Data.Val1);
		return true;
	}
}

// ---- Sapphire Armada ----

// Counted from the end of its owner's last turn: Formation.Bury and GameState.EndTurn.
public class MessageInABottle : TableSpell
{
	private int Lost
	{
		get { return base.GameInstance.FallenSince[(int)base.Owner]; }
	}

	protected override bool Works
	{
		get { return Lost > 0 && base.GameInstance.GetDeck(base.Owner).CardCount() > 0; }
	}

	protected override int Worth()
	{
		CardScript.ResetMods();
		return Score(Math.Min(Lost, GameState.MAX_HAND - OtherCards) * GameState.CARD_POINT_VALUE);
	}

	protected override void Happen()
	{
		for (int i = Lost; i > 0; i--)
		{
			base.GameInstance.DrawCard(base.Owner);
		}
	}
}

public class BoardingParty : TableSpell
{
	protected override bool Works
	{
		get { return base.GameInstance.GetCardsInHand(Foe) > 0; }
	}

	protected override int Worth()
	{
		CardScript.ResetMods();
		return Score(GameState.CARD_POINT_VALUE * 2);
	}

	protected override void Happen()
	{
		List<CardItem> hand = base.GameInstance.GetHand(Foe);
		CardItem card = hand[UnityEngine.Random.Range(0, hand.Count)];
		base.GameInstance.RemoveCardFromHand(Foe, card);
		Take(card);
	}
}

public class Broadside : WideSpell
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return (OtherCards > 0) ? Creatures(Foe) : new List<CreatureScript>(); }
	}

	protected override void ExpectFor(CreatureScript creature)
	{
		Expect(creature, 0, -base.Data.Val1 * OtherCards);
	}

	public override bool DoResult(CardScript target)
	{
		Hit((CreatureScript)target, this, base.Data.Val1 * OtherCards);
		return true;
	}
}

// ---- Jade Dynasty ----

public class MastersLesson : ChoiceSpell
{
	protected override bool OwnSide
	{
		get { return true; }
	}

	protected override bool Fits(CreatureScript creature)
	{
		return Spent.Contains(creature);
	}

	protected override int WorthOf(CreatureScript creature)
	{
		return Score(FloopGains(new[] { creature }, base.GameInstance.GetMagicPoints(base.Owner) - Cost));
	}

	public override bool DoResult(CardScript target)
	{
		target.Flooped = false;
		NationTraits.Report((CreatureScript)target, "Ready again", string.Empty, null);
		return true;
	}
}

// Until the end of the turn: GameState.EndTurn.
public class PerfectMorning : TableSpell
{
	protected override bool Works
	{
		get { return Rested.Any(creature => creature.DetermineFloopCost() > 0); }
	}

	// Only what it adds to the Floops that could be paid for anyway.
	protected override int Worth()
	{
		int magic = base.GameInstance.GetMagicPoints(base.Owner), flat = base.GameInstance.GetFlatFloopCost(base.Owner), mod = base.GameInstance.GetFloopCostMod(base.Owner);
		int paid = FloopGains(Rested, magic);
		base.GameInstance.SetFlatFloopCost(base.Owner, 0);
		int free = FloopGains(Rested, magic - Cost);
		base.GameInstance.SetFlatFloopCost(base.Owner, flat);
		base.GameInstance.AddFloopCostMod(base.Owner, mod);
		return Score(free - paid);
	}

	protected override void Happen()
	{
		base.GameInstance.SetFlatFloopCost(base.Owner, 0);
	}
}

// ---- Skybound Order ----

public class Tailwind : MoveSpell
{
	protected override int Boost
	{
		get { return base.Data.Val1; }
	}

	protected override IEnumerable<Lane> Room(CreatureScript creature)
	{
		return EmptyLanes(base.Owner);
	}
}

public class DropEverything : TableSpell
{
	protected override PlayerType Shown
	{
		get { return Foe; }
	}

	private int Load
	{
		get { return base.Data.Val1 * Creatures(base.Owner).Count; }
	}

	protected override bool Works
	{
		get { return Load > 0; }
	}

	protected override int Worth()
	{
		CardScript.ResetMods();
		CardScript.HealthMods[(int)Foe] = -Math.Min(base.GameInstance.GetHealth(Foe), Load);
		return Score();
	}

	protected override void Happen()
	{
		base.GameInstance.DealDamage(Foe, Load);
	}
}
