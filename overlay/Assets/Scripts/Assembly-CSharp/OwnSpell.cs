using System;
using System.Collections.Generic;
using System.Linq;

// Our own spells. The port asks its card classes two static questions, "can this be played" and "how good is it for the
// AI"; here one class answers them for all of our spells by asking a trial copy of the card: Works and Worth.
// The effects are in AnyArmySpells.cs and NationSpells.cs, the numbers and texts in patches/024-spells.sh.
public abstract class OwnSpell : SpellScript
{
	private static OwnSpell Trial(PlayerType player, CardItem item)
	{
		var spell = (OwnSpell)item.Form.InstanceScript();
		spell.Data = item;
		spell.Owner = player;
		spell.GameInstance = GameState.Instance;
		return spell;
	}

	public new static bool CanPlay(PlayerType player, int lane, CardForm card)
	{
		return CardScript.CanPlay(player, lane, card) && Trial(player, new CardItem(card)).Works;
	}

	public new static int EvaluateLanePlacement(PlayerType player, Lane lane, CardItem item)
	{
		return Trial(player, item).Worth();
	}

	// A spell of a nation needs one lane of that nation's land, anywhere.
	public static bool HasLand(PlayerType player, CardForm card)
	{
		return card.Faction == Faction.Universal || Enumerable.Range(0, GameState.LANE_COUNT).Any(i => GameState.Instance.IsLaneOfLandscapeType(player, i, (LandscapeType)card.Faction));
	}

	// It would do something.
	protected virtual bool Works
	{
		get { return true; }
	}

	// The board's score after it, for the AI.
	protected abstract int Worth();

	protected PlayerType Foe
	{
		get { return !base.Owner; }
	}

	protected int Cost
	{
		get { return base.Data.Form.DetermineCost(base.Owner); }
	}

	// Cards that will be in hand once this one has left it.
	protected int OtherCards
	{
		get { return base.GameInstance.GetHand(base.Owner).Count(card => card != base.Data); }
	}

	protected List<CreatureScript> Creatures(PlayerType side)
	{
		return base.GameInstance.GetLanes(side).Where(lane => lane.HasCreature()).Select(lane => lane.GetCreature()).Where(creature => creature.Health > 0 && !creature.MarkedForDeath).ToList();
	}

	protected List<Lane> EmptyLanes(PlayerType side)
	{
		return base.GameInstance.GetLanes(side).Where(lane => !lane.HasCreature() && !lane.Disabled).ToList();
	}

	protected void DoEffectOn(IEnumerable<CreatureScript> targets)
	{
		foreach (CreatureScript target in targets)
		{
			TargetList.Add(target);
		}
		DoEffect();
	}

	protected static void Hit(CreatureScript creature, CardScript source, int damage)
	{
		creature.TakeDamage(source, damage);
	}

	// Riders get up and the first Pale creature survives, as whenever something is destroyed.
	protected static void Destroy(CreatureScript creature)
	{
		creature.Damage = creature.DEF;
		NationTraits.TrySurvive(creature);
	}

	// ---- what the AI expects: first Expect..., then Score ----

	private const int CERTAIN = 9999;       // more than any wall or hide can hold off

	protected static void Expect(CreatureScript creature, int attack, int defense)
	{
		CardScript.LaneMods[(int)creature.Owner, creature.CurrentLane.Index].ATK += attack;
		CardScript.LaneMods[(int)creature.Owner, creature.CurrentLane.Index].DEF += defense;
	}

	protected static void ExpectDestroyed(CreatureScript creature)
	{
		Expect(creature, 0, -CERTAIN);
	}

	// extra: magic, cards and anything else that is not on the board, in the score's own points.
	protected int Score(int extra = 0)
	{
		CardScript.APMods[(int)base.Owner] = extra - Cost;
		return CardScript.ScoreBoard(base.Owner);
	}

	// The score with something changed for a moment.
	protected int ScoreIf(Action change, Action restore, int extra = 0)
	{
		CardScript.ResetMods();
		change();
		try
		{
			return Score(extra);
		}
		finally
		{
			restore();
		}
	}

	protected int ScoreWithout(CreatureScript creature, int extra)
	{
		Lane lane = creature.CurrentLane;
		return ScoreIf(() => lane.Scripts[(int)CardType.Creature] = null, () => lane.Scripts[(int)CardType.Creature] = creature, extra);
	}

