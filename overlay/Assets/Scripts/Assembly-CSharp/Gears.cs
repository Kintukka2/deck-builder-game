using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

// Gear: cards that are attached to one of your creatures. One piece per creature; it stays through the fall
// of a mount and goes back to its owner's hand when the creature leaves play or gets other gear.
// Which card is which gear, its number and its text are data: patches/011-gear.sh.
public enum Gear
{
	None,
	FalconersEye,       // never misses, can't be blocked
	DuelistsLance,      // +value% critical hits
	FeatheredCloak,     // +value% dodge
	VenomFang,          // hits poison for value
	NetLauncher,        // the first creature it hits can't attack next turn
	SpikedBarding,      // attackers take value damage
	VampiricBanner,     // heals value% of the damage dealt
	WarBanner           // neighbors attack for +value
}

public static class Gears
{
	private const float MAX_LUCK = 1f / 3f;     // no gear takes crits or blocks beyond this share of the ring
	private const int CRIT_DAMAGE = 2;

	private const string UP = "FX_Battle_AttackUp";
	private const string DOWN = "FX_Battle_AttackDown";
	private const string HEAL = "FX_Battle_HealthUp";
	private const string STUN = "FX_Battle_FallAsleep";

	private static bool Has(CreatureScript creature, Gear gear)
	{
		return creature != null && creature.Gear == gear;
	}

	private static float Share(CreatureScript creature)
	{
		return creature.GearCard.Val1 / 100f;
	}

	public static string TypeName(CardForm card, string otherwise)
	{
		return (card.Gear != Gear.None) ? "Gear" : ((card.Steed != Steed.None) ? "Mount" : otherwise);
	}

	// For the card shown when you tap a creature in play.
	public static string DescribeBearer(CardItem card)
	{
		for (int side = 0; side < 2; side++)
		{
			for (int i = 0; i < 4; i++)
			{
				CreatureScript creature = GameState.Instance.GetCreature(side, i);
				if (creature != null && creature.Data == card)
				{
					return ((Mounts.RidingName(creature) == null) ? string.Empty : "\nRiding: " + Mounts.RidingName(creature))
						+ ((creature.GearCard == null || IsRiveted(creature)) ? string.Empty : "\nGear: " + creature.GearCard.Form.Name);
				}
			}
		}
		return string.Empty;
	}

	// The mount and gear cards a creature in play has on.
	public static IEnumerable<CardItem> WornBy(CardItem card)
	{
		if (GameState.Instance == null || !GameState.Instance.IsSetUp)
		{
			return new CardItem[0];
		}
		return Enumerable.Range(0, 8).Select(i => GameState.Instance.GetCreature(i / 4, i % 4)).Where(creature => creature != null && creature.Data == card)
			.SelectMany(creature => new[] { creature.SteedCard, IsRiveted(creature) ? null : creature.GearCard }).Where(worn => worn != null).ToList();
	}

	public static void Equip(CreatureScript creature, CardItem gear)
	{
		// Playing a card discards it at once, but this one is now worn.
		creature.GameInstance.RemoveCardFromDiscardPile(creature.Owner, gear);
		Drop(creature);
		creature.GearCard = gear;
		creature.NetUsed = false;
		GearTag.Watch(creature);
		NationTraits.Report(creature, gear.Form.Name, string.Empty, null);
	}

	// Gear from the Forge is part of the creature: it is there when the creature arrives and never becomes a card.
	public static void Arrive(CreatureScript creature)
	{
		if (creature.Data.Riveted != null)
		{
			creature.GearCard = new CardItem(creature.Data.Riveted);
			creature.NetUsed = false;
		}
	}

	public static bool IsRiveted(CreatureScript creature)
	{
		return creature.GearCard != null && creature.GearCard.Form == creature.Data.Riveted && creature.GearCard.Recruit == null;
	}

	public static string DescribeRivet(CardItem card)
	{
		return (card.Riveted == null) ? string.Empty : "\nGear: " + card.Riveted.Name;
	}

	public static void Drop(CreatureScript creature)
	{
		if (creature == null || creature.GearCard == null)
		{
			return;
		}
		CardItem gear = creature.GearCard;
		bool riveted = IsRiveted(creature);
		creature.GearCard = null;
		if (!riveted)
		{
			Return(creature, gear);
		}
	}

	// A card that was on this creature goes back to its owner's hand, or is discarded when that is full.
	public static void Return(CreatureScript creature, CardItem card)
	{
		if (creature.GameInstance.GetCardsInHand(creature.Owner) < GameState.MAX_HAND)
		{
			creature.GameInstance.PlaceCardInHand(creature.Owner, card);
		}
		else
		{
			creature.GameInstance.DiscardCard(creature.Owner, card);
		}
	}

	// ---- luck: the battle ring, and dice wherever there is no ring ----

	public static float CritBonus(CreatureScript attacker)
	{
		return (attacker == null || attacker.GearCard == null) ? 0f : CritBonus(attacker.GearCard.Form);
	}

	public static float CritBonus(CardForm gear)
	{
		return (gear != null && gear.Gear == Gear.DuelistsLance) ? Math.Min(gear.BaseVal1 / 100f, MAX_LUCK) : 0f;
	}

	public static float DodgeBonus(CreatureScript attacker, CreatureScript target)
	{
		return (Has(target, Gear.FeatheredCloak) && !Has(attacker, Gear.FalconersEye)) ? Math.Min(Share(target), MAX_LUCK) : 0f;
	}

