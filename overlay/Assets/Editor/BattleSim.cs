using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

// Plays whole battles in a few milliseconds with the game's real cards, rules and AI, but no animation.
// BattleBot starts it inside a loaded battle; run it through tools/balance.sh.
//
// The port's AI can only play the enemy's seat, so both sides take their turns there: after every turn
// the whole board swaps seats. Hero abilities are off and both heroes have the same health, so only the
// decks differ. A side that runs out of cards reshuffles its discard pile, as quest enemies do.
public static class BattleSim
{
	private const int MAX_TURNS = 80;
	private static readonly PlayerType Me = PlayerType.Opponent;     // the seat whose turn it is
	private static readonly PlayerType Foe = PlayerType.User;
	private static readonly FieldInfo[] Fields = typeof(GameState).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

	public class Tally
	{
		public int Wins, Draws, Games, Turns;
		public float Rate { get { return Games == 0 ? 0f : 100f * (Wins + Draws * 0.5f) / Games; } }
	}

	private static string Env(string key, string fallback)
	{
		string v = Environment.GetEnvironmentVariable(key);
		return string.IsNullOrEmpty(v) ? fallback : v;
	}

	private static readonly SortedDictionary<string, int> traits = new SortedDictionary<string, int>();
	private static readonly Dictionary<string, Tally> cards = new Dictionary<string, Tally>();
	private static readonly SortedDictionary<string, int> failures = new SortedDictionary<string, int>();
	private static int plays, floops, used;
	private static CardForm watched;

	public static string Run()
	{
		int games = int.Parse(Env("SIM_GAMES", "60"));
		int health = int.Parse(Env("SIM_HP", "25"));
		string mode = Env("SIM_MODE", "nations");
		UnityEngine.Random.InitState(int.Parse(Env("SIM_SEED", "1")));
		NationTraits.Triggered += what => { int n; traits.TryGetValue(what, out n); traits[what] = n + 1; };
		CWFloopActionManager.Instant = true;
		string off = Env("SIM_OFF", "");
		bool matchups = Env("SIM_MATCHUPS", "1") != "0";
		foreach (string name in off.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) NationTraits.Off.Add((Faction)Enum.Parse(typeof(Faction), name));
		if (!matchups) Array.Clear(RPSMatrix.Instance.Factors, 0, RPSMatrix.Instance.Factors.Length);
		var watch = System.Diagnostics.Stopwatch.StartNew();
		var sb = new StringBuilder();
		sb.AppendLine("mode " + mode + ", " + games + " games per pairing, hero health " + health + (off.Length == 0 ? "" : ", no trait for " + off) + (matchups ? "" : ", no matchups"));
		if (mode == "run") Expeditions(sb, games);
		else if (mode == "ai") CompareAI(sb, games, health);
		else if (mode == "buildings") Trials(sb, games, health, CardType.Building, form => true);
		else if (mode == "spells") Trials(sb, games, health, CardType.Spell, form => form.Gear == Gear.None && form.Steed == Steed.None);
		else Nations(sb, games, health);
		CWFloopActionManager.Instant = false;
		SetAI("traits");
		sb.AppendLine("\ncards played: " + plays + ", floops: " + floops);
		sb.AppendLine("traits: " + string.Join(", ", traits.Select(t => t.Key + " " + t.Value).ToArray()));
		sb.AppendLine("failed games: " + failures.Values.Sum());
		foreach (var f in failures) sb.AppendLine("  x" + f.Value + " " + f.Key);
		sb.AppendLine("seconds: " + watch.Elapsed.TotalSeconds.ToString("0"));
		return sb.ToString();
	}

