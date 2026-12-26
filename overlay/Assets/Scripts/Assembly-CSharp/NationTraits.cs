using System;
using System.Collections.Generic;
using UnityEngine;

// One always-on trait per nation, plus the bonus for fighting a nation you are strong against.
// The strong-against table is data: StreamingAssets/Blueprints/db_RPS.json.
public static class NationTraits
{
	private const float AMBUSH_BONUS = 0.33f;
	private const float RAGE_BONUS = 0.5f;
	private const float RAGE_HEALTH = 1f;       // below this share of its health
	public const int CARAVAN_SIZE = 2;
	private const int CARAVAN_MAGIC = 1;
	private const int BOMB_DAMAGE = 2;
	private const int WALL_BLOCK = 1;     // per neighbor
	private const int WALL_ATTACK = 2;    // per neighbor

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
		{ Faction.Plains, new Trait("Shield Wall", "+2 Attack and takes 1 less Damage for each adjacent Iron creature.") },
		{ Faction.Emerald, new Trait("Ambush", "Deals 33% more Damage on its first attack.") },
		{ Faction.Sand, new Trait("Caravan", "Gain 1 extra Magic Point each turn while you have at least 2 Ivory creatures.") },
		{ Faction.Swamp, new Trait("Undying", "Your first Pale creature destroyed each battle survives with 1 Defense.") },
		{ Faction.Frostfang, new Trait("Blood Rage", "+50% Attack while damaged.") },
		{ Faction.Sapphire, new Trait("Plunder", "Draw 1 card when it destroys a creature.") },
		{ Faction.Corn, new Trait("Discipline", "Floop costs 1 less Magic Point.") },
		{ Faction.Cotton, new Trait("Bombing Run", "When it attacks a creature, deal 2 Damage to the opposing Hero.") }
	};

	// Traits switched off by the balance simulator, to see how much each one is worth.
	public static readonly HashSet<Faction> Off = new HashSet<Faction>();

	public static bool Has(Faction nation, Faction trait)
	{
		return nation == trait && !Off.Contains(trait);
	}

	// Raised whenever a trait or matchup changes something. Used by the battle test.
	public static event Action<string> Triggered;

	public static void Report(CreatureScript creature, string what, string detail, string particle)
	{
		if (Triggered != null)
		{
			Triggered(what);
		}
		NationTraitEffect.Show(creature, (what + " " + detail).Trim(), particle);
	}

	// Both empty for cards of no nation.
	public static string Name(Faction nation)
	{
		return Traits.ContainsKey(nation) ? Traits[nation].Name : string.Empty;
	}

	public static string Rule(Faction nation)
	{
		return Traits.ContainsKey(nation) ? Traits[nation].Rule : string.Empty;
	}

	// "Undying: Your first..."
	public static string Describe(Faction nation)
	{
		Trait trait;
		return Traits.TryGetValue(nation, out trait) ? trait.Name + ": " + trait.Rule : string.Empty;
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
		return "Strong against " + string.Join(" and ", names.ToArray()) + ".";
	}

	// Called when creature cards load: puts its keywords on the card, and applies Discipline's cheaper floop
	// here so every screen shows the real cost.
	public static void ApplyToCard(CardForm card)
	{
		if (card.Faction == Faction.Corn && card.FloopCost > 1)
		{
			disciplined.Add(card.ID);
			SetFloopCost(card, card.FloopCost - 1);
		}
		string keywords = CardText.Keywords(card);
		if (keywords.Length > 0)
		{
			card.RawDescription += "\n" + keywords;
		}
	}

	private static readonly HashSet<string> disciplined = new HashSet<string>();

	private static void SetFloopCost(CardForm card, int cost)
	{
		card.FloopCost = cost;
		card.CostDescription = KFFLocalization.Get("!!CARD_FLOOPCOST").Replace("<cost>", cost.ToString());
	}

	// Gives a copy of a creature's card the Floop of another creature. Keywords and Discipline stay its own.
	public static void BorrowFloop(CardForm card, CardForm from)
	{
		string mine = CardText.Keywords(card), theirs = CardText.Keywords(from), text = from.RawDescription;
		if (theirs.Length > 0 && text.EndsWith("\n" + theirs))
		{
			text = text.Substring(0, text.Length - theirs.Length - 1);
		}
		card.RawDescription = text + ((mine.Length > 0) ? "\n" + mine : string.Empty);
		card.ScriptName = from.ScriptName;
		card.ScriptVizName = from.ScriptVizName;
		card.AbilityType = from.AbilityType;
		card.BaseVal1 = from.BaseVal1;
		card.BaseVal2 = from.BaseVal2;
		int cost = from.FloopCost + (disciplined.Contains(from.ID) ? 1 : 0);
		SetFloopCost(card, (card.Faction == Faction.Corn && cost > 1) ? cost - 1 : cost);
	}

	private static bool Is(CreatureScript creature, Faction nation)
	{
		return creature != null && Has(creature.Data.Form.Faction, nation);
	}

	private static int Bonus(int attack, float share)
	{
		return Math.Max(1, Mathf.FloorToInt(attack * share + 0.5f));   // halves round up
	}

	// The rules themselves, shared by combat and by the AI's forecast. 0 when the trait doesn't apply.
	public static int AmbushBonus(Faction nation, int attack, bool hasAttacked)
	{
		return (Has(nation, Faction.Emerald) && !hasAttacked && attack > 0) ? Bonus(attack, AMBUSH_BONUS) : 0;
	}

	public static int RageBonus(Faction nation, int attack, float health)
	{
		return (Has(nation, Faction.Frostfang) && health < RAGE_HEALTH && attack > 0) ? Bonus(attack, RAGE_BONUS) : 0;
	}

	public static int MatchupBonus(Faction nation, int attack, Faction? target)
	{
		float matchup = target.HasValue ? RPSMatrix.Instance.Factors[(int)nation, (int)target.Value] : 0f;
		return (matchup > 0f && attack > 0) ? Bonus(attack, matchup) : 0;
	}

	public static int Bombs(bool doubled)
	{
		return doubled ? BOMB_DAMAGE * 2 : BOMB_DAMAGE;
	}

	public static int WallAttack(int attack, int allies)
	{
		return (attack > 0) ? allies * WALL_ATTACK : 0;
	}

	// An attack that would do something always does at least 1.
	public static int WallDamage(int amount, int allies)
	{
		return (amount <= 1) ? amount : Math.Max(1, amount - allies * WALL_BLOCK);
	}

	// Damage for one combat attack before the defender's own reductions. target is null when it hits the hero.
	public static int AttackDamage(CreatureScript attacker, CreatureScript target)
	{
		int attack = attacker.ATK;
		if (attack <= 0)
		{
			return 0;
		}
		Faction nation = attacker.Data.Form.Faction;
		int ambush = AmbushBonus(nation, attack, attacker.HasAttacked && !Buildings.AlwaysAmbush(attacker.CurrentLane));
		if (ambush > 0)
		{
			Report(attacker, "Ambush", "+" + ambush, ATTACK_UP);
		}
		int rage = RageBonus(nation, attack, attacker.GetHealthPct());
		if (rage > 0)
		{
			Report(attacker, "Blood Rage", "+" + rage, ATTACK_UP);
		}
		int wall = WallAttack(attack, WallAllies(attacker));
		if (wall > 0)
		{
			Report(attacker, "Shield Wall", "+" + wall, ATTACK_UP);
		}
		int strong = (target == null) ? 0 : MatchupBonus(nation, attack, target.Data.Form.Faction);
		if (strong > 0)
		{
			Report(attacker, "Strong", "+" + strong, null);
		}
		int rally = Gears.Rally(attacker);
		if (rally > 0)
		{
			Report(attacker, "War Banner", "+" + rally, ATTACK_UP);
		}
		attacker.HasAttacked = true;
		int damage = attack + wall + ambush + rage + strong + rally;
		if (Buildings.IsArena(attacker.CurrentLane))
		{
			Report(attacker, "Colosseum", "x2", ATTACK_UP);
			damage = Buildings.Arena(damage);
		}
		if (ambush > 0 && Artifacts.DoublesAmbush((int)attacker.Owner))
		{
			Artifacts.Ambushed((int)attacker.Owner);
			Report(attacker, "Muddy Boots", "x2", null);
			damage *= 2;
		}
		return damage;
	}

	// Iron neighbors of an Iron creature. One in a Gatehouse counts twice, and after a Banner Knight's Floop everyone does.
	public static int WallAllies(CreatureScript creature)
	{
		int allies = 0;
		if (Is(creature, Faction.Plains) && creature.CurrentLane != null)
		{
			foreach (Lane lane in creature.CurrentLane.AdjacentLanes)
			{
				if (lane != null && Is(lane.GetCreature(), Faction.Plains))
				{
					allies += Buildings.WallWeight(lane) + Artifacts.ExtraWall((int)creature.Owner, lane.GetCreature());
				}
			}
		}
		return creature.GameInstance.DoubleWall[(int)creature.Owner] ? allies * 2 : allies;
	}

	// Smoke Flier, Ankylosaur, Form Up, Mead Hall, then Shield Wall.
	public static int ReduceDamage(CreatureScript defender, int amount)
	{
		if (defender.Evading && Formation.Evade(amount) < amount)
		{
			Report(defender, "Evade", "-" + (amount - Formation.Evade(amount)), DEFENSE_UP);
			amount = Formation.Evade(amount);
		}
		if (Mounts.Rides(defender, Steed.Ankylosaur) && Mounts.Hide(amount) < amount)
		{
			Report(defender, "Thick hide", "-" + (amount - Mounts.Hide(amount)), DEFENSE_UP);
			amount = Mounts.Hide(amount);
		}
		if (defender.GameInstance.FormedUp[(int)defender.Owner] && Formation.Cover(amount) < amount)
		{
			Report(defender, "Form Up", "-" + (amount - Formation.Cover(amount)), DEFENSE_UP);
			amount = Formation.Cover(amount);
		}
		int cover = (defender.Damage > 0) ? Buildings.MeadCover(defender.CurrentLane) : 0;
		if (Buildings.Mead(amount, cover) < amount)
		{
			Report(defender, "Mead Hall", "-" + (amount - Buildings.Mead(amount, cover)), DEFENSE_UP);
			amount = Buildings.Mead(amount, cover);
		}
		if (amount <= 1)
		{
			return amount;
		}
		int allies = WallAllies(defender);
		if (allies == 0)
		{
			return amount;
		}
		int reduced = WallDamage(amount, allies);
		Report(defender, "Shield Wall", "-" + (amount - reduced), DEFENSE_UP);
		return reduced;
	}

	public static bool UndyingReady(CreatureScript creature)
	{
		return Is(creature, Faction.Swamp) && creature.Data.Form.Mount == Mount.None && !creature.GameInstance.UndyingUsed[(int)creature.Owner];
	}

	public static bool SurvivesDeath(CreatureScript creature)
	{
		return Mounts.Ready(creature) || UndyingReady(creature);
	}

	// Call whenever a creature may have run out of health.
	// Undying: the first creature of a side that should die in a battle is left on 1 health.
	public static void TrySurvive(CreatureScript creature)
	{
		if (creature.Health > 0 || Mounts.TryFall(creature) || !UndyingReady(creature))
		{
			return;
		}
		if (!Artifacts.SparesUndying((int)creature.Owner))
		{
			creature.GameInstance.UndyingUsed[(int)creature.Owner] = true;
		}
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
			Artifacts.Plundered(game, attacker.Owner);
		}
		if (Is(attacker, Faction.Cotton) && attacker.ATK > 0)
		{
			int bombs = Bombs(game.DoubleBombs[(int)attacker.Owner]) + Buildings.ExtraBombs(attacker.CurrentLane) + Artifacts.ExtraBombs((int)attacker.Owner);
			game.DealDamage(!attacker.Owner, bombs);
			Report(attacker, "Bombing Run", "-" + bombs, null);
		}
		if (Mounts.Rides(attacker, Steed.Pterosaur) && attacker.ATK > 0)
		{
			game.DealDamage(!attacker.Owner, Mounts.DIVE);
			Report(attacker, "Dive", "-" + Mounts.DIVE, null);
		}
		Gears.AfterFight(attacker, target);
	}

	// Attack that only lasts until the next turn starts (Stampede).
	private static readonly List<KeyValuePair<CreatureScript, int>> borrowed = new List<KeyValuePair<CreatureScript, int>>();

	public static void GainThisTurn(CreatureScript creature, int attack)
	{
		creature.ATKMod += attack;
		borrowed.Add(new KeyValuePair<CreatureScript, int>(creature, attack));
	}

	// Ends what lasted one turn. Then Caravan.
	public static void StartTurn(GameState game, PlayerType player)
	{
		foreach (KeyValuePair<CreatureScript, int> gain in borrowed)
		{
			gain.Key.ATKMod -= gain.Value;
		}
		borrowed.Clear();
		Formation.StartTurn(game, player);
		if (!Off.Contains(Faction.Sand) && game.CreatureFactionCount(player, Faction.Sand) >= CARAVAN_SIZE)
		{
			int magic = CARAVAN_MAGIC + Buildings.CaravanBonus(game, player);
			game.AddMagicPoints(player, magic, false);
			foreach (Lane lane in game.GetLanes(player))
			{
				if (Is(lane.GetCreature(), Faction.Sand))
				{
					Report(lane.GetCreature(), "Caravan", "+" + magic + " magic", POINT_UP);
					break;
				}
			}
		}
	}
}