	// The two coloured areas when you attack. Crits and dodges take their share out of the hits.
	public static void AdjustAttackRing(CreatureScript attacker, CreatureScript target, ref float hit, ref float crit)
	{
		float extra = Math.Max(0f, Math.Min(crit + CritBonus(attacker), Math.Max(crit, MAX_LUCK)) - crit);
		crit += extra;
		hit = Has(attacker, Gear.FalconersEye) ? 1f - crit : Math.Max(0f, hit - extra - DodgeBonus(attacker, target));
	}

	// The two coloured areas when you defend: block, and block and strike back.
	public static void AdjustDefenseRing(CreatureScript attacker, CreatureScript target, ref float block, ref float counter)
	{
		if (Has(attacker, Gear.FalconersEye))
		{
			block = counter = 0f;
			return;
		}
		block = Math.Min(block + DodgeBonus(attacker, target), Math.Max(block, MAX_LUCK));
	}

	// Auto-battle has no ring, so a cloak rolls dice there.
	public static bool RollDodge(CreatureScript attacker, CreatureScript target)
	{
		if (UnityEngine.Random.value >= DodgeBonus(attacker, target) || attacker.ATK <= 0)
		{
			return false;
		}
		NationTraits.Report(target, "Dodged!", string.Empty, null);
		return true;
	}

	// The enemy never has a ring and auto-battle skips yours, so a lance rolls dice there.
	public static int RollCrit(CreatureScript attacker, int damage)
	{
		if (damage <= 0 || UnityEngine.Random.value >= CritBonus(attacker))
		{
			return damage;
		}
		if (attacker.Owner == PlayerType.User && !PlayerInfoScript.GetInstance().AutoBattleSetting)
		{
			return damage;      // your ring has decided already
		}
		NationTraits.Report(attacker, "Crit!", "x" + CRIT_DAMAGE, UP);
		return damage * CRIT_DAMAGE;
	}

	// ---- what a fight does ----

	// War Banners next to this creature.
	public static int Rally(CreatureScript creature)
	{
		int bonus = 0;
		if (creature.CurrentLane != null)
		{
			foreach (Lane lane in creature.CurrentLane.AdjacentLanes)
			{
				if (lane != null && Has(lane.GetCreature(), Gear.WarBanner))
				{
					bonus += lane.GetCreature().GearCard.Val1;
				}
			}
		}
		return bonus;
	}

	public static int Poison(int already, int added)
	{
		return Math.Max(already, added);
	}

	public static int Heal(int dealt, int percent)
	{
		return (dealt <= 0) ? 0 : Math.Max(1, Mathf.FloorToInt(dealt * percent / 100f + 0.5f));
	}

	public static bool Counterattack(CreatureScript attacker)
	{
		BattlePhaseManager phases = BattlePhaseManager.GetInstance();
		return phases != null && phases.Phase == (attacker.Owner == PlayerType.User ? BattlePhase.P2Battle : BattlePhase.P1Battle);
	}

	// After attacker has hit target. target.DamageLastTurn is what got through.
	public static void AfterFight(CreatureScript attacker, CreatureScript target)
	{
		if (attacker.ATK <= 0)
		{
			return;
		}
		int dealt = target.DamageLastTurn;
		if (Has(attacker, Gear.VenomFang) && dealt > 0 && target.Health > 0)
		{
			target.Poison = Poison(target.Poison, attacker.GearCard.Val1);
			NationTraits.Report(target, "Poisoned", string.Empty, DOWN);
			GearTag.Watch(target);
		}
		// Not when striking back: the target has just had its attack, so the net would be wasted.
		if (Has(attacker, Gear.NetLauncher) && !attacker.NetUsed && target.Health > 0 && !Counterattack(attacker))
		{
			attacker.NetUsed = true;
			target.CantAttack = true;
			NationTraits.Report(target, "Stunned", string.Empty, null);
			ShowStun(attacker, target);
			GearTag.Watch(target);
		}
		if (Has(target, Gear.SpikedBarding))
		{
			attacker.TakeDamage(null, target.GearCard.Val1);
			NationTraits.Report(attacker, "Spiked Barding", "-" + attacker.DamageLastTurn, DOWN);
		}
		Drain(attacker, dealt);
	}

	// Vampiric Banner, after hitting a creature or the hero.
	public static void Drain(CreatureScript attacker, int dealt)
	{
		int before = attacker.Damage;
		if (!Has(attacker, Gear.VampiricBanner) || before == 0 || attacker.Health <= 0 || dealt <= 0)
		{
			return;
		}
		attacker.Heal(Heal(dealt, attacker.GearCard.Val1));
		NationTraits.Report(attacker, "Vampiric Banner", "+" + (before - attacker.Damage), HEAL);
	}

	// The game's own sleeping effect. It goes away when CantAttack is reset, at the end of the owner's turn.
	private static void ShowStun(CreatureScript attacker, CreatureScript target)
	{
		CWFloopActionManager effects = CWFloopActionManager.GetInstance();
		CreatureManagerScript creatures = CreatureManagerScript.GetInstance();
		if (effects == null || creatures == null || CWFloopActionManager.Instant || target.FXList.ContainsKey("BlockAttack"))
		{
			return;
		}
		attacker.TargetScript = target;
		effects.GetSpawnedFXPersist(STUN, creatures.Spawn_Points[(int)target.Owner, target.CurrentLane.Index, 0].gameObject, true, attacker, "BlockAttack");
	}

	// Poison works like Slay the Spire's: lose that much health, then it weakens by one.
	// It bites at the end of the other side's battle, right before the poisoned creature's turn.
	public static bool TickPoison(CreatureScript creature)
	{
		if (creature == null || creature.Poison <= 0 || creature.Health <= 0)
		{
			return false;
		}
		int amount = creature.Poison--;
		creature.Damage += amount;
		NationTraits.Report(creature, "Poison", "-" + amount, DOWN);
		NationTraits.TrySurvive(creature);
		return true;
	}
}