	// Every nation against every other: win rate of the row nation.
	private static void Nations(StringBuilder sb, int games, int health)
	{
		LandscapeType[] all = NationExtensions.Nations.ToArray();
		var table = new Tally[all.Length, all.Length];
		for (int a = 0; a < all.Length; a++) for (int b = 0; b < all.Length; b++) table[a, b] = new Tally();
		int turns = 0, played = 0, firstWins = 0;
		for (int a = 0; a < all.Length; a++)
		{
			for (int b = a + 1; b < all.Length; b++)
			{
				for (int i = 0; i < games; i++)
				{
					bool aFirst = i % 2 == 0;
					Deck da = NationDeck(all[a]), db = NationDeck(all[b]);
					var used = new[] { Ids(da), Ids(db) };
					int length;
					int winner = Play(aFirst ? da : db, aFirst ? db : da, health, "traits", "traits", out length);
					if (winner == -2) continue;
					turns += length;
					played++;
					if (winner == 0) firstWins++;
					int result = winner == -1 ? 0 : ((winner == 0) == aFirst ? 1 : -1);
					Add(table[a, b], result);
					Add(table[b, a], -result);
					for (int side = 0; side < 2; side++)
						foreach (string id in used[side])
						{
							if (!cards.ContainsKey(id)) cards[id] = new Tally();
							Add(cards[id], side == 0 ? result : -result);
						}
				}
			}
		}
		sb.AppendLine("average length " + ((float)turns / played).ToString("0.0") + " turns, the side going first wins " + (100f * firstWins / played).ToString("0") + "%\n");
		sb.AppendLine("win % of the row nation".PadRight(24) + string.Join("", all.Select(n => Short(n).PadLeft(10)).ToArray()) + "     TOTAL");
		for (int a = 0; a < all.Length; a++)
		{
			var total = new Tally();
			var line = all[a].NationName().PadRight(24);
			for (int b = 0; b < all.Length; b++)
			{
				if (a == b) { line += "-".PadLeft(10); continue; }
				line += table[a, b].Rate.ToString("0").PadLeft(10);
				total.Wins += table[a, b].Wins; total.Draws += table[a, b].Draws; total.Games += table[a, b].Games;
			}
			sb.AppendLine(line + total.Rate.ToString("0.0").PadLeft(10));
		}
		var worn = cards.Where(c => CardDataManager.Instance.GetCard(c.Key).Gear != Gear.None).OrderByDescending(c => c.Value.Rate).ToList();
		if (worn.Count > 0) sb.AppendLine("\nwin % of decks with this gear: " + string.Join(", ", worn.Select(c => CardDataManager.Instance.GetCard(c.Key).Name + " " + c.Value.Rate.ToString("0")).ToArray()));
		sb.AppendLine("\nwin % of decks with this card (new nations have only six cards, so theirs always equal the nation's):");
		foreach (var n in all)
		{
			var list = cards.Where(c => (int)CardDataManager.Instance.GetCard(c.Key).Faction == (int)n && c.Value.Games >= 20).OrderByDescending(c => c.Value.Rate).ToList();
			if (list.Count <= 6) continue;
			Func<KeyValuePair<string, Tally>, string> show = c => CardDataManager.Instance.GetCard(c.Key).Name + " " + c.Value.Rate.ToString("0");
			sb.AppendLine("  " + n.NationName() + ": best " + string.Join(", ", list.Take(3).Select(show).ToArray()) + "; worst " + string.Join(", ", list.Skip(list.Count - 3).Select(show).ToArray()));
		}
	}

	// A nation's deck with two of a building or a spell in place of two creatures, against the same nation without.
	private static void Trials(StringBuilder sb, int games, int health, CardType type, Func<CardForm, bool> which)
	{
		LandscapeType[] all = NationExtensions.Nations.ToArray();
		foreach (CardForm form in CardDataManager.Instance.GetCards(type).Where(which).OrderBy(c => c.Faction).ThenBy(c => c.Cost))
		{
			var tally = new Tally();
			used = 0;
			watched = form;
			for (int i = 0; i < games; i++)
			{
				LandscapeType nation = (form.Faction == Faction.Universal) ? all[i / 2 % all.Length] : (LandscapeType)(int)form.Faction;
				Deck with = NationDeck(nation), without = NationDeck(nation);
				// Some spells are about buildings.
				if (type == CardType.Spell) foreach (Deck deck in new[] { with, without }) for (int j = 0; j < 2; j++)
				{
					deck.GetCards().RemoveAt(UnityEngine.Random.Range(0, deck.CardCount()));
					deck.AddCard(new CardItem(CardDataManager.Instance.GetCard(j == 0 ? "Building_NC6_Smithy" : "Building_NC6_Palisade")));
				}
				for (int j = 0; j < 2; j++) with.GetCards().RemoveAt(UnityEngine.Random.Range(0, with.CardCount()));
				with.AddCard(new CardItem(form));
				with.AddCard(new CardItem(form));
				int length;
				int winner = Play(i % 2 == 0 ? with : without, i % 2 == 0 ? without : with, health, "traits", "traits", out length);
				if (winner != -2) Add(tally, winner == -1 ? 0 : ((winner == 0) == (i % 2 == 0) ? 1 : -1));
			}
			sb.AppendLine("  " + form.Name.PadRight(28) + form.Cost + "  " + form.Faction.ToString().PadRight(10) + " wins " + tally.Rate.ToString("0") + "%, played " + ((float)used / games).ToString("0.0") + " times a game");
		}
	}

