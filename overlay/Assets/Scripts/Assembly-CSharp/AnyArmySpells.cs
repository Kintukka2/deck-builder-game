using System;
using System.Collections.Generic;
using System.Linq;

// The seventeen spells any army can use. Each is named after its card.

public class ForcedMarch : MoveSpell
{
	protected override IEnumerable<Lane> Room(CreatureScript creature)
	{
		return creature.CurrentLane.AdjacentLanes.Where(lane => lane != null && !lane.HasCreature() && !lane.Disabled);
	}
}

public class Retreat : ChoiceSpell
{
	protected override bool OwnSide
	{
		get { return true; }
	}

	protected override int WorthOf(CreatureScript creature)
	{
		return ScoreWithout(creature, GameState.CARD_POINT_VALUE);
	}

	public override bool DoResult(CardScript target)
	{
		Formation.ReturnToHand(target);
		return true;
	}
}

public class SellTheSilver : TableSpell
{
	protected override bool Works
	{
		get { return base.Owner == PlayerType.User || CanSpend(base.Data.Val1, false); }
	}

	protected override int Worth()
	{
		CardScript.ResetMods();
		return Score(base.Data.Val1 - OtherCards * GameState.CARD_POINT_VALUE);
	}

	protected override void Happen()
	{
		foreach (CardItem card in base.GameInstance.GetHand(base.Owner).ToList())
		{
			base.GameInstance.RemoveCardFromHand(base.Owner, card);
			base.GameInstance.DiscardCard(base.Owner, card);
		}
		base.GameInstance.AddMagicPoints(base.Owner, base.Data.Val1, false);
	}
}

public class EarlyRetirement : ChoiceSpell
{
	protected override bool OwnSide
	{
		get { return true; }
	}

	protected override bool Works
	{
		get { return base.Works && (base.Owner == PlayerType.User || CanSpend(base.Data.Val1, true)); }
	}

	protected override int WorthOf(CreatureScript creature)
	{
		CardScript.ResetMods();
		ExpectDestroyed(creature);
		return Score(base.Data.Val1);
	}

	public override bool DoResult(CardScript target)
	{
		Destroy((CreatureScript)target);
		base.GameInstance.AddMagicPoints(base.Owner, base.Data.Val1, false);
		NationTraits.Report((CreatureScript)target, "+" + base.Data.Val1, "magic", null);
		return true;
	}
}

public class BoilingOil : ChoiceSpell
{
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

public class ArrowStorm : WideSpell
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Creatures(Foe); }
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

public class SmallMeteor : ArrowStorm
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Creatures(Foe).Concat(Creatures(base.Owner)); }
	}
}

public class KingsSurgeon : ChoiceSpell
{
	protected override bool OwnSide
	{
		get { return true; }
	}

	protected override bool Fits(CreatureScript creature)
	{
		return creature.Damage > 0;
	}

	protected override void ExpectFor(CreatureScript creature)
	{
		Expect(creature, 0, Math.Min(creature.Damage, base.Data.Val1));
	}

	public override bool DoResult(CardScript target)
	{
		((CreatureScript)target).Heal(base.Data.Val1);
		return true;
	}
}

public class SackOfBees : ChoiceSpell
{
	protected override bool Fits(CreatureScript creature)
	{
		return !creature.CantAttack;
	}

	protected override int WorthOf(CreatureScript creature)
	{
		return ScoreIf(() => creature.CantAttack = true, () => creature.CantAttack = false);
	}

	public override bool DoResult(CardScript target)
	{
		target.CantAttack = true;
		NationTraits.Report((CreatureScript)target, base.Data.Form.Name, string.Empty, null);
		GearTag.Watch((CreatureScript)target);
		return true;
	}
}

// The numbers over the creature change places. Its wounds stay, but this can't kill it.
public class BorrowedArmor : ChoiceSpell
{
	protected override bool OwnSide
	{
		get { return true; }
	}

	protected override bool Fits(CreatureScript creature)
	{
		return creature.ATK > 0 && creature.ATK != creature.DEF && creature.ATKFactor > 0f && creature.DEFFactor > 0f;
	}

	private static void Swap(CreatureScript creature)
	{
		int attack = creature.ATK, defense = creature.DEF;
		creature.ATKMod += (int)Math.Round((defense - attack) / creature.ATKFactor);
		creature.DEFMod += (int)Math.Round((attack - defense) / creature.DEFFactor);
		creature.Damage = Math.Max(0, Math.Min(creature.Damage, creature.DEF - 1));
	}

	protected override int WorthOf(CreatureScript creature)
	{
		int attack = creature.ATKMod, defense = creature.DEFMod, damage = creature.Damage;
		return ScoreIf(() => Swap(creature), () => { creature.ATKMod = attack; creature.DEFMod = defense; creature.Damage = damage; });
	}

	public override bool DoResult(CardScript target)
	{
		Swap((CreatureScript)target);
		return true;
	}
}

