using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Headless sanity check: unity -batchmode -nographics -projectPath <project> -executeMethod NationCheck.Run
// Loads the faction table the way the game does and checks every nation is wired up.
// The result is written to <project>/Logs/nationcheck.txt (the Editor log does not show it).
public static class NationCheck
{
	public static void Run()
	{
		int bad = 0;
		var report = new StringBuilder();
		try {
		var load = FactionManager.Instance.Load();
		while (load.MoveNext()) { }

		foreach (Faction f in Enum.GetValues(typeof(Faction)))
		{
			if (!FactionManager.Instance.factions.ContainsKey(f))
			{
				report.AppendLine("no faction row for " + f);
				bad++;
				continue;
			}
			if (f != Faction.Universal)
			{
				LandscapeType land;
				if (!Enum.TryParse(f.ToString(), out land) || land == LandscapeType.None)
				{
					report.AppendLine("no LandscapeType named " + f);
					bad++;
				}
				else if ((int)land != (int)f)
				{
					report.AppendLine(f + " and its landscape have different numbers");
					bad++;
				}
				else
				{
					report.AppendLine("OK " + f + " = " + (int)f + ", visual base " + land.VisualBase());
				}
			}
		}
		// Combat looks up attacker vs defender in this table; a missing entry stops all creature damage.
		var rps = RPSMatrix.Instance.Load();
		while (rps.MoveNext()) { }
		int pairs = 0;
		foreach (Faction attacker in Enum.GetValues(typeof(Faction)))
		{
			foreach (Faction defender in Enum.GetValues(typeof(Faction)))
			{
				try { float bonus = RPSMatrix.Instance.Factors[(int)attacker, (int)defender]; pairs++; }
				catch (IndexOutOfRangeException) { bad++; report.AppendLine("no combat matchup for " + attacker + " vs " + defender); }
			}
		}
		report.AppendLine("combat matchups readable: " + pairs);

		// The game's own card and enemy-deck loaders must accept the new cards and the test deck.
		var cards = CardDataManager.Instance.Load();
		while (cards.MoveNext()) { }
		var decks = AIDeckManager.Instance.Load();
		while (decks.MoveNext()) { }
		int newCards = 0;
		foreach (Faction nation in new[] { Faction.Emerald, Faction.Frostfang, Faction.Sapphire })
		{
			int count = 0;
			foreach (string id in new[] { "EmeraldScout", "TreetopArcher", "RaptorFlanker", "ShadeAgent", "WardenoftheGrove", "CanopySentinel",
				"FrostfangRaider", "RimefeatherCharger", "LonghouseBerserker", "WoollyRhinoGuard", "GlacierWarchief", "SkaldoftheNorth",
				"SapphireMarine", "SpinosaurReaver", "TideCaptain", "ArmadaGunner", "AdmiraloftheDeep", "MarshRanger" })
			{
				CardForm form = CardDataManager.Instance.GetCard("Creature_NC_" + id, false);
				if (form == null || form.Faction != nation) continue;
				count++;
				if (!IsNewFloop(form)) { bad++; report.AppendLine("WRONG floop on " + id + ": " + form.ScriptName); }
			}
			report.AppendLine("cards for " + nation + ": " + count);
			newCards += count;
		}
		if (newCards != 18) { bad++; report.AppendLine("expected 18 new cards, found " + newCards); }
		Deck testDeck = AIDeckManager.Instance.GetDeck("Nations_Test_Deck");
		if (testDeck == null) { bad++; report.AppendLine("Nations_Test_Deck not found"); }
		else
		{
			report.AppendLine("Nations_Test_Deck: " + testDeck.CardCount() + " cards, lanes " + testDeck.GetLandscape(0) + "/" + testDeck.GetLandscape(1) + "/" + testDeck.GetLandscape(2) + "/" + testDeck.GetLandscape(3));
			if (testDeck.CardCount() != 12) { bad++; report.AppendLine("expected 12 cards in the test deck"); }
		}
		bad += CheckTraits(report);
		bad += CheckFloops(report);
		bad += CheckMounts(report);
		bad += CheckSteeds(report);
		bad += CheckForecast(report);
		bad += CheckIron(report);
		bad += CheckSwap(report);
		bad += CheckGear(report);
		bad += CheckExpedition(report);
		if ((int)Faction.Universal != (int)LandscapeType.None)
		{
			report.AppendLine("Universal and None no longer line up");
			bad++;
		}
		} catch (Exception e) { bad++; report.AppendLine("EXCEPTION " + e); }
		report.AppendLine("problems: " + bad);
		string logs = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs");
		Directory.CreateDirectory(logs);
		File.WriteAllText(Path.Combine(logs, "nationcheck.txt"), report.ToString());
		EditorApplication.Exit(bad == 0 ? 0 : 1);
	}