	// Whole Expeditions, with the AI playing for the player too. It takes paths and rewards at random,
	// rests at the camp when hurt and trains otherwise, so a person should do better.
	private static void Expeditions(StringBuilder sb, int games)
	{
		var fell = new SortedDictionary<string, int>();
		var seen = new SortedDictionary<int, List<int>>();
		int wins = 0, played = 0;
		foreach (LandscapeType nation in NationExtensions.Nations)
		{
			int won = 0, fights = 0, size = 0, silver = 0, artifacts = 0;
			for (int i = 0; i < games; i++)
			{
				RunState run = RunRules.Begin(nation, UnityEngine.Random.Range(1, 1000000));
				while (run.End == RunEnd.None)
				{
					if (run.Offers.Count > 0 && run.Offers[0].Artifacts.Count > 0)
					{
						RunRules.Choose(run, run.Offers[0].Artifacts[UnityEngine.Random.Range(0, run.Offers[0].Artifacts.Count)]);
						continue;
					}
					if (run.Offers.Count > 0)
					{
						List<string> cards = run.Offers[0].Cards;
						RunCard rider = run.Deck.Where(RunRules.CanSaddle).OrderByDescending(c => c.ToCard().Form.Cost).FirstOrDefault();
						if (run.Offers[0].Stable && rider != null && UnityEngine.Random.Range(0, 2) == 0)
						{
							RunRules.Saddle(run, cards[UnityEngine.Random.Range(0, cards.Count)], rider);
							continue;
						}
						RunRules.Take(run, cards[UnityEngine.Random.Range(0, cards.Count)]);
						continue;
					}
					List<int> choices = run.Choices();
					RunRules.Enter(run, choices[UnityEngine.Random.Range(0, choices.Count)]);
					if (!run.Busy) continue;
					RunNode node = run.Here;
					if (node.Stop == RunStop.Paymaster || node.Stop == RunStop.Forge)
					{
						Spend(run);
						continue;
					}
					if (node.Stop == RunStop.Camp)
					{
						if (run.Health < run.MaxHealth * 0.7f) RunRules.Rest(run);
						else RunRules.Train(run, run.Deck.Where(RunRules.CanTrain).OrderByDescending(c => c.ToCard().Form.Cost).First());
						continue;
					}
					Deck mine = RunRules.PlayerDeck(run), theirs = RunRules.EnemyDeck(run, node);
					bool first = UnityEngine.Random.Range(0, 2) == 0;
					// The side going first plays as Me.
					Artifacts.Begin(run.Artifacts, first ? Me : Foe);
					int length, left, before = run.Health, enemy = RunRules.EnemyHealth(run, node);
					int winner = first ? Play(mine, theirs, before, enemy, "traits", "traits", out length, out left) : Play(theirs, mine, enemy, before, "traits", "traits", out length, out left);
					Artifacts.End();
					if (winner == -2) break;
					fights++;
					if ((winner == 0) == first && winner >= 0)
					{
						RunRules.Win(run, left);
						int key = node.Row * 10 + (node.Stop == RunStop.Elite ? 1 : 0);
						if (!seen.ContainsKey(key)) seen[key] = new List<int>();
						seen[key].Add(before - left);
					}
					else
					{
						RunRules.Lose(run);
						string where = "row " + node.Row + " " + node.Stop;
						int n;
						fell.TryGetValue(where, out n);
						fell[where] = n + 1;
					}
				}
				size += run.Deck.Count;
				silver += run.Silver;
				artifacts += run.Artifacts.Count;
				if (run.End == RunEnd.Won) won++;
			}
			wins += won;
			played += games;
			sb.AppendLine(nation.NationName().PadRight(22) + " wins " + (100f * won / games).ToString("0") + "% of runs, " + ((float)fights / games).ToString("0.0") + " fights, final deck " + ((float)size / games).ToString("0.0") + ", artifacts " + ((float)artifacts / games).ToString("0.0") + ", Silver left " + silver / games);
		}
		sb.AppendLine("all: " + (100f * wins / played).ToString("0") + "%");
		sb.AppendLine("fell at: " + string.Join(", ", fell.Select(f => f.Key + " " + (100f * f.Value / played).ToString("0") + "%").ToArray()));
		sb.AppendLine("health lost in won fights: " + string.Join(", ", seen.Select(s => "row " + s.Key / 10 + (s.Key % 10 == 1 ? " elite " : " ") + s.Value.Average().ToString("0")).ToArray()));
	}

