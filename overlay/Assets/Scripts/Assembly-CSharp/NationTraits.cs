using System;
using System.Collections.Generic;
using UnityEngine;

// One always-on trait per nation, plus the bonus for fighting a nation you are strong against.
// The strong-against table is data: StreamingAssets/Blueprints/db_RPS.json.
public static class NationTraits
{
	private const float AMBUSH_BONUS = 0.5f;
	private const float RAGE_BONUS = 0.5f;
	private const float RAGE_HEALTH = 0.5f;
	private const int CARAVAN_SIZE = 2;
	private const int CARAVAN_MAGIC = 1;
	private const int BOMB_DAMAGE = 1;

	private const string ATTACK_UP = "FX_Battle_AttackUp";
	private const string DEFENSE_UP = "FX_Battle_DefenseUp";
	private const string HEALTH_UP = "FX_Battle_HealthUp";
	private const string POINT_UP = "FX_Battle_PointUp";

	private class Trait
	{
		public string Name;
		public string Rule;

		public Trait(string name, string rule)
		{
			Name = name;
			Rule = rule;
		}
	}

	private static readonly Dictionary<Faction, Trait> Traits = new Dictionary<Faction, Trait>
	{
		{ Faction.Plains, new Trait("Shield Wall", "-1 damage per Iron neighbor") },
		{ Faction.Emerald, new Trait("Ambush", "first attack +50%") },
		{ Faction.Sand, new Trait("Caravan", "2 in play give +1 magic") },
		{ Faction.Swamp, new Trait("Undying", "survives first death") },
		{ Faction.Frostfang, new Trait("Blood Rage", "+50% below half health") },
		{ Faction.Sapphire, new Trait("Plunder", "kills draw a card") },
		{ Faction.Corn, new Trait("Discipline", "floop costs 1 less") },
		{ Faction.Cotton, new Trait("Bombing Run", "fights hit hero for 1") }
	};

	// Raised whenever a trait or matchup changes something. Used by the battle test.
	public static event Action<string> Triggered;

	private static void Report(CreatureScript creature, string what, string detail, string particle)
	{
		if (Triggered != null)
		{
			Triggered(what);
		}
		NationTraitEffect.Show(creature, (what + " " + detail).Trim(), particle);
	}

	// "Undying: survives first death.", or empty for cards of no nation.
	public static string Describe(Faction nation)
	{
		Trait trait;
		return Traits.TryGetValue(nation, out trait) ? trait.Name + ": " + trait.Rule + "." : string.Empty;
	}

	public static string DescribeStrengths(LandscapeType nation)
	{
		List<string> names = new List<string>();
		foreach (LandscapeType other in NationExtensions.Nations)
		{
			if (RPSMatrix.Instance.Factors[(int)nation, (int)other] > 0f)
			{
				names.Add(other.NationName());
			}
		}
		return "Beats " + string.Join(" and ", names.ToArray()) + ".";
	}

	// Called when creature cards load: puts the trait on the card, and applies Discipline's cheaper floop
	// here so every screen shows the real cost.
	public static void ApplyToCard(CardForm card)
	{
		if (card.Faction == Faction.Corn && card.FloopCost > 1)
		{
			card.FloopCost--;
			card.CostDescription = KFFLocalization.Get("!!CARD_FLOOPCOST").Replace("<cost>", card.FloopCost.ToString());
		}
		string trait = Describe(card.Faction);
		if (trait.Length > 0)
		{
			card.RawDescription += "\n" + trait;
		}
	}

	private static bool Is(CreatureScript creature, Faction nation)
	{
		return creature != null && creature.Data.Form.Faction == nation;
	}

	private static int Bonus(int attack, float share)
	{
		return Math.Max(1, Mathf.FloorToInt(attack * share + 0.5f));   // halves round up
	}

	// Damage for one combat attack before the defender's own reductions. target is null when it hits the hero.
	public static int AttackDamage(CreatureScript attacker, CreatureScript target)
	{
		int attack = attacker.ATK;
		if (attack <= 0)
		{
			return 0;
		}
		int damage = attack;
		if (Is(attacker, Faction.Emerald) && !attacker.HasAttacked)
		{
			damage += Bonus(attack, AMBUSH_BONUS);
			Report(attacker, "Ambush", "+" + Bonus(attack, AMBUSH_BONUS), ATTACK_UP);
		}
		if (Is(attacker, Faction.Frostfang) && attacker.GetHealthPct() < RAGE_HEALTH)
		{
			damage += Bonus(attack, RAGE_BONUS);
			Report(attacker, "Blood Rage", "+" + Bonus(attack, RAGE_BONUS), ATTACK_UP);
		}
		if (target != null)
		{
			float matchup = RPSMatrix.Instance.Factors[(int)attacker.Data.Form.Faction, (int)target.Data.Form.Faction];
			if (matchup > 0f)
			{
				damage += Bonus(attack, matchup);
				Report(attacker, "Strong", "+" + Bonus(attack, matchup), null);
			}
		}
		attacker.HasAttacked = true;
		return damage;
	}

	// Shield Wall. An attack that would do something always does at least 1.
	public static int ReduceDamage(CreatureScript defender, int amount)
	{
		if (amount <= 1 || !Is(defender, Faction.Plains) || defender.CurrentLane == null)
		{
			return amount;
		}
		int allies = 0;
		foreach (Lane lane in defender.CurrentLane.AdjacentLanes)
		{
			if (lane != null && Is(lane.GetCreature(), Faction.Plains))
			{
				allies++;
			}
		}
		if (allies == 0)
		{
			return amount;
		}
		int reduced = Math.Max(1, amount - allies);
		Report(defender, "Shield Wall", "-" + (amount - reduced), DEFENSE_UP);
		return reduced;
	}

	// Undying: once per time it is played, a creature that should die is left on 1 health.
	public static void TryUndying(CreatureScript creature)
	{
		if (creature.Health > 0 || creature.UndyingUsed || !Is(creature, Faction.Swamp))
		{
			return;
		}
		creature.UndyingUsed = true;
		creature.Damage = creature.DEF - 1;
		Report(creature, "Undying", string.Empty, HEALTH_UP);
	}

	// After a creature has fought another creature.
	public static void AfterFight(GameState game, CreatureScript attacker, CreatureScript target)
	{
		if (Is(attacker, Faction.Sapphire) && target.Health <= 0)
		{
			game.DrawCard(attacker.Owner);
			Report(attacker, "Plunder", "+1 card", POINT_UP);
		}
		if (Is(attacker, Faction.Cotton) && attacker.ATK > 0)
		{
			game.DealDamage(!attacker.Owner, BOMB_DAMAGE);
			Report(attacker, "Bombing Run", "-" + BOMB_DAMAGE, null);
		}
	}

	// Caravan.
	public static void StartTurn(GameState game, PlayerType player)
	{
		if (game.CreatureFactionCount(player, Faction.Sand) >= CARAVAN_SIZE)
		{
			game.AddMagicPoints(player, CARAVAN_MAGIC, false);
			foreach (Lane lane in game.GetLanes(player))
			{
				if (Is(lane.GetCreature(), Faction.Sand))
				{
					Report(lane.GetCreature(), "Caravan", "+" + CARAVAN_MAGIC + " magic", POINT_UP);
					break;
				}
			}
		}
	}
}