	// Attack that is gone next turn: the forecast counts what is left after the round, so that part comes off again.
	protected int ScoreThisTurn(IEnumerable<CreatureScript> creatures, int attack)
	{
		List<CreatureScript> all = creatures.ToList();
		CardScript.ResetMods();
		all.ForEach(creature => Expect(creature, attack, 0));
		return Score(-all.Count * attack);
	}

	// Magic is lost at the end of the turn, so more of it is only good for something that is too expensive now.
	protected bool CanSpend(int gain, bool cards)
	{
		int magic = base.GameInstance.GetMagicPoints(base.Owner), then = magic - Cost + gain;
		Func<int, bool> newly = price => price > magic && price <= then;
		return Rested.Any(creature => newly(creature.DetermineFloopCost()))
			|| (cards && base.GameInstance.GetHand(base.Owner).Any(card => card.Form.ID != base.Data.Form.ID && newly(card.Form.DetermineCost(base.Owner))));
	}

	// ---- Floops ----

	private List<CreatureScript> Able
	{
		get { return Creatures(base.Owner).Where(creature => !creature.FloopDisabled && !creature.FloopBlocked && creature.CanFloop()).ToList(); }
	}

	// Creatures that have used their Floop and could use it once more.
	protected List<CreatureScript> Spent
	{
		get { return Able.Where(creature => creature.Flooped).ToList(); }
	}

	protected List<CreatureScript> Rested
	{
		get { return Able.Where(creature => !creature.Flooped).ToList(); }
	}

	// What the best of these Floops add to the score with this much magic.
	protected int FloopGains(IEnumerable<CreatureScript> creatures, int magic)
	{
		CardScript.ResetMods();
		long now = CardScript.ScoreBoard(base.Owner);
		long sum = 0;
		foreach (KeyValuePair<long, int> floop in creatures.Select(creature => new KeyValuePair<long, int>(creature.EvaluateAbility() - now, creature.DetermineFloopCost())).Where(floop => floop.Key > 0).OrderByDescending(floop => floop.Key).ToList())
		{
			if (floop.Value <= magic)
			{
				magic -= floop.Value;
				sum += floop.Key;
			}
		}
		CardScript.ResetMods();
		return (int)sum;
	}
}

// A spell on every creature that fits. Who fits: Targets. What happens to each: DoResult.
public abstract class WideSpell : OwnSpell
{
	protected abstract IEnumerable<CreatureScript> Targets { get; }

	protected override bool Works
	{
		get { return Targets.Any(); }
	}

	protected override int Worth()
	{
		CardScript.ResetMods();
		foreach (CreatureScript creature in Targets)
		{
			ExpectFor(creature);
		}
		return Score();
	}

	protected virtual void ExpectFor(CreatureScript creature)
	{
	}

	public override void Cast()
	{
		DoEffectOn(Targets.ToList());
	}
}

// A spell on one creature, or on a second one afterwards. The player picks; the AI tries them all.
public abstract class ChoiceSpell : OwnSpell
{
	protected virtual bool OwnSide
	{
		get { return false; }
	}

	protected PlayerType Side
	{
		get { return OwnSide ? base.Owner : Foe; }
	}

	protected virtual bool Fits(CreatureScript creature)
	{
		return true;
	}

	protected virtual int WorthOf(CreatureScript creature)
	{
		CardScript.ResetMods();
		ExpectFor(creature);
		return Score();
	}

	protected virtual void ExpectFor(CreatureScript creature)
	{
	}

	private IEnumerable<CreatureScript> Choices
	{
		get { return Creatures(Side).Where(Fits); }
	}

	protected override bool Works
	{
		get { return Choices.Any(); }
	}

	protected override int Worth()
	{
		return Choices.Max(creature => WorthOf(creature));
	}

	public override bool SelectionFilter(Lane candidate)
	{
		return candidate.HasCreature() && Choices.Contains(candidate.GetCreature());
	}

	public override void OnTargetSelected(Lane target)
	{
		EndTargetSelection();
		DoEffectOn(new[] { target.GetCreature() });
	}

	public override void Cast()
	{
		if (base.Owner == PlayerType.User)
		{
			StartTargetSelection(Side, SelectionType.Creature, KFFLocalization.Get(OwnSide ? "!!PICK_A_CREATURE" : "!!TAP_CREATURE_TO_ATTACK"));
			return;
		}
		DoEffectOn(new[] { Choices.OrderByDescending(creature => WorthOf(creature)).First() });
	}
}