	// An artifact when there is money for it, then the cheapest cards out. At the Forge the dearest creature that fits something.
	private static void Spend(RunState run)
	{
		if (run.Here.Stop == RunStop.Paymaster)
		{
			if (run.Silver >= RunRules.ARTIFACT_PRICE && run.Stock.Count > 0) RunRules.Buy(run, run.Stock[UnityEngine.Random.Range(0, run.Stock.Count)]);
			while (RunRules.CanDrop(run)) RunRules.Drop(run, run.Deck.OrderBy(c => c.ToCard().Form.Cost).First());
			RunRules.Leave(run);
			return;
		}
		var pairs = run.Deck.SelectMany(a => run.Deck.Where(b => RunRules.FusionOf(a, b) != Fusion.None).Select(b => new[] { a, b })).ToList();
		if (pairs.Count == 0 || run.Silver < RunRules.FORGE_PRICE) { RunRules.Leave(run); return; }
		var kind = pairs.GroupBy(p => RunRules.FusionOf(p[0], p[1])).OrderBy(g => UnityEngine.Random.value).First();
		var best = kind.OrderByDescending(p => p[0].ToCard().Form.Cost).First();
		RunRules.Forge(run, best[0], best[1]);
	}

	// AIs: "port" (the port's scoring), "round" (plays the round out, no traits), "traits" (what the game uses).
	private static void SetAI(string kind)
	{
		BoardForecast.Enabled = kind != "port";
		BoardForecast.Traits = kind == "traits";
	}

	// One AI against another, over every pairing of nations.
	private static void CompareAI(StringBuilder sb, int games, int health)
	{
		string better = Env("SIM_AI", "traits"), baseline = Env("SIM_AI_BASE", "port");
		LandscapeType[] all = NationExtensions.Nations.ToArray();
		var overall = new Tally();
		foreach (var mine in all)
		{
			var tally = new Tally();
			foreach (var theirs in all)
			{
				for (int i = 0; i < games; i++)
				{
					bool first = i % 2 == 0;
					int length;
					Deck a = NationDeck(mine), b = NationDeck(theirs), c = NationDeck(mine), d = NationDeck(theirs);
					// Both ways round, so a strong nation can't hide which AI is better.
					foreach (bool aware in new[] { true, false })
					{
						Deck x = (aware ? a : c), y = (aware ? b : d);
						int winner = Play(first ? x : y, first ? y : x, health, first == aware ? better : baseline, first == aware ? baseline : better, out length);
						if (winner == -2) continue;
						int result = winner == -1 ? 0 : ((winner == 0) == (first == aware) ? 1 : -1);
						Add(tally, result);
						Add(overall, result);
					}
				}
			}
			sb.AppendLine(better + " AI beats " + baseline + " AI " + tally.Rate.ToString("0.0") + "% in " + tally.Games + " games with or against " + mine.NationName());
		}
		sb.AppendLine("overall: " + overall.Rate.ToString("0.0") + "% of " + overall.Games);
	}

	private static string Short(LandscapeType n) { return n.NationName().Split(' ')[0]; }
	private static string[] Ids(Deck d) { return d.GetCards().Select(c => c.Form.ID).Distinct().ToArray(); }
	private static void Add(Tally t, int result) { t.Games++; if (result > 0) t.Wins++; if (result == 0) t.Draws++; }

	// Creatures (and SIM_GEAR random pieces of gear), with the same costs for everyone (the new nations have 6 cards: 1 2 2 3 4 5).
	// Nations with more cards get a random pick for each cost. Three copies of each: 18 cards.
	private static Deck NationDeck(LandscapeType nation)
	{
		var deck = new Deck { Name = "Sim_" + nation };
		for (int i = 0; i < 4; i++) deck.AddLandscape(nation);
		var pool = CardDataManager.Instance.GetCards(CardType.Creature).Where(c => (int)c.Faction == (int)nation && c.Quality == Quality.Standard).ToList();
		foreach (int cost in new[] { 1, 2, 2, 3, 4, 5 })
		{
			var fits = pool.Where(c => c.Cost == cost).ToList();
			CardForm pick = fits[UnityEngine.Random.Range(0, fits.Count)];
			pool.Remove(pick);
			for (int i = 0; i < 3; i++) deck.AddCard(new CardItem(pick));
		}
		var gear = CardDataManager.Instance.GetCards(CardType.Spell).Where(c => c.Gear != Gear.None).ToList();
		for (int i = int.Parse(Env("SIM_GEAR", "0")); i > 0; i--) deck.AddCard(new CardItem(gear[UnityEngine.Random.Range(0, gear.Count)]));
		return deck;
	}

