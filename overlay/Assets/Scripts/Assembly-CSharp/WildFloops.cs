using System;
using System.Collections.Generic;
using System.Linq;

// Emerald Collective: striking first, again.

// Fern Stalker: hides, so its next attack is an Ambush.
public class AmbushAgain : Stance
{
	protected override bool Taken
	{
		get { return !base.HasAttacked; }
		set { base.HasAttacked = !value; }
	}

	protected override string Label
	{
		get { return "Hidden"; }
	}
}

// Mother of the Wood: her whole nation hides.
public class AmbushAll : NationFloop
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Kin.Where(creature => creature.HasAttacked); }
	}

	public override int EvaluateAbility()
	{
		List<CreatureScript> seen = Targets.ToList();
		CardScript.ResetMods();
		seen.ForEach(creature => creature.HasAttacked = false);
		int score = Score();
		seen.ForEach(creature => creature.HasAttacked = true);
		return score;
	}

	public override bool DoResult(CardScript target)
	{
		((CreatureScript)target).HasAttacked = false;
		NationTraits.Report((CreatureScript)target, "Hidden", string.Empty, null);
		return true;
	}
}

// Vine Assassin: destroys anyone who is weak enough. Riders still get up.
public class Assassinate : ChoiceFloop
{
	protected override bool Fits(CreatureScript creature)
	{
		return creature.Health <= base.Data.Val1;
	}

	protected override void ExpectFrom(CreatureScript creature)
	{
		ExpectDamage(creature, creature.Health);
	}

	public override bool DoResult(CardScript target)
	{
		CreatureScript victim = (CreatureScript)target;
		victim.Damage = victim.DEF;
		NationTraits.TrySurvive(victim);
		return true;
	}
}

// Frostfang Clans: wounds are what they fight with.

// Oath Keeper: a cut for everyone on its side, and Attack in return. The cut also starts Blood Rage.
public class BloodOath : NationFloop
{
	private const int CUT = 1;

	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Creatures(base.Owner); }
	}

	public override void PopulateLaneMods()
	{
		foreach (CreatureScript target in Targets)
		{
			Expect(target, base.Data.Val1, -CUT);
		}
	}

	public override bool DoResult(CardScript target)
	{
		((CreatureScript)target).TakeDamage(this, CUT);
		((CreatureScript)target).ATKMod += base.Data.Val1;
		return true;
	}
}

// Storm Jarl: Attack for everyone on its side who is damaged.
public class ATKBonusDamaged : NationFloop
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return Creatures(base.Owner).Where(creature => creature.Damage > 0); }
	}

	public override void PopulateLaneMods()
	{
		foreach (CreatureScript target in Targets)
		{
			Expect(target, base.Data.Val1, 0);
		}
	}

	public override bool DoResult(CardScript target)
	{
		((CreatureScript)target).ATKMod += base.Data.Val1;
		return true;
	}
}

// Sapphire Armada: other people's things.

// Deck Swabber: one card from the hand for new ones.
public class Barter : NationFloop
{
	private const int MAX_HAND = 7;

	private int Drawn
	{
		get { return Math.Min(base.Data.Val1, Math.Min(base.GameInstance.GetDeck(base.Owner).CardCount(), MAX_HAND + 1 - base.GameInstance.GetCardsInHand(base.Owner))); }
	}

	protected override IEnumerable<CreatureScript> Targets
	{
		get { return OnlyIf(base.GameInstance.GetCardsInHand(base.Owner) > 0 && Drawn > 0); }
	}

	public override int EvaluateAbility()
	{
		CardScript.ResetMods();
		return Score() + (Drawn - 1) * GameState.CARD_POINT_VALUE;
	}

	public static void DiscardRandom(GameState game, PlayerType player)
	{
		List<CardItem> hand = game.GetHand(player);
		if (hand.Count > 0)
		{
			CardItem card = hand[UnityEngine.Random.Range(0, hand.Count)];
			game.RemoveCardFromHand(player, card);
			game.DiscardCard(player, card);
		}
	}

	public override bool DoResult(CardScript target)
	{
		DiscardRandom(base.GameInstance, base.Owner);
		for (int i = 0; i < base.Data.Val1; i++)
		{
			base.GameInstance.DrawCard(base.Owner);
		}
		return true;
	}
}

// Boarding Officer: Attack changes hands.
public class StealATK : NationFloop
{
	private int Loot
	{
		get { return (base.Enemy == null) ? 0 : Math.Min(base.Enemy.ATK, base.Data.Val1); }
	}

	protected override IEnumerable<CreatureScript> Targets
	{
		get { return (Loot > 0) ? new[] { base.Enemy } : new CreatureScript[0]; }
	}

	public override void PopulateLaneMods()
	{
		Expect(base.Enemy, -Loot, 0);
		Expect(this, Loot, 0);
	}

	public override bool DoResult(CardScript target)
	{
		int loot = Loot;
		((CreatureScript)target).ATKMod -= loot;
		base.ATKMod += loot;
		NationTraits.Report(this, "Stolen", "+" + loot, "FX_Battle_AttackUp");
		return true;
	}
}

// Press Gang Captain: the opponent loses a card, its owner draws one.
public class RaidHand : NationFloop
{
	protected override IEnumerable<CreatureScript> Targets
	{
		get { return OnlyIf(base.GameInstance.GetCardsInHand(!base.Owner) > 0); }
	}

	public override int EvaluateAbility()
	{
		CardScript.ResetMods();
		bool draws = base.GameInstance.GetCardsInHand(base.Owner) < 7 && base.GameInstance.GetDeck(base.Owner).CardCount() > 0;
		return Score() + (draws ? 2 : 1) * GameState.CARD_POINT_VALUE;
	}

	public override bool DoResult(CardScript target)
	{
		Barter.DiscardRandom(base.GameInstance, !base.Owner);
		base.GameInstance.DrawCard(base.Owner);
		return true;
	}
}