// One of your creatures goes to an empty lane: first who, then where. The second question is skipped when there is one answer.
public abstract class MoveSpell : OwnSpell
{
	private CreatureScript mover;
	private Lane goal;

	protected abstract IEnumerable<Lane> Room(CreatureScript creature);

	protected virtual int Boost
	{
		get { return 0; }
	}

	private IEnumerable<CreatureScript> Movers
	{
		get { return Creatures(base.Owner).Where(creature => Room(creature).Any()); }
	}

	protected override bool Works
	{
		get { return Movers.Any(); }
	}

	private int WorthOf(CreatureScript creature, Lane to)
	{
		Lane from = creature.CurrentLane;
		int mod = creature.ATKMod;
		return ScoreIf(() => { Formation.Place(creature, to); Expect(creature, Boost, 0); }, () => { Formation.Place(creature, from); creature.ATKMod = mod; }, -Boost);
	}

	private IEnumerable<KeyValuePair<CreatureScript, Lane>> Moves
	{
		get { return Movers.SelectMany(creature => Room(creature).Select(lane => new KeyValuePair<CreatureScript, Lane>(creature, lane))).ToList(); }
	}

	protected override int Worth()
	{
		return Moves.Max(move => WorthOf(move.Key, move.Value));
	}

	public override bool SelectionFilter(Lane candidate)
	{
		return (mover == null) ? (candidate.HasCreature() && Movers.Contains(candidate.GetCreature())) : Room(mover).Contains(candidate);
	}

	public override void OnTargetSelected(Lane target)
	{
		EndTargetSelection();
		if (mover != null)
		{
			Go(mover, target);
			return;
		}
		mover = target.GetCreature();
		if (Room(mover).Count() == 1)
		{
			Go(mover, Room(mover).First());
			return;
		}
		StartTargetSelection(base.Owner, SelectionType.Landscape, KFFLocalization.Get("!!PICK_AN_EMPTY_LANE"));
	}

	private void Go(CreatureScript creature, Lane to)
	{
		goal = to;
		DoEffectOn(new[] { creature });
	}

	public override void Cast()
	{
		if (base.Owner == PlayerType.User)
		{
			StartTargetSelection(base.Owner, SelectionType.Creature, KFFLocalization.Get("!!PICK_A_CREATURE"));
			return;
		}
		KeyValuePair<CreatureScript, Lane> best = Moves.OrderByDescending(move => WorthOf(move.Key, move.Value)).First();
		Go(best.Key, best.Value);
	}

	public override bool DoResult(CardScript target)
	{
		var creature = (CreatureScript)target;
		Formation.Move(creature, goal);
		if (Boost > 0)
		{
			NationTraits.GainThisTurn(creature, Boost);
		}
		return true;
	}
}

// Nobody on the board is touched: the hands, the decks, the heroes or the rules change.
public abstract class TableSpell : OwnSpell
{
	// Whose side of the screen the effect is shown on.
	protected virtual PlayerType Shown
	{
		get { return base.Owner; }
	}

	protected abstract void Happen();

	public override void Cast()
	{
		CWFloopActionManager.GetInstance().DoEffect(this, Shown);
	}

	public override bool DoResult(CardScript target)
	{
		Happen();
		return true;
	}

	protected void Take(CardItem card)
	{
		base.GameInstance.PlaceCardInHand(base.Owner, card);
	}
}

// A card comes back from its owner's discard pile. The player picks it; the AI takes the most expensive one.
public abstract class FetchSpell : TableSpell
{
	private IEnumerable<CardItem> Choices
	{
		get { return base.GameInstance.GetDiscardPile(base.Owner).Where(CardFilter); }
	}

	protected override bool Works
	{
		get { return Choices.Any(); }
	}

	protected override int Worth()
	{
		CardScript.ResetMods();
		return Score(GameState.CARD_POINT_VALUE);
	}

	public override void CardSelection(CardItem item)
	{
		Fetch(item);
		CloseDiscardPile();
	}

	private void Fetch(CardItem card)
	{
		base.GameInstance.RemoveCardFromDiscardPile(base.Owner, card);
		Take(card);
	}

	protected override void Happen()
	{
		if (base.Owner == PlayerType.User)
		{
			OpenDiscardPile();
			return;
		}
		Fetch(Choices.OrderByDescending(card => card.Form.Cost).First());
	}
}