	// 0 = the side going first won, 1 = the other, -1 = draw, -2 = something threw.
	private static int Play(Deck first, Deck second, int health, string firstAI, string secondAI, out int turn)
	{
		int left;
		return Play(first, second, health, health, firstAI, secondAI, out turn, out left);
	}

	// left = the winner's remaining health.
	private static int Play(Deck first, Deck second, int firstHealth, int secondHealth, string firstAI, string secondAI, out int turn, out int left)
	{
		turn = 0;
		left = 0;
		try
		{
			GameState game = GameState.Instance;
			LeaderItem leader = LeaderManager.Instance.CreateLeader("Leader_Jake", 1);
			first.Leader = second.Leader = leader;
			game.Reset();
			game.SetDecks(second, first);
			game.SetHealth(secondHealth, firstHealth);
			game.SetMinHealth(0, 0);
			GameDataScript data = GameDataScript.GetInstance();
			data.FirstPlayer = (int)Me + 1;
			CWBattleSequenceController.GetInstance().result = "";
			foreach (PlayerType p in new[] { Me, Foe })
			{
				Deck deck = game.GetDeck(p);
				deck.Shuffle();
				game.GetHand(p).Clear();
				for (int i = 0; i < 5; i++) game.GetHand(p).Add(deck.DealCard());
				for (int i = 0; i < 4; i++) game.GetLane(p, i).Type = deck.GetLandscape(i);
				game.SetMagicPoints(p, game.CurrentMagicPoints);
			}
			for (turn = 1; turn <= MAX_TURNS; turn++)
			{
				bool isFirst = turn % 2 == 1;
				data.Turn = turn;
				SetAI(isFirst ? firstAI : secondAI);
				TakeTurn(game, turn);
				left = Math.Max(game.GetHealth(Me), game.GetHealth(Foe));
				if (game.GetHealth(Foe) <= 0) return isFirst ? 0 : 1;
				if (game.GetHealth(Me) <= 0) return isFirst ? 1 : 0;
				SwapSeats(game);
				Artifacts.SwapSeats();
				data.FirstPlayer = 3 - data.FirstPlayer;
			}
			return -1;
		}
		catch (Exception e)
		{
			Exception real = e.InnerException ?? e;
			string key = real.GetType().Name + ": " + real.Message + " @ " + string.Join(" < ", (real.StackTrace ?? "").Split('\n').Take(3).Select(l => l.Trim().Split(new[] { " [0x" }, StringSplitOptions.None)[0]).ToArray());
			int n;
			failures.TryGetValue(key, out n);
			failures[key] = n + 1;
			return -2;
		}
	}

	private static void TakeTurn(GameState game, int turn)
	{
		// What CWStartTurnTrigger does. Before turn 1 nobody has ended a turn yet.
		if (turn > 1) game.EndTurn(Foe);
		if (game.GetDeck(Me).CardCount() == 0) game.ReshuffleOpponentCards(Me);
		game.StartTurn(Me);
		((int[])Fields.First(f => f.Name == "LeaderCooldown").GetValue(game))[(int)Me] = 99;
		RemoveDead(game);
		for (int i = 0; i < 40 && game.GetHealth(Foe) > 0 && game.GetHealth(Me) > 0; i++)
		{
			AIDecision choice = AIManager.Instance.MakeDecision();
			if (choice == null) break;
			if (choice.IsFloop) { game.FloopCard(Me, choice.LaneChoice.Index, CardType.Creature); floops++; }
			else if (choice.CardChoice.Form.Type == CardType.Spell) { Cast(game, choice.CardChoice); plays++; }
			else { Summon(game, choice.LaneChoice.Index, choice.CardChoice); plays++; }
			RemoveDead(game);
		}
		if (turn == 1) return;      // the side going first doesn't attack on its first turn
		for (int i = 3; i >= 0; i--)
		{
			if (!game.LaneHasCreature(Me, i) || game.GetHealth(Foe) <= 0) continue;
			CreatureScript attacker = game.GetCreature(Me, i), target = attacker.Enemy;
			if (attacker.CantAttack || (target != null && target.Protected)) continue;
			// Same as CreatureBattleScript.DealDamage.
			if (target != null && !target.Helpless)
			{
				if (!Gears.RollDodge(attacker, target))
				{
					CreatureScript hit = Formation.Defender(target);
					hit.TakeDamage(attacker, Gears.RollCrit(attacker, NationTraits.AttackDamage(attacker, hit)));
					NationTraits.AfterFight(game, attacker, hit);
				}
				Formation.Brace(attacker, target);
			}
			else
			{
				int damage = Artifacts.GuardHero(Foe, Gears.RollCrit(attacker, NationTraits.AttackDamage(attacker, null) - game.GetATKPenalty(Me)));
				game.DealDamage(Foe, damage);
				Gears.Drain(attacker, damage);
				Buildings.AfterHeroHit(attacker, damage);
			}
			RemoveDead(game);
		}
		for (int i = 0; i < 4; i++) Gears.TickPoison(game.GetCreature(Foe, i));
		RemoveDead(game);
	}