	// Draws many maps and walks a run on each with random choices, saving and loading on the way.
	private static int CheckExpedition(StringBuilder report)
	{
		const int RUNS = 400;
		int bad = 0, elites = 0, armories = 0, stables = 0, saddled = 0, fewest = 99, most = 0, rares = 0, offers = 0, royal = 0, gold = 0;
		Action<bool, string> need = (ok, what) => { if (!ok && ++bad < 20) report.AppendLine("WRONG expedition: " + what); };
		for (int seed = 1; seed <= RUNS; seed++)
		{
			LandscapeType nation = NationExtensions.Nations[seed % 8];
			RunState run = RunRules.Begin(nation, seed);
			List<RunNode> map = run.Map;
			need(run.Deck.Count == 12, "starting deck of " + run.Deck.Count);
			need(JsonUtility.ToJson(RunRules.Begin(nation, seed)) == JsonUtility.ToJson(run), "seed " + seed + " gives two different runs");
			need(run.Choices().Count >= 2, "seed " + seed + " has one way to start");
			for (int i = 0; i < map.Count; i++)
			{
				RunNode node = map[i];
				need(node.Stop == RunStop.Boss || node.Next.Count > 0, "seed " + seed + " dead end");
				need(node.Row == 0 || map.Any(m => m.Next.Contains(i)), "seed " + seed + " stop nobody can reach");
				need(node.Next.All(n => map[n].Row == node.Row + 1), "seed " + seed + " path skips a row");
				need(node.IsFight == (node.Enemy != LandscapeType.None) && node.Enemy != nation, "seed " + seed + " wrong enemy " + node.Enemy);
				need(node.Next.Select(n => map[n].Stop + "/" + map[n].Enemy).Distinct().Count() == node.Next.Count, "seed " + seed + " offers the same stop twice");
				need(node.Stop != RunStop.Elite || node.Row >= 2 && node.Next.All(n => map[n].Stop != RunStop.Elite), "seed " + seed + " elites too early or in a row");
				if (node.Row < 4)
					foreach (RunNode other in map.Where(m => m.Row == node.Row && m.Column > node.Column))
						need(node.Next.Max(n => map[n].Column) <= other.Next.Min(n => map[n].Column), "seed " + seed + " paths cross");
				if (node.Stop == RunStop.Elite) elites++;
				if (node.Stop == RunStop.Armory) armories++;
				if (node.Stop == RunStop.Stable) stables++;
				if (node.IsFight)
				{
					Deck enemy = RunRules.EnemyDeck(run, node);
					need(enemy.GetCards().Count(card => card.Form.Steed != global::Steed.None) == (node.Stop == RunStop.Boss ? 2 : node.Stop == RunStop.Elite ? 1 : 0), "enemy mounts");
					need(enemy.CardCount() >= 16 && enemy.GetCards().All(c => c.Form.Faction == Faction.Universal || (int)c.Form.Faction == (int)node.Enemy), "enemy deck");
				}
			}
			need(map.Any(n => n.Stop == RunStop.Stable), "seed " + seed + " has no stable");
			var random = new System.Random(seed);
			while (run.End == RunEnd.None)
			{
				run = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(run));
				if (run.Offers.Count > 0)
				{
					RunOffer offer = run.Offers[0];
					offers++;
					if (offer.Cards.Any(id => CardDataManager.Instance.GetCard(id).Rarity >= 4)) rares++;
					need(offer.Cards.Distinct().Count() == 3, "offer of " + offer.Cards.Count);
					need(offer.Cards.Select(id => CardDataManager.Instance.GetCard(id).Faction).All(f => f == Faction.Universal || (int)f == (int)nation), "a card this nation can't play");
					need(offer.Stable == (run.Here.Stop == RunStop.Stable), "mounts for good outside a stable");
					int size = run.Deck.Count;
					if (offer.Stable)
					{
						need(offer.Cards.All(id => CardDataManager.Instance.GetCard(id).Steed != global::Steed.None), "a stable without mounts");
						if (seed % 2 == 0)
						{
							RunCard rider = run.Deck.FirstOrDefault(RunRules.CanSaddle);
							need(rider != null, "nobody to saddle for " + nation);
							CardItem old = rider.ToCard();
							RunRules.Saddle(run, offer.Cards[0], rider);
							need(run.Offers.Count == 0 && run.Deck.Count == size && rider.ToCard().ATK + rider.ToCard().DEF > old.ATK + old.DEF && !RunRules.CanSaddle(rider), "saddling");
							saddled++;
							continue;
						}
					}
					int take = random.Next(4);
					RunRules.Take(run, take == 3 ? null : offer.Cards[take]);
					need(run.Deck.Count == size + (take == 3 ? 0 : 1), "card not added");
					continue;
				}
				List<int> choices = run.Choices();
				RunRules.Enter(run, choices[random.Next(choices.Count)]);
				if (run.Busy) need(run.Choices().Count == 1 && run.Choices()[0] == run.At, "can walk away from a fight");
				if (!run.Busy) continue;
				if (run.Here.Stop == RunStop.Camp)
				{
					run.Health = 20;
					RunCard card = run.Deck.First(RunRules.CanTrain);
					CardItem before = card.ToCard();
					if (seed % 2 == 0) { RunRules.Rest(run); need(run.Health == 20 + run.MaxHealth * 30 / 100, "rest gives " + run.Health); }
					else { RunRules.Train(run, card); need(card.ToCard().ATK > before.ATK && card.ToCard().DEF > before.DEF && !RunRules.CanTrain(card), "training"); }
				}
				else RunRules.Win(run, 25);
			}
			need(run.End == RunEnd.Won, "ended " + run.End);
			foreach (RunChestTier tier in Enum.GetValues(typeof(RunChestTier)))
			{
				run.End = (tier == RunChestTier.Royal) ? RunEnd.Won : RunEnd.Lost;
				var visited = new List<int>(run.Visited);
				if (tier == RunChestTier.Supply) run.Visited.RemoveAll(i => map[i].Stop == RunStop.Camp);
				RunChest chest = RunRules.ChestFor(run);
				run.Visited = visited;
				List<CardForm> inside = RunRules.CardsIn(chest).ConvertAll(id => CardDataManager.Instance.GetCard(id, false));
				need(chest.Tier == tier && inside.Count == 2 + (int)tier && inside.All(f => f != null), tier + " chest");
				need(string.Join(",", RunRules.CardsIn(chest).ToArray()) == string.Join(",", inside.Select(f => f.ID).ToArray()), "a chest changes its mind");
				if (tier == RunChestTier.Royal) { royal++; need(inside[0].Rarity >= 4 && inside.Any(f => f.Steed != global::Steed.None), "Royal chest too poor: " + string.Join(",", inside.Select(f => f.ID).ToArray())); gold += inside.Count(f => f.Quality == Quality.Gold); }
				if (tier == RunChestTier.War) need(inside[0].Rarity >= 3 && inside.Any(f => f.Steed != global::Steed.None || f.Gear != Gear.None), "War chest too poor");
			}
			run.FightsWon = 0;
			need(RunRules.ChestFor(run) == null, "a chest for nothing");
			run.FightsWon = run.Visited.Count(i => map[i].IsFight);
			fewest = Math.Min(fewest, run.FightsWon);
			most = Math.Max(most, run.FightsWon);
		}
		need(fewest >= 4 && most == 6, "fights per run " + fewest + " to " + most);
		need(elites > RUNS / 2 && armories > RUNS / 2, "too few elites or armories");
		if (bad == 0) report.AppendLine("OK " + RUNS + " expeditions: " + fewest + " to " + most + " fights, " + ((float)elites / RUNS).ToString("0.0") + " elites and " + ((float)armories / RUNS).ToString("0.0") + " armories and " + ((float)stables / RUNS).ToString("0.0") + " stables per map, " + saddled + " creatures saddled, " + gold + " gold cards in " + royal + " Royal chests, a rare card in " + 100 * rares / offers + "% of rewards");
		return bad;
	}

	// A flavor line without the name of who says it.
	private static string Said(string flavor)
	{
		return flavor.Split(new[] { "\" - " }, StringSplitOptions.None)[0];
	}

	private static CreatureScript Put(PlayerType side, int lane, Faction nation, int atk, int def, Mount mount = Mount.None)
	{
		GameState game = GameState.Instance;
		var card = new CreatureCard { ID = "check", Name = "check", RawDescription = string.Empty, Faction = nation, BaseATK = atk, BaseDEF = def, Type = CardType.Creature, Mount = mount };
		var c = new CreatureScript { Data = new CardItem(card), Owner = side, GameInstance = game, CurrentLane = game.GetLane(side, lane) };
		c.CurrentLane.Scripts[0] = c;
		return c;
	}

	// The card's effect class exists, has a visual to play and a description of its own.
	private static bool IsNewFloop(CardForm form)
	{
		Type script = typeof(CreatureScript).Assembly.GetType(form.ScriptName ?? "");
		string viz = string.IsNullOrEmpty(form.ScriptVizName) ? form.ScriptName : form.ScriptVizName;
		string visuals = File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Blueprints/db_FloopActions.json"));
		return script != null && typeof(CreatureScript).IsAssignableFrom(script) && form.FloopCost > 0
			&& visuals.Contains("\"" + viz + "\"") && !string.IsNullOrEmpty(form.RawDescription) && !form.RawDescription.StartsWith("!!");
	}

	// What the enemy AI expects must match what the rules then do, and blockers must not ask each other forever.
	private static int CheckForecast(StringBuilder report)
	{
		int bad = 0;
		Action<string, bool> check = (what, ok) => { report.AppendLine((ok ? "OK " : "WRONG ") + what); if (!ok) bad++; };
		GameState game = GameState.Instance;
		PlayerType ai = PlayerType.Opponent, me = PlayerType.User;
		typeof(GameDataScript).GetField("g_gamedata", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
			.SetValue(null, new GameObject("data").AddComponent<GameDataScript>());
		GameDataScript.GetInstance().Turn = 5;
		int wrong = 0;
		foreach (LandscapeType a in NationExtensions.Nations)
			foreach (LandscapeType b in NationExtensions.Nations)
			{
				for (int i = 0; i < 4; i++) { game.GetLane(ai, i).Scripts[0] = null; game.GetLane(me, i).Scripts[0] = null; }
				CreatureScript attacker = Put(ai, 1, (Faction)a, 10, 40), target = Put(me, 2, (Faction)b, 5, 60);
				Put(ai, 0, (Faction)a, 1, 40);
				Put(me, 1, (Faction)b, 1, 60);
				attacker.Damage = 3;
				int expected = BoardForecast.Hit(attacker, target);
				target.TakeDamage(attacker, NationTraits.AttackDamage(attacker, target));
				if (target.DamageLastTurn != expected) { wrong++; report.AppendLine(a + " hits " + b + ": forecast " + expected + ", real " + target.DamageLastTurn); }
			}
		check("forecast equals the real damage for all 64 matchups", wrong == 0);

		for (int i = 0; i < 4; i++) { game.GetLane(ai, i).Scripts[0] = null; game.GetLane(me, i).Scripts[0] = null; }
		game.SetHealth(20, 20);
		var card = new CardItem(new CreatureCard { ID = "check", Name = "check", ScriptName = "CreatureScript", Faction = Faction.Sand, BaseATK = 8, BaseDEF = 8, Type = CardType.Creature });
		Put(me, 1, Faction.Swamp, 8, 8);
		game.UndyingUsed[(int)me] = false;
		int withUndying = BoardForecast.Score(game, ai, card, game.GetLane(ai, 2));
		game.UndyingUsed[(int)me] = true;
		check("AI likes a killing blow better once Undying is spent", BoardForecast.Score(game, ai, card, game.GetLane(ai, 2)) > withUndying);

		Put(me, 1, Faction.Corn, 8, 8);
		int unmounted = BoardForecast.Score(game, ai, card, game.GetLane(ai, 2));
		CreatureScript mounted = Put(me, 1, Faction.Corn, 8, 8, Mount.Rider);
		int mountedScore = BoardForecast.Score(game, ai, card, game.GetLane(ai, 2));
		check("AI expects a rider to get up", mountedScore < unmounted);
		mounted.TakeDamage(null, 8);
		check("AI likes a killing blow on the rider better", BoardForecast.Score(game, ai, card, game.GetLane(ai, 2)) > mountedScore);

		// In the port this exact board crashed the game.
		var blocker = new BlockFloop(); var adjacent = new FloopAdjacent(); var target2 = new BlockFloopTarget();
		int[] lanes = { 1, 2, 1 };
		CreatureScript[] scripts = { blocker, adjacent, target2 };
		PlayerType[] owners = { ai, me, me };
		for (int i = 0; i < 4; i++) { game.GetLane(ai, i).Scripts[0] = null; game.GetLane(me, i).Scripts[0] = null; }
		for (int i = 0; i < 3; i++)
		{
			scripts[i].Data = card; scripts[i].Owner = owners[i]; scripts[i].GameInstance = game;
			scripts[i].CurrentLane = game.GetLane(owners[i], lanes[i]);
			scripts[i].CurrentLane.Scripts[0] = scripts[i];
		}
		blocker.EvaluateAbility();
		check("floop blockers on both sides don't loop", true);
		return bad;
	}

	private static CreatureScript Play(string id, PlayerType side, int lane)
	{
		GameState game = GameState.Instance;
		var c = (CreatureScript)CardDataManager.Instance.GetCard("Creature_NC3_" + id, false).InstanceScript();
		c.Data = new CardItem(CardDataManager.Instance.GetCard("Creature_NC3_" + id, false));
		c.Owner = side; c.GameInstance = game; c.CurrentLane = game.GetLane(side, lane);
		return (CreatureScript)(c.CurrentLane.Scripts[0] = c);
	}

	// The Iron Dominion's five new effects: what they do, when they end, and that the AI wants them when they help.
	private static int CheckIron(StringBuilder report)
	{
		int bad = 0;
		Action<string, bool> check = (what, ok) => { report.AppendLine((ok ? "OK " : "WRONG ") + what); if (!ok) bad++; };
		GameState game = GameState.Instance;
		PlayerType ai = PlayerType.Opponent, me = PlayerType.User;
		Action clear = () =>
		{
			for (int i = 0; i < 4; i++) { game.GetLane(ai, i).Scripts[0] = null; game.GetLane(me, i).Scripts[0] = null; }
			game.DoubleWall[0] = game.DoubleWall[1] = false;
			game.SetHealth(25, 25);
		};
		Action<string, CreatureScript> wanted = (what, c) =>
		{
			int now = BoardForecast.Score(game, c.Owner), then = c.EvaluateAbility();
			check("AI wants " + what + " (" + now + " -> " + then + ")", c.CanFloop() && then > now);
			check("... and only asking changed nothing", BoardForecast.Score(game, c.Owner) == now && c.Braced == 0 && !c.Guarding && !game.DoubleWall[(int)c.Owner]);
		};

		clear();
		CreatureScript pike = Play("IronPikeman", ai, 1), foe = Put(me, 2, Faction.Universal, 6, 4);
		pike.ATKMod = -pike.BaseATK;
		wanted("Iron Pikeman to brace", pike);
		check("No pike before the Floop", !Formation.Brace(foe, pike));
		pike.DoResult(pike);
		check("Pike deals 4 to its attacker", Formation.Brace(foe, pike) && foe.Damage == 4 && !pike.CanFloop());
		NationTraits.StartTurn(game, me);
		check("Still braced in the opponent's turn", pike.Braced == 4);
		NationTraits.StartTurn(game, ai);
		check("Not braced after its own next turn starts", pike.Braced == 0);

		clear();
		CreatureScript guard = Play("RoyalGuard", ai, 1), weak = Put(ai, 0, Faction.Universal, 9, 3);
		check("A Royal Guard alone has nobody to guard", !Play("RoyalGuard", me, 0).CanFloop());
		clear();
		guard = Play("RoyalGuard", ai, 1); weak = Put(ai, 0, Faction.Universal, 9, 3);
		CreatureScript far = Put(ai, 3, Faction.Universal, 1, 3);
		Put(me, 3, Faction.Universal, 6, 60);
		wanted("Royal Guard to guard", guard);
		check("Nobody stands in before the Floop", Formation.Defender(weak) == weak);
		guard.DoResult(guard);
		check("The guard takes hits for its neighbor only", Formation.Defender(weak) == guard && Formation.Defender(guard) == guard && Formation.Defender(far) == far && Formation.Defender(null) == null);
		CreatureScript second = Play("RoyalGuard", ai, 2);
		second.Guarding = true;
		check("Two guards don't pass hits between them", Formation.Defender(guard) == guard && Formation.Defender(second) == second && Formation.Defender(far) == second);
		NationTraits.StartTurn(game, ai);
		check("Off guard after its own next turn starts", Formation.Defender(weak) == weak);

		clear();
		CreatureScript banner = Play("BannerKnight", ai, 1), left = Put(ai, 0, Faction.Plains, 5, 30), enemy = Put(me, 3, Faction.Universal, 9, 60);
		Put(me, 2, Faction.Universal, 9, 60);
		wanted("Banner Knight to double the wall", banner);
		banner.DoResult(left);
		int expected = BoardForecast.Hit(enemy, left);
		left.TakeDamage(enemy, NationTraits.AttackDamage(enemy, left));
		check("A doubled wall of one neighbor takes 2 less: " + left.DamageLastTurn, left.DamageLastTurn == 7 && expected == 7);
		expected = BoardForecast.Hit(left, enemy);
		check("... and attacks for 4 more: " + expected, NationTraits.AttackDamage(left, enemy) == 9 && expected == 9);
		check("The other side's wall is not doubled", !game.DoubleWall[(int)me]);
		NationTraits.StartTurn(game, me);
		check("Doubled in the opponent's turn too", game.DoubleWall[(int)ai]);
		NationTraits.StartTurn(game, ai);
		check("Normal again after its own next turn starts", NationTraits.AttackDamage(left, enemy) == 7);

		clear();
		CreatureScript captain = Play("WallCaptain", ai, 1);
		check("Wall Captain needs an Iron neighbor", !captain.CanFloop());
		Put(ai, 0, Faction.Plains, 1, 5);
		Put(ai, 2, Faction.Corn, 1, 5);
		wanted("Wall Captain's Defense", captain);
		captain.DoResult(captain);
		check("Only the Iron neighbor counts: " + captain.DEF, captain.DEF == 14);

		clear();
		CreatureScript marshal = Play("MarshaloftheWall", ai, 1), soldier = Put(ai, 3, Faction.Plains, 1, 5);
		wanted("the Marshal's order", marshal);
		Put(ai, 0, Faction.Corn, 1, 5);
		CWFloopActionManager effects = new GameObject("effects").AddComponent<CWFloopActionManager>();
		typeof(CWFloopActionManager).GetField("g_floopManager", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, effects);
		CWFloopActionManager.Instant = true;
		marshal.Floop();
		CWFloopActionManager.Instant = false;
		UnityEngine.Object.DestroyImmediate(effects.gameObject);
		check("The Marshal and one Iron creature gain +2/+2, others nothing: " + marshal.ATK + "/" + marshal.DEF + ", " + soldier.ATK + "/" + soldier.DEF,
			marshal.ATK == 14 && marshal.DEF == 36 && soldier.ATK == 3 && soldier.DEF == 7 && game.GetCreature((int)ai, 0).ATK == 1);
		clear();
		return bad;
	}

	// The original Iron creatures are gone and everything that named them now finds a new card.
	private static int CheckSwap(StringBuilder report)
	{
		int bad = 0, replaced = 0;
		Action<string, bool> check = (what, ok) => { report.AppendLine((ok ? "OK " : "WRONG ") + what); if (!ok) bad++; };
		List<CardForm> listed = CardDataManager.Instance.GetCards(CardType.Creature);
		string strays = string.Join(", ", listed.Where(c => c.Faction == Faction.Plains && !c.ID.Contains("_NC3_")).Select(c => c.ID).ToArray());
		check("only our own Iron creatures are left" + (strays.Length > 0 ? ": " + strays : string.Empty), strays.Length == 0 && listed.Count(c => c.Faction == Faction.Plains) == 24);
		foreach (Dictionary<string, object> row in SQUtils.ReadJSONData("db_Creatures.json"))
		{
			string id = (string)row["ID"];
			if (!CardSwap.IsReplaced(id)) continue;
			replaced++;
			CardForm now = CardDataManager.Instance.GetCard(id, false);
			int cost = int.Parse(row["Cost"].ToString());
			if (now == null || !now.ID.Contains("_NC3_") || (cost > 0 && now.Cost != cost) || (now.Quality == Quality.Standard && (string)row["Quality"] != "Standard")) check(id + " becomes " + (now == null ? "nothing" : now.ID), false);
		}
		check("49 original cards replaced: " + replaced, replaced == 49);

		var recipes = FusionManager.Instance.Load();
		while (recipes.MoveNext()) { }
		check(FusionManager.Instance.recipes.Count + " recipes, none asks for its own card", FusionManager.Instance.recipes.Count > 50 && FusionManager.Instance.recipes.All(r => r.Value.ingredients.All(part => part.Form != r.Key)));

		var parameters = ParametersManager.Instance.Load();
		while (parameters.MoveNext()) { }
		var deck = new Deck();
		foreach (string old in new[] { "AngelEye", "CoolDog", "GrapeSlimey", "ManowarElf" })
			for (int i = 0; i < 4; i++) deck.AddCard(new CardItem(CardDataManager.Instance.GetCard("Creature_" + old)));
		int before = deck.CardCount();
		check("two old cards in one can be too many copies", deck.ExceedsMaxDuplicates(4) != null);
		CardSwap.Settle(new[] { deck });
		check("... and are spread over other new cards", deck.ExceedsMaxDuplicates(4) == null && deck.CardCount() == before && deck.GetCards().All(c => c.Form.Cost <= 2 && c.Form.Quality == Quality.Standard));
		return bad;
	}

	private static CardItem GearItem(string id)
	{
		return new CardItem(CardDataManager.Instance.GetCard("Spell_Gear_" + id));
	}

	private static int CheckGear(StringBuilder report)
	{
		int bad = 0;
		Action<string, bool> check = (what, ok) => { report.AppendLine((ok ? "OK " : "WRONG ") + what); if (!ok) bad++; };
		GameState game = GameState.Instance;
		PlayerType ai = PlayerType.Opponent, me = PlayerType.User;
		Action clear = () => { for (int i = 0; i < 4; i++) { game.GetLane(ai, i).Scripts[0] = null; game.GetLane(me, i).Scripts[0] = null; } };
		// The enemy's creature in lane 1 fights yours in lane 2. No nation, so only gear matters.
		Func<string, string, CreatureScript[]> pair = (a, b) =>
		{
			clear();
			var fighters = new[] { Put(ai, 1, Faction.Universal, 9, 30), Put(me, 2, Faction.Universal, 5, 30) };
			if (a != null) Gears.Equip(fighters[0], GearItem(a));
			if (b != null) Gears.Equip(fighters[1], GearItem(b));
			return fighters;
		};
		Action<CreatureScript[]> fight = f =>
		{
			f[1].TakeDamage(f[0], NationTraits.AttackDamage(f[0], f[1]));
			NationTraits.AfterFight(game, f[0], f[1]);
		};

		int cards = 0;
		foreach (Gear gear in Enum.GetValues(typeof(Gear)))
		{
			if (gear == Gear.None) continue;
			CardForm form = CardDataManager.Instance.GetCard("Spell_Gear_" + gear, false);
			bool ok = form != null && form.Gear == gear && form.GetScriptClass() == typeof(GearCard) && !form.Name.StartsWith("!!") && !form.RawDescription.StartsWith("!!") && Gears.TypeName(form, "Spell") == "Gear";
			if (ok) cards++;
			else check("card for " + gear, false);
		}
		check("8 gear cards with names and text", cards == 8);

		// docs/card-text.md, as far as a program can judge it.
		string[] banned = { "health", "can't", "won't", "neighbor", "neighbour", "enemy", "dies", "falls", "killed", "next to", "for good", "fight" };
		int written = 0;
		foreach (CardForm form in CardDataManager.Instance.GetCards())
		{
			string flavor = CardText.Flavor(form);
			if (CardText.Notes(new CardItem(form)).Contains("MISSING")) check("missing text in the notes of " + form.ID, false);
			if (!form.ID.StartsWith("Creature_NC_") && !form.ID.Contains("_NC2_") && !form.ID.Contains("_NC3_") && form.Gear == Gear.None && form.Steed == global::Steed.None) continue;
			string folder = (form.Type == CardType.Creature) ? "Creatures/" + form.Faction.VisualBase() : (form.Type == CardType.Building) ? "Buildings" : "Spells";
			if (Resources.Load<Texture>("Textures/CardArt/" + folder + "/" + form.SpriteName) == null) check("picture of " + form.ID + " in " + folder, false);
			string text = new CardItem(form).Description.Split('\n')[0];
			string slip = banned.FirstOrDefault(word => System.Text.RegularExpressions.Regex.IsMatch(text, "\\b" + word + "\\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
			if (slip == null && text.EndsWith(".") && text.Length <= 110 && flavor.Length > 0 && Said(flavor).Split(' ').Length <= 20) written++;
			else check("writing rules: " + form.ID + ": " + text + " / " + flavor, false);
		}
		check("63 new cards follow the writing rules (" + written + ")", written == 63);
		check("The number is on the card: " + GearItem("VenomFang").Description, GearItem("VenomFang").Description.Contains("POISON 3"));

		var c = pair("VenomFang", null);
		fight(c);
		check("Venom Fang poisons for 3", c[1].Damage == 9 && c[1].Poison == 3);
		fight(c);
		check("A second hit refreshes poison", c[1].Poison == 3);
		c[1].Damage = 0;
		for (int i = 0; i < 5; i++) Gears.TickPoison(c[1]);
		check("Poison takes 3, 2, 1 and stops", c[1].Damage == 6 && c[1].Poison == 0);
		var rider = Put(me, 2, Faction.Universal, 9, 12, Mount.Rider);
		Gears.Equip(rider, GearItem("WarBanner"));
		rider.Poison = 3;
		rider.TakeDamage(null, 50);
		check("A rider keeps the gear but not the poison", rider.OnFoot && rider.Gear == Gear.WarBanner && rider.Poison == 0);

		c = pair("NetLauncher", null);
		fight(c);
		check("Net Launcher stuns the first target", c[1].CantAttack);
		c[1].CantAttack = false;
		fight(c);
		check("Net Launcher works once", !c[1].CantAttack);

		c = pair(null, "SpikedBarding");
		fight(c);
		check("Spiked Barding hurts the attacker for 2", c[0].Damage == 2);

		c = pair("VampiricBanner", null);
		c[0].Damage = 10;
		fight(c);
		check("Vampiric Banner heals 3 of 9", c[0].Damage == 7);

		c = pair(null, null);
		Gears.Equip(Put(ai, 0, Faction.Universal, 1, 5), GearItem("WarBanner"));
		check("War Banner gives neighbors +2", NationTraits.AttackDamage(c[0], c[1]) == 11);

		// The ring: hit and crit when you attack, block and counter when you defend.
		Func<string, string, bool, float, float, string> ring = (attacker, target, attack, x, y) =>
		{
			c = pair(attacker, target);
			if (attack) Gears.AdjustAttackRing(c[0], c[1], ref x, ref y); else Gears.AdjustDefenseRing(c[0], c[1], ref x, ref y);
			return Mathf.RoundToInt(x * 100) + "/" + Mathf.RoundToInt(y * 100);
		};
		Action<string, string, string> same = (what, got, want) => check(what + ": " + got + (got == want ? "" : ", expected " + want), got == want);
		same("ring without gear", ring(null, null, true, 0.8f, 0.07f), "80/7");
		same("ring with Duelist's Lance", ring("DuelistsLance", null, true, 0.8f, 0.07f), "65/22");
		same("ring with Duelist's Lance, limit", ring("DuelistsLance", null, true, 0.7f, 0.25f), "62/33");
		same("ring against Feathered Cloak", ring(null, "FeatheredCloak", true, 0.8f, 0.07f), "65/7");
		same("ring with Falconer's Eye against a cloak", ring("FalconersEye", "FeatheredCloak", true, 0.8f, 0.07f), "93/7");
		same("block without gear", ring(null, null, false, 0.15f, 0.05f), "15/5");
		same("block with Feathered Cloak", ring(null, "FeatheredCloak", false, 0.15f, 0.05f), "30/5");
		same("block against Falconer's Eye", ring("FalconersEye", "FeatheredCloak", false, 0.15f, 0.05f), "0/0");

		int dodges = 0, crits = 0, sure = 0;
		c = pair("DuelistsLance", "FeatheredCloak");
		for (int i = 0; i < 4000; i++)
		{
			if (Gears.RollDodge(c[0], c[1])) dodges++;
			if (Gears.RollCrit(c[0], 5) == 10) crits++;
		}
		check("dice: 15% dodges, 15% crits: " + dodges / 40f + ", " + crits / 40f, Math.Abs(dodges / 40f - 15) < 3 && Math.Abs(crits / 40f - 15) < 3);
		c = pair("FalconersEye", "FeatheredCloak");
		for (int i = 0; i < 500; i++) if (Gears.RollDodge(c[0], c[1])) sure++;
		check("nobody dodges Falconer's Eye", sure == 0);

		// Where the card goes.
		clear();
		game.GetHand(ai).Clear();
		game.GetDiscardPile(ai).Clear();
		CardItem eye = GearItem("FalconersEye"), banner = GearItem("WarBanner");
		var wearer = Put(ai, 1, Faction.Universal, 5, 5);
		game.DiscardCard(ai, eye);
		Gears.Equip(wearer, eye);
		check("Worn gear is not in the discard pile", game.GetDiscardPile(ai).Count == 0);
		Gears.Equip(wearer, banner);
		check("Swapped gear goes back to hand", game.GetHand(ai).Count == 1 && game.GetHand(ai)[0] == eye && wearer.GearCard == banner);
		Gears.Drop(wearer);
		check("Gear goes back to hand when its wearer is gone", game.GetHand(ai).Count == 2 && wearer.GearCard == null);
		while (game.GetHand(ai).Count < 7) game.GetHand(ai).Add(eye);
		Gears.Equip(wearer, banner);
		Gears.Drop(wearer);
		check("With a full hand it is discarded", game.GetHand(ai).Count == 7 && game.GetDiscardPile(ai).Contains(banner));
		game.GetHand(ai).Clear();

		// The AI: likes every piece better than keeping it, and puts it where it does something.
		game.SetMagicPoints(ai, 5);
		foreach (Gear gear in Enum.GetValues(typeof(Gear)))
		{
			if (gear == Gear.None) continue;
			c = pair(null, null);
			Put(ai, 0, Faction.Universal, 1, 30);
			CardItem card = GearItem(gear.ToString());
			int plain = BoardForecast.Score(game, ai), with = GearCard.EvaluateLanePlacement(ai, null, card);
			check("AI wants " + card.Form.Name + " (" + plain + " -> " + with + ") and keeps its board as it was", with > plain && BoardForecast.Score(game, ai) == plain && c[0].GearCard == null);
		}
		c = pair(null, null);
		Put(ai, 0, Faction.Universal, 1, 30);
		check("AI gives Vampiric Banner to the creature that hits hard",
			BoardForecast.ScoreGear(game, ai, GearItem("VampiricBanner"), game.GetLane(ai, 1)) >= BoardForecast.ScoreGear(game, ai, GearItem("VampiricBanner"), game.GetLane(ai, 0)));
		int free = BoardForecast.Score(game, ai);
		c[1].CantAttack = true;
		check("AI knows a stunned creature won't attack", BoardForecast.Score(game, ai) > free);
		clear();
		check("Gear can't be played with nobody to wear it", !GearItem("WarBanner").Form.CanPlay(ai, -1));
		return bad;
	}

	private static int CheckMounts(StringBuilder report)
	{
		int bad = 0;
		Action<string, bool> check = (what, ok) => { report.AppendLine((ok ? "OK " : "WRONG ") + what); if (!ok) bad++; };
		GameState game = GameState.Instance;
		PlayerType me = PlayerType.User;
		for (int i = 0; i < 4; i++) game.GetLane(me, i).Scripts[0] = null;
		game.UndyingUsed[(int)me] = false;

		var c = Put(me, 0, Faction.Frostfang, 16, 24, Mount.Rider);
		c.TakeDamage(null, 23);
		check("Mounted creature at 1 health is still mounted, 16/24", c.ATK == 16 && c.DEF == 24 && c.Health == 1);
		c.TakeDamage(null, 100);
		check("Rider gets up at 5/8 unhurt and keeps its floop", c.ATK == 5 && c.DEF == 8 && c.Health == 8 && !c.FloopDisabled);
		c.TakeDamage(null, 8);
		check("Rider dies for good", c.Health == 0);

		c = Put(me, 0, Faction.Sapphire, 2, 7, Mount.Rider);
		c.ATKMod = 3;
		c.TakeDamage(null, 7);
		check("Bonuses carry over to the rider", c.ATK == 4 && c.Health == 2);
		c = Put(me, 0, Faction.Sapphire, 9, 9, Mount.Rider);
		c.DEFMod = -9;
		NationTraits.TrySurvive(c);
		check("Rider always gets up with 1 health", c.Health == 1);

		c = Put(me, 0, Faction.Swamp, 10, 8, Mount.Beast);
		c.TakeDamage(null, 8);
		check("Beast fights on at 5/4 and can't floop", c.ATK == 5 && c.Health == 4 && c.FloopDisabled);
		c.TakeDamage(null, 8);
		check("Beast doesn't use Undying", c.Health == 0 && !game.UndyingUsed[(int)me]);

		c = Put(me, 0, Faction.Sapphire, 9, 9, Mount.Rider);
		new Polymorph().DoResult(c);
		check("Polymorph leaves 1/1", c.ATK == 1 && c.Health == 1);
		c.TakeDamage(null, 1);
		check("A polymorphed creature has no rider", c.Health == 0);

		int riders = 0, beasts = 0;
		foreach (CardForm card in CardDataManager.Instance.GetCards(CardType.Creature))
		{
			if (card.Mount == Mount.Rider) riders++;
			if (card.Mount == Mount.Beast) beasts++;
			if (card.Mount != Mount.None && !card.RawDescription.EndsWith("MOUNTED")) check("text on " + card.ID, false);
		}
		check("29 cards with riders, 10 with beasts: " + riders + ", " + beasts, riders == 29 && beasts == 10);

		// The second set's own effects.
		foreach (string id in new[] { "Creature_NC2_ThornWhisperer", "Creature_NC2_MammothBreaker", "Creature_NC2_ReefSmuggler" })
		{
			CardForm form = CardDataManager.Instance.GetCard(id, false);
			check(id + " has a working floop", form != null && IsNewFloop(form));
		}
		foreach (string id in new[] { "Building_NC2_RaptorRoost", "Building_NC2_BoneCairn", "Spell_NC2_SupplyTrain", "Spell_NC2_Stampede", "Spell_NC2_BreakSaddle" })
		{
			CardForm form = CardDataManager.Instance.GetCard(id, false);
			check(id + " has an effect", form != null && form.GetScriptClass() != null && !form.Name.StartsWith("!!"));
		}
		PlayerType foe = PlayerType.Opponent;
		for (int i = 0; i < 4; i++) { game.GetLane(me, i).Scripts[0] = null; game.GetLane(foe, i).Scripts[0] = null; }
		CardForm stampede = CardDataManager.Instance.GetCard("Spell_NC2_Stampede", false), broken = CardDataManager.Instance.GetCard("Spell_NC2_BreakSaddle", false);
		game.AddMagicPoints(me, 10, false);
		game.AddMagicPoints(foe, 10, false);
		Put(me, 0, Faction.Corn, 5, 9);
		check("No Stampede without a mount, nothing to break", !Stampede.CanPlay(me, -1, stampede) && !BreakSaddle.CanPlay(foe, -1, broken));
		c = Put(me, 1, Faction.Corn, 9, 12, Mount.Rider);
		check("Now both can be played", Stampede.CanPlay(me, -1, stampede) && BreakSaddle.CanPlay(foe, -1, broken));
		new Stampede { Data = new CardItem(stampede), Owner = me, GameInstance = game }.DoResult(c);
		check("Stampede gives +4 Attack", c.ATK == 13);
		NationTraits.StartTurn(game, foe);
		check("... until the next turn starts", c.ATK == 9);
		typeof(GameDataScript).GetField("g_gamedata", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
			.SetValue(null, new GameObject("data").AddComponent<GameDataScript>());
		int before = BoardForecast.Score(game, foe), after = BreakSaddle.EvaluateLanePlacement(foe, null, new CardItem(broken));
		check("AI sees worth in breaking a saddle (" + before + " -> " + after + ")", after > before);
		new BreakSaddle { Data = new CardItem(broken), Owner = foe, GameInstance = game }.DoResult(c);
		check("Its rider fights on at 3/4", c.OnFoot && c.ATK == 3 && c.Health == 4);
		check("... and has no second mount to lose", !BreakSaddle.CanPlay(foe, -1, broken));
		Put(me, 1, Faction.Swamp, 9, 12, Mount.Beast);
		check("Beasts have no mount to lose", !BreakSaddle.CanPlay(foe, -1, broken));
		game.GetLane(me, 0).Scripts[0] = null;
		return bad;
	}

	private static CardItem Steed(string id)
	{
		return new CardItem(CardDataManager.Instance.GetCard("Spell_Mount_" + id));
	}

	// Mount cards, and creatures a Stablemaster gave a mount.
	private static int CheckSteeds(StringBuilder report)
	{
		int bad = 0;
		Action<string, bool> check = (what, ok) => { report.AppendLine((ok ? "OK " : "WRONG ") + what); if (!ok) bad++; };
		GameState game = GameState.Instance;
		PlayerType ai = PlayerType.Opponent, me = PlayerType.User;
		Action clear = () =>
		{
			for (int i = 0; i < 4; i++) { game.GetLane(ai, i).Scripts[0] = null; game.GetLane(me, i).Scripts[0] = null; }
			foreach (PlayerType side in new[] { ai, me }) { game.GetHand(side).Clear(); game.GetDiscardPile(side).Clear(); }
		};
		clear();
		foreach (Steed steed in Enum.GetValues(typeof(Steed)))
		{
			if (steed == global::Steed.None) continue;
			CardItem card = Steed(steed.ToString());
			check(card.Form.Name + ": " + card.Description, card.Form.Steed == steed && card.Form.GetScriptClass() == typeof(GearCard) && Gears.TypeName(card.Form, "Spell") == "Mount" && !card.Form.Name.StartsWith("!!") && !card.Description.Contains("!!") && !card.Description.Contains("<val"));
		}

		// Played on a creature on foot.
		CardItem tyrant = Steed("Tyrannosaur"), raptor = Steed("Raptor");
		var c = Put(ai, 1, Faction.Universal, 9, 12);
		c.Damage = 4;
		game.DiscardCard(ai, tyrant);
		Mounts.Saddle(c, tyrant);
		check("Tyrannosaur makes 9/12 into 15/18 and wounds stay", c.ATK == 15 && c.DEF == 18 && c.Health == 14 && game.GetDiscardPile(ai).Count == 0);
		c.TakeDamage(null, 50);
		check("The mount falls: rider fights on at 3/4, card discarded", c.OnFoot && c.ATK == 3 && c.Health == 4 && c.SteedCard == null && game.GetDiscardPile(ai).Contains(tyrant));
		Mounts.Saddle(c, raptor);
		check("Back in the saddle at 12/12", !c.OnFoot && c.ATK == 12 && c.Health == 12);
		Mounts.Saddle(c, Steed("Triceratops"));
		check("The old mount goes back to hand", game.GetHand(ai).Count == 1 && game.GetHand(ai)[0] == raptor && c.ATK == 9 && c.DEF == 20);
		c.Damage = 19;
		Mounts.Saddle(c, raptor);
		check("A frailer mount can't kill", c.Health == 1);
		Mounts.Drop(c);
		c.TakeDamage(null, 50);
		check("Without a mount it dies for good", c.Health == 0);

		// A card with its own mount: the new one replaces it.
		clear();
		c = Put(me, 0, Faction.Frostfang, 9, 12, Mount.Rider);
		c.TakeDamage(null, 12);
		Mounts.Saddle(c, Steed("Triceratops"));
		check("A fallen rider gets up at 9/20", c.ATK == 9 && c.Health == 20 && Mounts.Ready(c));
		check("Beasts can't ride", !Mounts.CanRide(CardDataManager.Instance.GetCard("Creature_Herculeye")) && Mounts.CanRide(CardDataManager.Instance.GetCard("Creature_NC_TideCaptain", false) ?? c.Data.Form));

		// Given for good, on a trained creature.
		clear();
		c = Put(me, 0, Faction.Universal, 9, 12);
		c.Data.Saddled = Steed("Tyrannosaur").Form;
		check("Saddled card shows 15/18", c.Data.ATK == 15 && c.Data.DEF == 18 && c.ATK == 15 && c.DEF == 18 && c.Data.Description.Contains("Riding: Tyrannosaur"));
		c.TakeDamage(null, 18);
		check("Its rider fights on at 3/4", c.OnFoot && c.ATK == 3 && c.Health == 4);
		c = Put(me, 0, Faction.Universal, 9, 12);
		c.Data.Saddled = Steed("Tyrannosaur").Form;
		Mounts.Saddle(c, raptor);
		check("A played mount replaces it for the fight", c.ATK == 12 && c.DEF == 12);
		new Polymorph().DoResult(c);
		check("Polymorph takes the mount away", c.ATK == 1 && c.Health == 1 && c.SteedCard == null && !Mounts.Ready(c));

		// Special mounts, in a fight and in the AI's forecast.
		clear();
		var a = Put(ai, 1, Faction.Universal, 9, 30);
		c = Put(me, 2, Faction.Universal, 9, 30);
		Mounts.Saddle(c, Steed("Ankylosaur"));
		check("AI expects 7 through the hide", BoardForecast.Hit(a, c) == 7);
		c.TakeDamage(a, NationTraits.AttackDamage(a, c));
		check("Ankylosaur takes 7 of 9", c.Damage == 7);
		c.Damage = 0;
		c.TakeDamage(a, 1);
		check("... but at least 1", c.Damage == 1);
		Mounts.Saddle(a, Steed("Pterosaur"));
		int hero = game.GetHealth(ai);
		var stage = new GameObject("stage");      // what the rules ask of the battle screen
		Stage<CWBattleSequenceController>(stage);
		Stage<GameDataScript>(stage).Turn = 2;
		CWBattleSequenceController.GetInstance().result = string.Empty;
		a.Owner = me;
		// The health is changed first, then the health bar, which only exists in a real battle.
		try { NationTraits.AfterFight(game, a, c); } catch (NullReferenceException) { }
		a.Owner = ai;
		check("Pterosaur hits the hero for 2 (" + hero + " -> " + game.GetHealth(ai) + ")", game.GetHealth(ai) == Math.Max(0, hero - 2));
		game.SetHealth(ai, hero);

		// The AI wants each of them, and finds its fallen rider.
		game.SetMagicPoints(ai, 5);
		foreach (Steed steed in Enum.GetValues(typeof(Steed)))
		{
			if (steed == global::Steed.None) continue;
			clear();
			c = Put(ai, 1, Faction.Universal, 9, 12);
			Put(me, 2, Faction.Universal, 9, 12);
			CardItem card = Steed(steed.ToString());
			int plain = BoardForecast.Score(game, ai), with = GearCard.EvaluateLanePlacement(ai, null, card);
			check("AI wants " + card.Form.Name + " (" + plain + " -> " + with + ") and keeps its board as it was", with > plain && BoardForecast.Score(game, ai) == plain && c.SteedCard == null && !c.OnFoot);
		}
		clear();
		Put(ai, 0, Faction.Universal, 9, 12, Mount.Rider);
		c = Put(ai, 1, Faction.Universal, 9, 12, Mount.Rider);
		c.TakeDamage(null, 12);
		check("AI remounts the fallen rider", BoardForecast.ScoreGear(game, ai, raptor, game.GetLane(ai, 1)) > BoardForecast.ScoreGear(game, ai, raptor, game.GetLane(ai, 0)) && c.OnFoot);
		clear();
		Put(ai, 0, Faction.Swamp, 9, 12, Mount.Beast);
		check("A mount needs somebody who can ride", !GearCard.CanPlay(ai, -1, raptor.Form));
		clear();
		UnityEngine.Object.DestroyImmediate(stage);
		return bad;
	}

	private static T Stage<T>(GameObject on) where T : MonoBehaviour
	{
		T part = on.AddComponent<T>();
		typeof(T).GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).First(f => f.FieldType == typeof(T)).SetValue(null, part);
		return part;
	}

	private static int CheckFloops(StringBuilder report)
	{
		int bad = 0;
		Action<string, bool> check = (what, ok) => { report.AppendLine((ok ? "OK " : "WRONG ") + what); if (!ok) bad++; };
		GameState game = GameState.Instance;
		PlayerType me = PlayerType.User;
		for (int i = 0; i < 4; i++) game.GetLane(me, i).Scripts[0] = null;

		var card = new CreatureCard { ID = "check", Name = "check", Faction = Faction.Frostfang, BaseATK = 8, BaseDEF = 20, Type = CardType.Creature };
		var grudge = new GrudgeATKBonus { Data = new CardItem(card), Owner = me, GameInstance = game, CurrentLane = game.GetLane(me, 0) };
		grudge.CurrentLane.Scripts[0] = grudge;
		check("Berserker can't floop unhurt", !grudge.CanFloop());
		grudge.Damage = 5;
		check("Berserker can floop when hurt", grudge.CanFloop());
		grudge.DoResult(grudge);
		check("Berserker gains 2 from 5 damage", grudge.ATK == 10);
		check("Berserker doesn't count damage twice", !grudge.CanFloop());
		grudge.Damage = 7;
		grudge.DoResult(grudge);
		check("Berserker counts new damage, odd point kept", grudge.ATK == 11);

		var ranger = new RecallAlly { Data = new CardItem(card), Owner = me, GameInstance = game, CurrentLane = game.GetLane(me, 0) };
		ranger.CurrentLane.Scripts[0] = ranger;
		check("Marsh Ranger can't floop alone", !ranger.CanFloop());
		Put(me, 1, Faction.Sapphire, 1, 5);
		check("Marsh Ranger can recall an ally", ranger.CanFloop());
		return bad;
	}

	// Plays each trait's rule on a bare board and compares it with the rule on the card.
	private static int CheckTraits(System.Text.StringBuilder report)
	{
		int bad = 0;
		Action<string, int, int> same = (what, got, want) =>
		{
			report.AppendLine((got == want ? "OK " : "WRONG ") + what + ": " + got + (got == want ? "" : ", expected " + want));
			if (got != want) bad++;
		};
		GameState game = GameState.Instance;
		PlayerType me = PlayerType.User, foe = PlayerType.Opponent;
		Func<Faction, int, CreatureScript> dummy = (n, def) => Put(foe, 3, n, 0, def);

		var c = Put(me, 0, Faction.Emerald, 10, 10);
		same("Ambush first attack", NationTraits.AttackDamage(c, dummy(Faction.Universal, 99)), 13);
		same("Ambush second attack", NationTraits.AttackDamage(c, dummy(Faction.Universal, 99)), 10);
		c = Put(me, 0, Faction.Frostfang, 10, 10);
		same("Blood Rage at full health", NationTraits.AttackDamage(c, null), 10);
		c.Damage = 5;
		same("Blood Rage when hurt", NationTraits.AttackDamage(c, null), 15);

		var mid = Put(me, 1, Faction.Plains, 1, 50);
		Put(me, 0, Faction.Plains, 1, 50);
		Put(me, 2, Faction.Plains, 1, 50);
		mid.TakeDamage(null, 5);
		same("Shield Wall with two allies takes", mid.DamageLastTurn, 3);
		same("Shield Wall with two allies attacks for", NationTraits.AttackDamage(mid, null), 5);
		mid.TakeDamage(null, 2);
		same("Shield Wall never below", mid.DamageLastTurn, 1);
		Put(me, 0, Faction.Corn, 1, 50);
		mid.TakeDamage(null, 5);
		same("Shield Wall with one ally takes", mid.DamageLastTurn, 4);

		game.UndyingUsed[(int)me] = false;
		c = Put(me, 0, Faction.Swamp, 1, 8);
		c.TakeDamage(null, 100);
		same("Undying first death leaves", c.Health, 1);
		c.TakeDamage(null, 100);
		same("Undying second death leaves", c.Health, 0);
		c = Put(me, 1, Faction.Swamp, 1, 8);
		c.TakeDamage(null, 100);
		same("Undying for the next creature leaves", c.Health, 0);

		for (int i = 0; i < 4; i++) game.GetLane(me, i).Scripts[0] = null;
		typeof(DebugFlagsScript).GetField("g_debugFlagsScript", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
			.SetValue(null, new GameObject("flags").AddComponent<DebugFlagsScript>());
		game.SetMagicPoints(me, 3);
		Put(me, 0, Faction.Sand, 1, 5);
		NationTraits.StartTurn(game, me);
		same("Caravan with one Ivory, magic", game.GetMagicPoints(me), 3);
		Put(me, 1, Faction.Sand, 1, 5);
		NationTraits.StartTurn(game, me);
		same("Caravan with two Ivory, magic", game.GetMagicPoints(me), 4);

		CardForm jade = CardDataManager.Instance.GetCard("Creature_Cornball");
		same("Discipline: Cornball's floop, 2 on the original card", jade.FloopCost, 1);

		int strong = 0;
		foreach (LandscapeType a in NationExtensions.Nations)
		{
			int beats = 0, beatenBy = 0;
			foreach (LandscapeType b in NationExtensions.Nations)
			{
				bool ab = RPSMatrix.Instance.Factors[(int)a, (int)b] > 0, ba = RPSMatrix.Instance.Factors[(int)b, (int)a] > 0;
				if (ab) beats++;
				if (ba) beatenBy++;
				if (ab && ba) { bad++; report.AppendLine("WRONG " + a + " and " + b + " are strong against each other"); }
			}
			if (beats != 2 || beatenBy != 2) { bad++; report.AppendLine("WRONG " + a + " beats " + beats + ", beaten by " + beatenBy); }
			strong += beats;
		}
		same("matchups in the table", strong, 16);
		c = Put(me, 0, Faction.Plains, 10, 10);
		same("Iron hits Frostfang", NationTraits.AttackDamage(c, dummy(Faction.Frostfang, 99)), 13);
		same("Iron hits Pale", NationTraits.AttackDamage(c, dummy(Faction.Swamp, 99)), 10);
		c = Put(me, 0, Faction.Plains, 1, 10);
		same("Weak attack still gets a bonus", NationTraits.AttackDamage(c, dummy(Faction.Frostfang, 99)), 2);
		return bad;
	}
}