public class ChangeOfPlans : TableSpell
{
	// At least one other card to swap or draw.
	protected override bool Works
	{
		get { return OtherCards + base.GameInstance.GetDeck(base.Owner).CardCount() > 0; }
	}

	protected override int Worth()
	{
		int drawn = Math.Min(base.Data.Val1, OtherCards + base.GameInstance.GetDeck(base.Owner).CardCount());
		CardScript.ResetMods();
		return Score((drawn - OtherCards) * GameState.CARD_POINT_VALUE);
	}

	protected override void Happen()
	{
		foreach (CardItem card in base.GameInstance.GetHand(base.Owner).ToList())
		{
			base.GameInstance.RemoveCardFromHand(base.Owner, card);
			base.GameInstance.GetDeck(base.Owner).AddCard(card);
		}
		base.GameInstance.Reshuffle(base.Owner);
		for (int i = 0; i < base.Data.Val1; i++)
		{
			base.GameInstance.DrawCard(base.Owner);
		}
	}
}

// Not another Digging Party: two of them could dig each other up forever.
public class DiggingParty : FetchSpell
{
	public override bool CardFilter(CardItem item)
	{
		return item.Form.Type == CardType.Building || (item.Form.Type == CardType.Spell && item.Form.Gear == Gear.None && item.Form.Steed == Steed.None && item.Form.ScriptName != base.Data.Form.ScriptName);
	}
}

public class BatteringRam : OwnSpell
{
	private IEnumerable<BuildingScript> Targets
	{
		get { return base.GameInstance.GetLanes(Foe).Where(lane => lane.HasBuilding()).Select(lane => lane.GetBuilding()); }
	}

	protected override bool Works
	{
		get { return Targets.Any(); }
	}

	private int WorthOf(BuildingScript building)
	{
		Lane lane = building.CurrentLane;
		var own = building as LaneBuilding;
		return ScoreIf(() => lane.Scripts[(int)CardType.Building] = null, () => lane.Scripts[(int)CardType.Building] = building, (own == null) ? 0 : own.Promise);
	}

	protected override int Worth()
	{
		return Targets.ToList().Max(building => WorthOf(building));
	}

	public override bool SelectionFilter(Lane candidate)
	{
		return candidate.HasBuilding();
	}

	private void Ram(BuildingScript building)
	{
		TargetList.Add(building);
		DoEffect();
	}

	public override void OnTargetSelected(Lane target)
	{
		EndTargetSelection();
		Ram(target.GetBuilding());
	}

	public override void Cast()
	{
		if (base.Owner == PlayerType.User)
		{
			StartTargetSelection(Foe, SelectionType.Building, KFFLocalization.Get("!!PICK_A_BUILDING"));
			return;
		}
		Ram(Targets.ToList().OrderByDescending(building => WorthOf(building)).First());
	}

	public override bool DoResult(CardScript target)
	{
		base.GameInstance.RemoveCardFromPlay(target.Owner, target.CurrentLane.Index, CardType.Building);
		base.GameInstance.DiscardCard(target.Owner, target.Data);
		if (!CWFloopActionManager.Instant)
		{
			VOManager.Instance.PlayEvent(target.Owner, VOEvent.BuildingDestroyed);
		}
		return true;
	}
}

public class WarDrums : WideSpell
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Creatures(base.Owner); }
	}

	protected override int Worth()
	{
		return ScoreThisTurn(Targets, base.Data.Val1);
	}

	public override bool DoResult(CardScript target)
	{
		NationTraits.GainThisTurn((CreatureScript)target, base.Data.Val1);
		return true;
	}
}

// It ends with the opponent's turn: GameState.ResetCasting.
public class CutTheBridge : TableSpell
{
	private const int CREATURE_KEPT_OUT = 4;

	protected override PlayerType Shown
	{
		get { return Foe; }
	}

	protected override bool Works
	{
		get { return base.GameInstance.IsCastingEnabled(Foe, CardType.Creature); }
	}

	protected override int Worth()
	{
		int waiting = base.GameInstance.GetHand(Foe).Count(card => card.Form.Type == CardType.Creature);
		CardScript.ResetMods();
		return Score(Math.Min(waiting, EmptyLanes(Foe).Count) * CREATURE_KEPT_OUT);
	}

	protected override void Happen()
	{
		base.GameInstance.EnableCasting(Foe, CardType.Creature, false);
	}
}

public class DoubleRations : WideSpell
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Spent; }
	}

	protected override int Worth()
	{
		int gain = FloopGains(Spent, base.GameInstance.GetMagicPoints(base.Owner) - Cost);
		return Score(gain);
	}

	public override bool DoResult(CardScript target)
	{
		target.Flooped = false;
		NationTraits.Report((CreatureScript)target, "Ready again", string.Empty, null);
		return true;
	}
}

public class KingsAssassin : ChoiceSpell
{
	protected override void ExpectFor(CreatureScript creature)
	{
		ExpectDestroyed(creature);
	}

	public override bool DoResult(CardScript target)
	{
		Destroy((CreatureScript)target);
		return true;
	}
}