	// GameState.CastSpell without the voices and quest counters.
	private static void Cast(GameState game, CardItem card)
	{
		game.AddMagicPoints(Me, -card.Form.DetermineCost(Me), false);
		Artifacts.Paid(Me, card.Form);
		game.RemoveCardFromHand(Me, card);
		game.DiscardCard(Me, card);
		used += (card.Form == watched) ? 1 : 0;
		var spell = (SpellScript)Activator.CreateInstance(card.Form.GetScriptClass());
		spell.Owner = Me;
		spell.Data = card;
		spell.GameInstance = game;
		spell.Cast();
	}

	// GameState.DoResultSummon and FinishSummoning without the models.
	private static void Summon(GameState game, int lane, CardItem card)
	{
		game.AddMagicPoints(Me, -card.Form.DetermineCost(Me), false);
		game.RemoveCardFromHand(Me, card);
		var script = (CardScript)Activator.CreateInstance(card.Form.GetScriptClass());
		script.Data = card;
		script.CurrentLane = game.GetLane(Me, lane);
		script.Owner = Me;
		script.GameInstance = game;
		script.Fresh = true;
		script.CurrentLane.Scripts[(int)card.Form.Type] = script;
		game.CreaturesSummoned[(int)Me]++;
		script.OnSummon();
		if (script is CreatureScript)
		{
			Gears.Arrive((CreatureScript)script);
			Artifacts.Played((CreatureScript)script);
		}
		script.FinishSummoning();
		used += (card.Form == watched) ? 1 : 0;
	}

	private static void RemoveDead(GameState game)
	{
		for (int side = 0; side < 2; side++)
		{
			for (int i = 0; i < 4; i++)
			{
				if (!game.LaneHasCreature(side, i)) continue;
				CreatureScript dead = game.GetCreature(side, i);
				NationTraits.TrySurvive(dead);
				if (dead.Health > 0) continue;
				Formation.Bury(game, dead);
				game.RemoveCardFromPlay(side, i, CardType.Creature);
				if (game.LaneHasBuilding(side, i)) game.GetLane(side, i).GetBuilding().OnCreatureDied(dead.Data);
				if (dead.CurrentLane.OpponentLane.HasCreature()) dead.CurrentLane.OpponentLane.GetCreature().OnCreatureDied(dead.Data);
			}
		}
	}

	private static void SwapSeats(GameState game)
	{
		foreach (FieldInfo field in Fields)
		{
			var array = field.GetValue(game) as Array;
			if (array == null) continue;
			if (array.Rank == 1 && array.Length == 2) Swap(array, new[] { 0 }, new[] { 1 });
			else if (field.Name == "Lanes") for (int i = 0; i < 4; i++) Swap(array, new[] { 0, i }, new[] { 1, i });
			else if (field.Name == "CanCast") for (int i = 0; i < 3; i++) Swap(array, new[] { i, 0 }, new[] { i, 1 });
			else throw new Exception("SwapSeats doesn't know the field " + field.Name);
		}
		for (int side = 0; side < 2; side++)
		{
			for (int i = 0; i < 4; i++)
				foreach (CardScript script in game.GetLane(side, i).Scripts)
					if (script != null) script.Owner = side;
			foreach (string name in new[] { "SpellsInEffect", "PersistentSpellsInEffect" })
				foreach (CardScript script in ((List<CardScript>[])Fields.First(f => f.Name == name).GetValue(game))[side]) script.Owner = side;
		}
	}

	private static void Swap(Array array, int[] a, int[] b)
	{
		object held = array.GetValue(a);
		array.SetValue(array.GetValue(b), a);
		array.SetValue(held, b);
	}
}
