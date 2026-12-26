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
		bad += CheckNations(report);
		bad += CheckBuildings(report);
		bad += CheckSpells(report);
		bad += CheckSwap(report);
		bad += CheckGear(report);
		bad += CheckArtifacts(report);
		bad += CheckForge(report);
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
		int bad = 0, elites = 0, armories = 0, stables = 0, paymasters = 0, forges = 0, saddled = 0, bought = 0, dropped = 0, forged = 0, left = 0, fewest = 99, most = 0, rares = 0, offers = 0, royal = 0, gold = 0;
		Action<bool, string> need = (ok, what) => { if (!ok && ++bad < 20) report.AppendLine("WRONG expedition: " + what); };
		for (int seed = 1; seed <= RUNS; seed++)
		{
			LandscapeType nation = NationExtensions.Nations[seed % 8];
			RunState run = RunRules.Begin(nation, seed);
			List<RunNode> map = run.Map;
			need(run.Deck.Count == 12, "starting deck of " + run.Deck.Count);
			need(run.Artifacts.Count == 1 && run.Artifacts[0] == Artifacts.StartOf(nation) && run.Silver == 0, "starts with " + run.Artifacts.Count + " artifacts");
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
				if (node.Row < 5)
					foreach (RunNode other in map.Where(m => m.Row == node.Row && m.Column > node.Column))
						need(node.Next.Max(n => map[n].Column) <= other.Next.Min(n => map[n].Column), "seed " + seed + " paths cross");
				if (node.Stop == RunStop.Elite) elites++;
				if (node.Stop == RunStop.Armory) armories++;
				if (node.Stop == RunStop.Stable) stables++;
				if (node.Stop == RunStop.Paymaster) paymasters++;
				if (node.Stop == RunStop.Forge) forges++;
				need(RunMap.Quiet(map, i) <= RunMap.QUIET + (node.Row >= 6 ? 1 : 0), "seed " + seed + " too many quiet stops");
				need((node.Stop != RunStop.Paymaster && node.Stop != RunStop.Forge) || node.Row - RunMap.Quiet(map, i) + 1 >= 2, "seed " + seed + " " + node.Stop + " before there is Silver");
				if (node.IsFight)
				{
					Deck enemy = RunRules.EnemyDeck(run, node);
					need(enemy.GetCards().Count(card => card.Form.Steed != global::Steed.None) == (node.Stop == RunStop.Boss ? 2 : node.Stop == RunStop.Elite ? 1 : 0), "enemy mounts");
					need(enemy.CardCount() >= 16 && enemy.GetCards().All(c => c.Form.Faction == Faction.Universal || (int)c.Form.Faction == (int)node.Enemy), "enemy deck");
				}
			}
			need(new[] { RunStop.Stable, RunStop.Paymaster, RunStop.Forge }.All(s => map.Any(n => n.Stop == s)), "seed " + seed + " misses a stop");
			var random = new System.Random(seed);
			while (run.End == RunEnd.None)
			{
				run = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(run));
				if (run.Offers.Count > 0)
				{
					RunOffer offer = run.Offers[0];
					int silver = run.Silver, had = run.Artifacts.Count;
					if (offer.Artifacts.Count > 0)
					{
						need(offer.Artifacts.Distinct().Count() == 2 && !offer.Artifacts.Any(run.Artifacts.Contains) && offer.Artifacts.All(a => Artifacts.Rarity(a) != ArtifactRarity.Nation), "artifacts on offer: " + offer.Artifacts.Count);
						need(run.Here.Stop == RunStop.Elite, "an artifact from a " + run.Here.Stop);
						RunRules.Choose(run, seed % 5 == 0 ? Artifact.None : offer.Artifacts[random.Next(2)]);
						need(run.Artifacts.Count == had + (seed % 5 == 0 ? 0 : 1) && run.MaxHealth == (run.Artifacts.Contains(Artifact.EmptyChair) ? 35 : 45) && run.Health <= run.MaxHealth, "choosing an artifact");
						continue;
					}
					offers++;
					if (offer.Cards.Any(id => CardDataManager.Instance.GetCard(id).Rarity >= 4)) rares++;
					int shown = (offer.SkipPay > 0 && run.Artifacts.Contains(Artifact.LuckyClaw)) ? 4 : 3;
					need(offer.Cards.Distinct().Count() == shown || (run.Here.Stop == RunStop.Elite && offer.Cards.Count == 3), "offer of " + offer.Cards.Count);
					need((offer.SkipPay == 10) == run.Here.IsFight, "pay for skipping");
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
					need(run.Deck.Count == size + (take == 3 ? 0 : 1) && run.Silver == silver + (take == 3 ? offer.SkipPay : 0), "card not added");
					continue;
				}
				List<int> choices = run.Choices();
				RunRules.Enter(run, choices[random.Next(choices.Count)]);
				if (run.Busy) need(run.Choices().Count == 1 && run.Choices()[0] == run.At, "can walk away from a fight");
				if (!run.Busy) continue;
				if (run.Here.Stop == RunStop.Paymaster)
				{
					need(run.Stock.Distinct().Count() == 2 && !run.Stock.Any(run.Artifacts.Contains), "a table of " + run.Stock.Count);
					run.Silver += (seed % 3 == 0) ? 200 : 0;
					int silver = run.Silver, cards = run.Deck.Count;
					if (silver >= 60) { RunRules.Buy(run, run.Stock[0]); bought++; need(run.Stock.Count == 0 && run.Silver == silver - 60, "buying"); }
					for (int price = 25; RunRules.CanDrop(run); price += 15)
					{
						silver = run.Silver;
						RunRules.Drop(run, run.Deck[random.Next(run.Deck.Count)]);
						dropped++;
						need(run.Silver == silver - price && run.Deck.Count == --cards && run.Dropped == (price - 25) / 15 + 1, "dropping a card for " + (silver - run.Silver) + " instead of " + price);
					}
					need(run.Silver >= 0 && run.Deck.Count >= 8, "Silver " + run.Silver + ", " + run.Deck.Count + " cards");
					RunRules.Leave(run);
					need(!run.Busy && run.Stock.Count == 0, "leaving the Paymaster");
					continue;
				}
				if (run.Here.Stop == RunStop.Forge)
				{
					var pairs = run.Deck.SelectMany(a => run.Deck.Where(b => RunRules.FusionOf(a, b) != Fusion.None).Select(b => new[] { a, b })).ToList();
					need(pairs.All(p => RunRules.CanForge(run, p[0]) && RunRules.CanForge(run, p[1])), "a pair that can't be forged");
					if (run.Silver < 30 || pairs.Count == 0) { RunRules.Leave(run); left++; continue; }
					int silver = run.Silver, cards = run.Deck.Count;
					RunCard[] pair = pairs[random.Next(pairs.Count)];
					RunCard made = RunRules.Forge(run, pair[0], pair[1]);
					forged++;
					need(!run.Busy && run.Silver == silver - 30 && run.Deck.Count == cards - 1 && run.Deck.Contains(made) && !run.Deck.Contains(pair[0]) && !run.Deck.Contains(pair[1]) && made.ToCard().Form.GetScriptClass() != null, "forging");
					continue;
				}
				if (run.Here.Stop == RunStop.Camp)
				{
					run.Health = 20;
					RunCard card = run.Deck.First(RunRules.CanTrain);
					CardItem before = card.ToCard();
					if (seed % 2 == 0) { RunRules.Rest(run); need(run.Health == 20 + run.MaxHealth * 30 / 100, "rest gives " + run.Health); }
					else { RunRules.Train(run, card); need(card.ToCard().ATK > before.ATK && card.ToCard().DEF > before.DEF && !RunRules.CanTrain(card), "training"); }
				}
				else
				{
					int silver = run.Silver;
					RunStop kind = run.Here.Stop;
					need(RunRules.EnemyHealth(run, run.Here) + (run.Artifacts.Contains(Artifact.BrokenCrown) && kind != RunStop.Battle ? 5 : 0) == (kind == RunStop.Boss ? 32 : kind == RunStop.Elite ? 14 + 3 * run.Here.Row : 10 + 2 * run.Here.Row), "enemy health");
					RunRules.Win(run, 25);
					need(run.Health == (run.Artifacts.Contains(Artifact.CursedThrone) ? 25 : run.Artifacts.Contains(Artifact.RationTin) ? 34 : 31), "health after a win " + run.Health);
					need(run.Silver - silver == (kind == RunStop.Boss ? 0 : (kind == RunStop.Elite ? 40 : 20) + (run.Artifacts.Contains(Artifact.SilverTooth) ? 10 : 0)), "Silver for a win " + (run.Silver - silver));
				}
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
		need(fewest >= 4 && most == 7, "fights per run " + fewest + " to " + most);
		need(elites > RUNS / 2 && armories > RUNS / 2, "too few elites or armories");
		if (bad == 0) report.AppendLine("OK " + RUNS + " expeditions: " + fewest + " to " + most + " fights, " + ((float)elites / RUNS).ToString("0.0") + " elites and " + ((float)armories / RUNS).ToString("0.0") + " armories and " + ((float)stables / RUNS).ToString("0.0") + " stables, " + ((float)paymasters / RUNS).ToString("0.0") + " Paymasters and " + ((float)forges / RUNS).ToString("0.0") + " Forges per map, " + saddled + " creatures saddled, " + bought + " artifacts bought, " + dropped + " cards dropped, " + forged + " forged and " + left + " times not, " + gold + " gold cards in " + royal + " Royal chests, a rare card in " + 100 * rares / offers + "% of rewards");
		return bad;
	}

	// Every artifact: its words and picture, what it does in a battle, and that the enemy AI knows it.
	private static int CheckArtifacts(StringBuilder report)
	{
		int bad = 0;
		Action<string, bool> check = (what, ok) => { report.AppendLine((ok ? "OK " : "WRONG ") + what); if (!ok) bad++; };
		GameState game = GameState.Instance;
		PlayerType ai = PlayerType.Opponent, me = PlayerType.User;
		int side = (int)me;
		var decks = (Deck[])typeof(GameState).GetField("Decks", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(game);
		Deck[] own = { decks[0], decks[1] };
		LandscapeType[] before = Enumerable.Range(0, 4).Select(i => game.GetLane(me, i).Type).ToArray();
		var said = new List<string>();
		Action<Artifact, string> listen = (artifact, what) => said.Add(artifact + ": " + what);
		Artifacts.Used += listen;

		int written = 0;
		var told = new HashSet<string>();
		foreach (Artifact artifact in Enum.GetValues(typeof(Artifact)))
		{
			if (artifact == Artifact.None) continue;
			string text = Artifacts.Text(artifact), flavor = Artifacts.Flavor(artifact);
			if (!text.EndsWith(".") || text.Length > 90 || Said(flavor).Split(' ').Length > 18 || !told.Add(flavor) || !told.Add(text) || !told.Add(Artifacts.Name(artifact))) check("writing rules: " + artifact + ": " + text + " / " + flavor, false);
			else if (CardText.Notes(artifact).Contains("MISSING")) check("missing text in the notes of " + artifact, false);
			else if (Resources.Load<Sprite>("Expedition/" + artifact) == null) check("picture of " + artifact, false);
			else written++;
		}
		check("24 artifacts with words and a picture: " + written, written == 24);
		foreach (string picture in new[] { "Silver", "StopArmory", "StopStable", "StopCamp", "StopPaymaster", "StopForge", "Paymaster", "Smith" })
			if (Resources.Load<Sprite>("Expedition/" + picture) == null) check("picture " + picture, false);
		foreach (string sound in new[] { "Hammer", "Forged", "Silver", "Artifact" })
			if (Resources.Load<AudioClip>("ExpeditionSounds/" + sound) == null) check("sound " + sound, false);
		check("eight for the nations, eight common, five uncommon, three rare", new[] { ArtifactRarity.Nation, ArtifactRarity.Common, ArtifactRarity.Uncommon, ArtifactRarity.Rare }
			.Select(r => Enum.GetValues(typeof(Artifact)).Cast<Artifact>().Count(a => a != Artifact.None && Artifacts.Rarity(a) == r)).SequenceEqual(new[] { 8, 8, 5, 3 }) && NationExtensions.Nations.Select(Artifacts.StartOf).Distinct().Count() == 8);

		Action<Artifact[]> begin = list =>
		{
			foreach (PlayerType p in new[] { ai, me })
			{
				for (int i = 0; i < 4; i++) game.GetLane(p, i).Scripts[0] = game.GetLane(p, i).Scripts[1] = null;
				NationTraits.StartTurn(game, p);
				game.UndyingUsed[(int)p] = false;
				game.GetHand(p).Clear();
				game.GetDiscardPile(p).Clear();
				game.SetMagicPoints(p, 6);
				decks[(int)p] = new Deck();
				for (int i = 0; i < 12; i++) decks[(int)p].AddCard(GearItem("WarBanner"));
			}
			game.SetHealth(25, 25);
			said.Clear();
			Artifacts.Begin(list, me);
		};
		Func<Artifact, Artifact[]> only = a => new[] { a };
		Func<PlayerType, int> hand = p => game.GetHand(p).Count;
		// Drawing needs the hand on the screen for the player, so the enemy stands in.
		Action swap = Artifacts.SwapSeats;
		// The hand and the health bars are not on this stage.
		Action<Action> quietly = act => { try { act(); } catch (NullReferenceException e) { if (!e.StackTrace.Contains("DealDamage") && !e.StackTrace.Contains("UpdateText") && !e.StackTrace.Contains("PlaceCardInHand")) throw; } };
		CreatureScript one, two, foe;

		begin(only(Artifact.TowerShield));
		one = Put(me, 0, Faction.Plains, 5, 10); two = Put(me, 1, Faction.Plains, 5, 10);
		int plain = NationTraits.WallAllies(two);
		Artifacts.Played(one); Artifacts.Played(two);
		check("Tower Shield: the first creature counts twice", NationTraits.WallAllies(two) == plain + 1 && NationTraits.WallAllies(one) == 1);

		begin(only(Artifact.MuddyBoots));
		one = Put(me, 0, Faction.Emerald, 10, 10); foe = Put(ai, 0, Faction.Universal, 1, 90);
		int doubled = NationTraits.AttackDamage(one, foe);
		one.HasAttacked = false;
		int normal = NationTraits.AttackDamage(one, foe);
		check("Muddy Boots: " + doubled + ", then " + normal, doubled == 2 * normal && normal > 10 && Artifacts.IsSpent(Artifact.MuddyBoots));
		begin(only(Artifact.MuddyBoots));
		one = Put(ai, 0, Faction.Emerald, 10, 10); foe = Put(me, 0, Faction.Universal, 1, 90);
		check("... not for the enemy", NationTraits.AttackDamage(one, foe) == normal);

		begin(new[] { Artifact.CaravanBell, Artifact.WarMap, Artifact.GeneralsWhistle });
		swap();
		quietly(() => Artifacts.StartTurn(game, me));
		check("the other side's turn gives nothing", said.Count == 0 && game.GetMagicPoints(me) == 6);
		quietly(() => Artifacts.StartTurn(game, ai));
		check("Caravan Bell and War Map: once, on the first turn", game.GetMagicPoints(ai) == 8 && hand(ai) == 1);
		quietly(() => Artifacts.StartTurn(game, ai));
		check("... nothing on the second", game.GetMagicPoints(ai) == 8 && hand(ai) == 1);
		quietly(() => Artifacts.StartTurn(game, ai));
		check("General's Whistle: 2 cards on the third", hand(ai) == 3);
		quietly(() => Artifacts.StartTurn(game, ai));
		check("... and no more", hand(ai) == 3);

		begin(new[] { Artifact.CursedThrone, Artifact.EmptyChair });
		swap();
		quietly(() => Artifacts.StartTurn(game, ai)); quietly(() => Artifacts.StartTurn(game, ai));
		check("Cursed Throne and Empty Chair: every turn", game.GetMagicPoints(ai) == 8 && hand(ai) == 2);

		begin(only(Artifact.SecondCoffin));
		one = Put(me, 0, Faction.Swamp, 5, 10);
		one.TakeDamage(null, 50);
		bool first = one.Health > 0 && !game.UndyingUsed[side];
		one.TakeDamage(null, 50);
		bool second = one.Health > 0 && game.UndyingUsed[side];
		one.TakeDamage(null, 50);
		check("Second Coffin: Undying twice, then no more", first && second && one.Health <= 0);

		begin(only(Artifact.CrackedHorn));
		one = Put(me, 0, Faction.Frostfang, 5, 10); two = Put(me, 1, Faction.Frostfang, 5, 1);
		Artifacts.Played(one); Artifacts.Played(two);
		check("Cracked Horn: 1 Damage, never the last point", one.Damage == 1 && two.Damage == 0);

		begin(only(Artifact.CaptainsLedger));
		swap();
		one = Put(ai, 0, Faction.Sapphire, 90, 10); foe = Put(me, 0, Faction.Corn, 1, 5);
		foe.TakeDamage(one, 90);
		quietly(() => NationTraits.AfterFight(game, one, foe));
		check("Captain's Ledger: 2 cards for the first Plunder: " + hand(ai), hand(ai) == 2);

		begin(only(Artifact.PracticeMat));
		one = Play("BonePicker", me, 0);
		int floop = one.DetermineFloopCost();
		Artifacts.Flooped(me);
		check("Practice Mat: a free Floop, then " + one.DetermineFloopCost(), floop == 0 && one.DetermineFloopCost() > 0);

		Func<Artifact[], int> bombs = list =>
		{
			begin(list);
			one = Put(me, 1, Faction.Cotton, 5, 10); foe = Put(ai, 1, Faction.Corn, 1, 50);
			quietly(() => NationTraits.AfterFight(game, one, foe));
			return 25 - game.GetHealth(ai);
		};
		int few = bombs(new Artifact[0]), many = bombs(only(Artifact.BombRack));
		check("Bomb Rack: " + few + " -> " + many, many == few + 1);

		begin(only(Artifact.OldWhetstone));
		one = Put(me, 0, Faction.Universal, 5, 10); two = Put(me, 1, Faction.Universal, 5, 10);
		Artifacts.Played(one); Artifacts.Played(two);
		check("Old Whetstone: +3 Attack for the first one only", one.ATK == 8 && two.ATK == 5);

		begin(only(Artifact.DentedHelmet));
		check("Dented Helmet: 10 is 6, then 10", Artifacts.GuardHero(me, 0) == 0 && Artifacts.GuardHero(ai, 10) == 10 && Artifacts.GuardHero(me, 10) == 6 && Artifacts.GuardHero(me, 10) == 10);
		begin(only(Artifact.DentedHelmet));
		check("... 3 is 0", Artifacts.GuardHero(me, 3) == 0);

		begin(only(Artifact.RainBarrel));
		check("Rain Barrel: once", !Artifacts.StopsHunger(ai) && Artifacts.StopsHunger(me) && !Artifacts.StopsHunger(me));

		begin(new[] { Artifact.SpareSaddle, Artifact.MasonsToolbox, Artifact.CarrierPigeon });
		CardForm mount = CardDataManager.Instance.GetCard("Spell_Mount_Raptor"), house = CardDataManager.Instance.GetCard("Building_NC6_Smithy"), spell = CardDataManager.Instance.GetCard("Spell_NC7_Fireball", false) ?? CardDataManager.Instance.GetCards(CardType.Spell).First(c => c.ID.Contains("_NC7_") && c.Cost > 1);
		CardForm banner = GearItem("WarBanner").Form;
		check("Spare Saddle and Mason's Toolbox: 1 less, only for you", mount.DetermineCost(me) == mount.Cost - 1 && house.DetermineCost(me) == house.Cost - 1 && mount.DetermineCost(ai) == mount.Cost && house.DetermineCost(ai) == house.Cost);
		bool free = spell.DetermineCost(me) == 0 && banner.DetermineCost(me) == banner.Cost && spell.DetermineCost(ai) == spell.Cost;
		Artifacts.Paid(me, mount); Artifacts.Paid(me, banner);
		free &= spell.DetermineCost(me) == 0;
		Artifacts.Paid(me, spell);
		check("Carrier Pigeon: the first Spell is free, gear and mounts are none", free && spell.DetermineCost(me) == spell.Cost);

		begin(only(Artifact.ButchersHook));
		foe = Put(ai, 0, Faction.Corn, 1, 5);
		game.SetHealth(me, 20);
		quietly(() => Artifacts.Fallen(game, foe));
		int healed = game.GetHealth(me);
		quietly(() => Artifacts.Fallen(game, Put(me, 0, Faction.Corn, 1, 5)));
		check("Butcher's Hook: heals for the enemy's creatures", healed == 21 && game.GetHealth(me) == 21);
		game.SetHealth(me, 25);
		quietly(() => Artifacts.Fallen(game, foe));
		check("... not above the maximum", game.GetHealth(me) == 25);

		begin(only(Artifact.BlackFlag));
		one = Put(me, 0, Faction.Universal, 5, 10); two = Put(me, 1, Faction.Universal, 5, 2); foe = Put(ai, 0, Faction.Universal, 5, 10);
		check("Black Flag: +3 Attack, -2 Defense, never the last point", one.ATK == 8 && one.DEF == 8 && two.DEF == 1 && foe.ATK == 5 && foe.DEF == 10);

		begin(Enum.GetValues(typeof(Artifact)).Cast<Artifact>().Where(a => a != Artifact.None).ToArray());
		Artifacts.End();
		check("nothing is left after the battle", Put(me, 0, Faction.Universal, 5, 10).ATK == 5 && !Artifacts.Has(side, Artifact.BlackFlag) && spell.DetermineCost(me) == spell.Cost);

		// What the AI expects is what then happens, with every artifact and for every nation; and looking changes nothing.
		int wrong = 0, moved = 0;
		foreach (Artifact artifact in Enum.GetValues(typeof(Artifact)))
			foreach (LandscapeType a in NationExtensions.Nations)
				foreach (LandscapeType b in NationExtensions.Nations)
				{
					if (artifact == Artifact.None) continue;
					begin(only(artifact));
					CreatureScript attacker = Put(me, 1, (Faction)a, 10, 40), target = Put(ai, 2, (Faction)b, 5, 90);
					Put(me, 0, (Faction)a, 1, 40);
					attacker.Damage = 3;
					int expected = BoardForecast.Hit(attacker, target);
					BoardForecast.Score(game, ai);
					if (said.Count > 0) { moved++; report.AppendLine("thinking uses up " + said[0]); }
					target.TakeDamage(attacker, NationTraits.AttackDamage(attacker, target));
					if (target.DamageLastTurn != expected) { wrong++; report.AppendLine(artifact + ", " + a + " hits " + b + ": forecast " + expected + ", real " + target.DamageLastTurn); }
				}
		check("forecast equals the real damage for all 64 matchups and 24 artifacts", wrong == 0 && moved == 0);

		Artifacts.Used -= listen;
		begin(new Artifact[0]);
		Artifacts.End();
		foreach (PlayerType p in new[] { ai, me }) { game.GetHand(p).Clear(); for (int i = 0; i < 4; i++) game.GetLane(p, i).Scripts[0] = null; }
		decks[0] = own[0]; decks[1] = own[1];
		return bad;
	}

	// What comes out of the Forge, on paper and on the board.
	private static int CheckForge(StringBuilder report)
	{
		int bad = 0;
		Action<string, bool> check = (what, ok) => { report.AppendLine((ok ? "OK " : "WRONG ") + what); if (!ok) bad++; };
		GameState game = GameState.Instance;
		PlayerType me = PlayerType.User;
		Func<string, RunCard> card = id => new RunCard(id);
		const string BONE = "Creature_NC4_BonePicker", COOK = "Creature_NC5_CampCook", GEAR = "Spell_Gear_WarBanner";
		Func<RunCard, CreatureScript> stand = c =>
		{
			game.GetLane(me, 0).Scripts[0] = null;
			CardItem item = c.ToCard();
			var script = (CreatureScript)item.Form.InstanceScript();
			script.Data = item; script.Owner = me; script.GameInstance = game; script.CurrentLane = game.GetLane(me, 0);
			script.CurrentLane.Scripts[0] = script;
			Gears.Arrive(script);
			return script;
		};

		CardItem plain = card(BONE).ToCard();
		RunCard veteran = RunRules.Forged(card(BONE), card(BONE));
		CardItem strong = veteran.ToCard();
		check("Veteran: " + plain.ATK + "/" + plain.DEF + " -> " + strong.ATK + "/" + strong.DEF + ", same cost", strong.ATK == plain.ATK + Mathf.CeilToInt(plain.ATK * 0.6f) && strong.DEF == plain.DEF + Mathf.CeilToInt(plain.DEF * 0.6f) && strong.Form.Cost == plain.Form.Cost && strong.Form.Name == "Veteran " + plain.Form.Name);
		check("... the ordinary card stays as it was", card(BONE).ToCard().ATK == plain.ATK && CardDataManager.Instance.GetCard(BONE).Name == plain.Form.Name);
		check("... not twice", RunRules.FusionOf(veteran, card(BONE)) == Fusion.None && RunRules.FusionOf(card(BONE), veteran) == Fusion.None);
		RunCard left = card(BONE), right = card(BONE);
		left.Trained = true; right.Mount = "Spell_Mount_Raptor"; right.Gear = GEAR;
		RunCard both = RunRules.Forged(left, right);
		check("... keeps training, mount and gear of both", both.Trained && both.Mount == right.Mount && both.Gear == GEAR && !left.Veteran);

		RunCard armed = RunRules.Forged(card(BONE), card(GEAR));
		CreatureScript wearer = stand(armed);
		check("Gear: worn on arrival, and named on the card", wearer.Gear == Gear.WarBanner && armed.ToCard().Description.Contains("War Banner"));
		game.GetHand(me).Clear(); game.GetDiscardPile(me).Clear();
		Gears.Drop(wearer);
		check("... never becomes a card", game.GetHand(me).Count == 0 && game.GetDiscardPile(me).Count == 0);
		check("... only one, and gear can't wear gear", RunRules.FusionOf(armed, card("Spell_Gear_VenomFang")) == Fusion.None && RunRules.FusionOf(card(GEAR), card(GEAR)) == Fusion.None && RunRules.FusionOf(card(GEAR), card(BONE)) == Fusion.None);

		RunCard mixed = RunRules.Forged(card(BONE), card(COOK));
		CreatureScript cook = stand(mixed);
		CardForm from = CardDataManager.Instance.GetCard(COOK);
		check("Floop: its own body, the other's skill", cook.ATK == plain.ATK && cook.DEF == plain.DEF && cook.GetType() == from.GetScriptClass() && cook.Data.Form.Faction == plain.Form.Faction && cook.Data.Form.Name == "Reforged " + plain.Form.Name);
		check("... not twice", RunRules.FusionOf(mixed, card("Creature_NC4_BonePicker")) != Fusion.Floop);
		int tried = 0;
		foreach (CardForm a in CardDataManager.Instance.GetCards(CardType.Creature).Where(c => c.Quality == Quality.Standard))
			foreach (CardForm b in CardDataManager.Instance.GetCards(CardType.Creature).Where(c => c.Quality == Quality.Standard))
			{
				if (RunRules.FusionOf(card(a.ID), card(b.ID)) != Fusion.Floop) continue;
				CardItem made = RunRules.Forged(card(a.ID), card(b.ID)).ToCard();
				string rule = CardText.Keywords(a), text = made.Description;
				string floop = new CardItem(b).Description.Split('\n')[0];
				int cost = b.FloopCost + (b.Faction == Faction.Corn && a.Faction != Faction.Corn && b.FloopCost > 0 ? 1 : 0);
				if (text.Split('\n')[0] != floop || text.Contains("<") || (rule.Length > 0 && !text.EndsWith(rule)) || made.Form.FloopCost < 1 || made.Form.GetScriptClass() != b.GetScriptClass() || CardText.Notes(made).Contains("MISSING")) { check("text of " + a.ID + " with the Floop of " + b.ID + ": " + text, false); if (bad > 10) return bad; }
				tried++;
			}
		check(tried + " creatures with the Floop of another read as they should", tried > 5000);

		RunCard odd = card(BONE);
		odd.Floop = "Creature_Gone";
		check("a card that is gone makes the run unusable, not a crash", !odd.IsUsable() && mixed.IsUsable() && both.IsUsable());
		RunCard kept = JsonUtility.FromJson<RunCard>(JsonUtility.ToJson(mixed)), old = JsonUtility.FromJson<RunCard>("{\"Id\":\"" + BONE + "\",\"Trained\":true,\"Mount\":\"\"}");
		check("saved and loaded, also from before the Forge", kept.ToCard().Description == mixed.ToCard().Description && old.ToCard().Form == plain.Form && old.IsUsable());
		string now = JsonUtility.ToJson(RunRules.Begin(LandscapeType.Swamp, 5));
		string then = System.Text.RegularExpressions.Regex.Replace(now, "\"Silver\":.*?\"Dropped\":0,", string.Empty);
		RunState loaded = JsonUtility.FromJson<RunState>(then);
		RunRules.Enter(loaded, loaded.Choices()[0]);
		RunRules.Win(loaded, 30);
		check("an Expedition saved before there was Silver goes on", then != now && loaded.Artifacts.Count == 0 && loaded.Silver == 20 && loaded.Offers.Count == 1);
		game.GetLane(me, 0).Scripts[0] = null;
		return bad;
	}

	// A flavor line without the name of who says it.
	private static string Said(string flavor)
	{
		return flavor.Split(new[] { "\" - " }, StringSplitOptions.None)[0];
	}

	// No other card says the same. A gold card shares the line of its ordinary one.
	private static bool Fresh(Dictionary<string, string> told, string flavor, CardForm card)
	{
		string id = card.ID.Replace("_GL_", "_"), other;
		if (told.TryGetValue(flavor, out other)) return other == id;
		told[flavor] = id;
		return true;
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
		CardForm form = CardDataManager.Instance.GetCard("Creature_NC3_" + id, false) ?? CardDataManager.Instance.GetCard("Creature_NC4_" + id, false) ?? CardDataManager.Instance.GetCard("Creature_NC5_" + id, false);
		var c = (CreatureScript)form.InstanceScript();
		c.Data = new CardItem(form);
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

	// The new effects of the other seven nations: what they do, when they end, and that the AI wants them when they help.
	private static int CheckNations(StringBuilder report)
	{
		int bad = 0;
		Action<string, bool> check = (what, ok) => { report.AppendLine((ok ? "OK " : "WRONG ") + what); if (!ok) bad++; };
		GameState game = GameState.Instance;
		PlayerType ai = PlayerType.Opponent, me = PlayerType.User;
		var stage = new GameObject("stage");
		CWFloopActionManager effects = Stage<CWFloopActionManager>(stage);
		Stage<CWOpponentActionSequencer>(stage);
		CreatureManagerScript models = game.CreatureManager;
		game.CreatureManager = game.CreatureManager ?? stage.AddComponent<CreatureManagerScript>();
		CardItem body = new CardItem(CardDataManager.Instance.GetCard("Creature_NC4_BonePicker", false));
		LandscapeType[] before = Enumerable.Range(0, 4).Select(i => game.GetLane(ai, i).Type).ToArray();
		Action clear = () =>
		{
			for (int i = 0; i < 4; i++) { game.GetLane(ai, i).Scripts[0] = null; game.GetLane(me, i).Scripts[0] = null; }
			foreach (PlayerType side in new[] { ai, me })
			{
				NationTraits.StartTurn(game, side);
				game.UndyingUsed[(int)side] = false;
				game.GetHand(side).Clear();
				game.GetDiscardPile(side).Clear();
				game.SetMagicPoints(side, 6);
			}
			game.SetHealth(25, 25);
		};
		// Pays for the Floop and uses it, as the game does. Hero damage goes on to the hero's health bar, which is not here.
		Action<CreatureScript> use = c =>
		{
			game.AddMagicPoints(c.Owner, -c.DetermineFloopCost(), false);
			CWFloopActionManager.Instant = true;
			try { c.Floop(); } catch (NullReferenceException e) { if (!e.StackTrace.Contains("DealDamage")) throw; }
			CWFloopActionManager.Instant = false;
		};
		Func<string> board = () => string.Join(" ", new[] { ai, me }.SelectMany(side => Enumerable.Range(0, 4).Select(i => game.GetCreature(side, i)))
			.Select(c => c == null ? "-" : c.ATK + "/" + c.Health + c.HasAttacked + c.Flooped + c.Mourning + c.Evading + c.Braced + c.CantAttack).ToArray())
			+ game.GetMagicPoints(ai) + game.GetHand(ai).Count + game.GetHand(me).Count + game.GetDiscardPile(ai).Count + game.DoubleBombs[(int)ai] + game.UndyingUsed[(int)ai];
		Action<string, CreatureScript> wanted = (what, c) =>
		{
			string was = board();
			int now = BoardForecast.Score(game, c.Owner), then = c.CanFloop() ? c.EvaluateAbility() : int.MinValue;
			check("AI wants " + what + " (" + now + " -> " + then + "), and asking changes nothing", c.CanFloop() && then > now && board() == was);
		};

		// Pale Covenant.
		clear();
		CreatureScript one = Play("GraveKnight", ai, 1), two, foe;
		check("Grave Knight needs a grave", !one.CanFloop());
		for (int i = 0; i < 4; i++) game.DiscardCard(ai, body);
		game.DiscardCard(ai, GearItem("WarBanner"));
		wanted("Grave Knight's Attack", one);
		use(one);
		check("... +1 for each of 4 creatures, not for gear: " + one.ATK, one.ATK == 10);

		clear();
		one = Play("Mourner", ai, 1);
		check("Mourner needs somebody to mourn", !one.CanFloop());
		two = Put(ai, 0, Faction.Corn, 3, 4);
		foe = Put(me, 3, Faction.Universal, 9, 60);
		wanted("Mourner to mourn", one);
		Formation.Bury(game, two);
		check("Without the Floop the card is discarded", game.GetDiscardPile(ai).Count == 1 && game.GetHand(ai).Count == 0);
		use(one);
		NationTraits.StartTurn(game, me);
		Formation.Bury(game, two);
		check("With it the card goes to hand", game.GetDiscardPile(ai).Count == 1 && game.GetHand(ai).Count == 1);
		Formation.Bury(game, Put(ai, 3, Faction.Corn, 1, 1));
		check("... but not from two lanes away", game.GetDiscardPile(ai).Count == 2 && game.GetHand(ai).Count == 1);
		NationTraits.StartTurn(game, ai);
		check("Mourning ends when its owner's turn starts", !one.Mourning);

		clear();
		one = Play("CorpseStitcher", ai, 1);
		check("Corpse Stitcher needs a neighbor", !one.CanFloop());
		two = Put(ai, 2, Faction.Corn, 7, 20);
		two.Damage = 9;
		foe = Put(ai, 0, Faction.Corn, 7, 20);
		int asked = one.EvaluateAbility() - BoardForecast.Score(game, ai);
		two.Damage = 19;
		int badly = one.EvaluateAbility() - BoardForecast.Score(game, ai);
		check("AI would rather stitch a badly wounded neighbor (" + asked + " -> " + badly + ")", badly > asked && game.GetCreature(ai, 2) == two && one.ATK == 6);
		two.Damage = 9;
		foe.CurrentLane.Scripts[0] = null;
		use(one);
		check("... half of 7 Attack and of the 11 Defense left: " + one.ATK + "/" + one.DEF, one.ATK == 9 && one.DEF == 23 && game.GetCreature(ai, 2) == null && game.GetDiscardPile(ai).Count == 1);

		clear();
		one = Play("LichAbbot", ai, 1);
		check("Lich Abbot waits until Undying is used", !one.CanFloop());
		game.UndyingUsed[(int)ai] = true;
		Put(ai, 0, Faction.Swamp, 9, 4);
		Put(me, 3, Faction.Universal, 9, 30);
		wanted("Undying again", one);
		use(one);
		check("... and gets it for its own side", !game.UndyingUsed[(int)ai]);

		clear();
		one = Play("ThePaleKing", ai, 1);
		for (int i = 0; i < 4; i++) game.GetLane(ai, i).Type = LandscapeType.Swamp;
		check("The Pale King needs a grave", !one.CanFloop());
		CardItem tyrant = new CardItem(CardDataManager.Instance.GetCard("Creature_NC4_BoneTyrant", false));
		game.DiscardCard(ai, tyrant);
		game.DiscardCard(ai, new CardItem(CardDataManager.Instance.GetCard("Creature_NC4_CalmMonk", false)));
		wanted("the Pale King's guest", one);
		use(one);
		two = game.GetCreature(ai, 0) ?? game.GetCreature(ai, 2);
		check("... Bone Tyrant stands next to him with 1 Defense; the Jade monk can't stand in a Pale lane",
			two != null && two.Data == tyrant && two.Health == 1 && two.ATK == 22 && game.GetDiscardPile(ai).Count == 1 && game.GetCreature(ai, 3) == null);
		Put(ai, 0, Faction.Corn, 1, 1); Put(ai, 2, Faction.Corn, 1, 1);
		game.DiscardCard(ai, tyrant);
		check("No room, no guest", !one.CanFloop());

		// Ivory Sultanate.
		clear();
		one = Play("WaterCarrier", ai, 1);
		Put(ai, 0, Faction.Sand, 1, 5); Put(ai, 2, Faction.Sand, 1, 5); Put(ai, 3, Faction.Corn, 1, 5);
		wanted("water for three", one);
		use(one);
		var bonus = (int[])typeof(GameState).GetField("BonusPoints", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public).GetValue(game);
		check("... 3 Magic Points next turn: " + bonus[(int)ai], bonus[(int)ai] == 3);
		bonus[(int)ai] = 0;

		clear();
		one = Play("TollCollector", ai, 1);
		check("Toll Collector: AI sees it as an even trade", one.CanFloop() && one.EvaluateAbility() == BoardForecast.Score(game, ai));
		use(one);
		check("... 1 from them, 1 for us", game.GetMagicPoints(me) == 5 && bonus[(int)ai] == 1);
		bonus[(int)ai] = 0;
		game.SetMagicPoints(me, 0);
		check("Nothing to take from the poor", !one.CanFloop());

		clear();
		one = Play("HowdahArchers", ai, 1);
		Put(ai, 0, Faction.Sand, 1, 5);
		foe = Put(me, 0, Faction.Universal, 1, 20); two = Put(me, 3, Faction.Universal, 1, 20);
		wanted("a volley", one);
		use(one);
		check("... 2 archers' worth to each", foe.Damage == 2 && two.Damage == 2);

		clear();
		one = Play("CaravanMaster", ai, 1);
		wanted("Caravan Master to spend", one);
		use(one);
		check("... 5 left after the Floop: " + one.ATK + "/" + one.DEF, one.ATK == 12 && one.DEF == 30 && game.GetMagicPoints(ai) == 0 && !one.CanFloop());

		clear();
		one = Play("TheGoldenSultan", ai, 1);
		two = Put(ai, 3, Faction.Sand, 2, 5);
		foe = Put(ai, 0, Faction.Corn, 2, 5);
		game.SetMagicPoints(ai, 4);
		check("The Golden Sultan with 1 left gives nothing", !one.CanFloop());
		game.SetMagicPoints(ai, 8);
		wanted("the Sultan's gift", one);
		use(one);
		check("... 5 left are worth +2/+2, for Ivory only", two.ATK == 4 && two.DEF == 7 && one.ATK == 14 && foe.ATK == 2 && game.GetMagicPoints(ai) == 5);

		// Skybound Order.
		clear();
		one = Play("BombApprentice", ai, 1);
		Put(ai, 0, Faction.Cotton, 1, 5); Put(ai, 2, Faction.Cotton, 1, 5);
		wanted("bombs on the hero", one);
		use(one);
		check("... 3 for three Skybound: " + game.GetHealth(me), game.GetHealth(me) == 22);

		clear();
		one = Play("SmokeFlier", ai, 1);
		foe = Put(me, 2, Faction.Universal, 9, 60);
		wanted("Smoke Flier to evade", one);
		use(one);
		int expected = BoardForecast.Hit(foe, one);
		one.TakeDamage(foe, 9);
		check("... half of 9, rounded up, as the AI expects " + expected, one.Damage == 5 && expected == 5 && !one.CanFloop());
		NationTraits.StartTurn(game, me);
		check("Evading in the opponent's turn too", one.Evading);
		NationTraits.StartTurn(game, ai);
		check("... until its owner's", !one.Evading);

		clear();
		one = Play("DiveBomber", ai, 0);
		foe = Put(me, 0, Faction.Universal, 14, 13);
		wanted("a dive on the far lane", one);
		use(one);
		check("... 13 there, and no attack left", foe.Health == 0 && one.CantAttack && !one.CanFloop());

		clear();
		one = Play("PowderMaster", ai, 1);
		two = Put(ai, 0, Faction.Cotton, 4, 20);
		foe = Put(me, 3, Faction.Universal, 1, 60);
		Put(me, 2, Faction.Universal, 1, 60);
		wanted("double bombs", one);
		use(one);
		try { NationTraits.AfterFight(game, two, foe); } catch (NullReferenceException) { }
		check("... 4 instead of 2: " + game.GetHealth(me), game.GetHealth(me) == 21 && !game.DoubleBombs[(int)me]);
		NationTraits.StartTurn(game, ai);
		check("... for one battle", !game.DoubleBombs[(int)ai]);

		clear();
		one = Play("ThunderPteranodon", ai, 1);
		foe = Put(me, 0, Faction.Universal, 1, 20); two = Put(me, 1, Faction.Universal, 1, 20);
		wanted("thunder", one);
		use(one);
		check("... 3 to the first and to the hero once", foe.Damage == 3 && game.GetHealth(me) == 22);

		// Jade Dynasty.
		var floops = (int[])typeof(GameState).GetField("FloopCountTurn", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public).GetValue(game);
		clear();
		one = Play("RoninDuelist", ai, 1);
		foe = Put(me, 2, Faction.Universal, 6, 4);
		one.ATKMod = -1;
		foe.DEFMod = 6;
		wanted("Ronin Duelist to wait", one);
		use(one);
		check("... half of 8 for whoever comes", Formation.Brace(foe, one) && foe.Damage == 4);

		clear();
		one = Play("DojoMaster", ai, 1);
		two = Play("GallimimusArcher", ai, 0);
		foe = Put(me, 3, Faction.Universal, 5, 30);
		check("Dojo Master: nobody has done anything yet", !one.CanFloop());
		two.Flooped = true;
		wanted("another arrow", one);
		game.SetMagicPoints(ai, 3);
		check("... only with magic for both", one.EvaluateAbility() == int.MinValue);
		use(one);
		check("... and she is ready again", !two.Flooped && !one.CanFloop());

		clear();
		one = Play("BladeDancer", ai, 1);
		foe = Put(me, 2, Faction.Universal, 12, 30);
		wanted("a dance", one);
		use(one);
		check("... at 32", one.ATK == 32);
		NationTraits.StartTurn(game, me);
		check("... once", one.ATK == 16);

		clear();
		one = Play("Grandmaster", ai, 1);
		two = Put(ai, 3, Faction.Corn, 2, 5);
		floops[(int)ai] = 2;
		wanted("the Grandmaster's lesson", one);
		floops[(int)ai]++;
		use(one);
		check("... +3/+3 as the third Floop", one.ATK == 15 && one.DEF == 36 && two.ATK == 5 && two.DEF == 8);

		clear();
		one = Play("JadeShogun", ai, 1);
		foe = Put(me, 0, Faction.Universal, 5, 30);
		floops[(int)ai] = 1;
		wanted("the Shogun's order", one);
		floops[(int)ai]++;
		use(one);
		check("... 6 as the second Floop", foe.Damage == 6);
		floops[(int)ai] = 0;

		// Emerald Collective.
		clear();
		one = Play("FernStalker", ai, 1);
		foe = Put(me, 2, Faction.Universal, 1, 30);
		check("Fern Stalker is still hidden", !one.CanFloop());
		one.ATKMod = 5;
		NationTraits.AttackDamage(one, foe);
		wanted("Fern Stalker to hide", one);
		use(one);
		check("... for a second Ambush", NationTraits.AttackDamage(one, foe) == 12);

		clear();
		one = Play("MotheroftheWood", ai, 1);
		two = Put(ai, 0, Faction.Emerald, 12, 20);
		foe = Put(ai, 3, Faction.Corn, 12, 20);
		Put(me, 3, Faction.Universal, 1, 60); Put(me, 2, Faction.Universal, 1, 60);
		check("Mother of the Wood waits for the first attack", !one.CanFloop());
		one.HasAttacked = two.HasAttacked = foe.HasAttacked = true;
		wanted("everybody to hide", one);
		use(one);
		check("... Emerald only", !one.HasAttacked && !two.HasAttacked && foe.HasAttacked);

		clear();
		one = Play("VineAssassin", ai, 1);
		foe = Put(me, 0, Faction.Universal, 9, 9);
		check("Vine Assassin leaves 9 Defense alone", !one.CanFloop());
		foe.Damage = 1;
		wanted("the kill", one);
		use(one);
		check("... at 8", foe.Health == 0);

		// Frostfang Clans.
		clear();
		one = Play("OathKeeper", ai, 1);
		two = Put(ai, 0, Faction.Frostfang, 8, 20);
		wanted("the oath", one);
		use(one);
		check("... +2 for one cut, and Blood Rage", two.ATK == 10 && two.Damage == 1 && one.ATK == 8 && NationTraits.AttackDamage(two, null) == 15);

		clear();
		one = Play("StormJarl", ai, 1);
		two = Put(ai, 0, Faction.Universal, 8, 20);
		Put(me, 2, Faction.Universal, 1, 60); Put(me, 3, Faction.Universal, 1, 60);
		check("Storm Jarl needs a wound", !one.CanFloop());
		two.Damage = 1;
		wanted("the Jarl's storm", one);
		use(one);
		check("... +4 for the wounded only", two.ATK == 12 && one.ATK == 18);

		// Sapphire Armada.
		clear();
		one = Play("BoardingOfficer", ai, 1);
		foe = Put(me, 2, Faction.Universal, 2, 20);
		wanted("their swords", one);
		use(one);
		check("... no more than they have", foe.ATK == 0 && one.ATK == 11 && !one.CanFloop());

		clear();
		one = Play("PressGangCaptain", ai, 1);
		check("Press Gang Captain: empty hands, nobody to press", !one.CanFloop());
		((Deck[])typeof(GameState).GetField("Decks", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public).GetValue(game))[(int)ai] = new Deck();
		for (int i = 0; i < 5; i++) game.GetDeck(ai).AddCard(body);
		game.GetHand(me).Add(body); game.GetHand(me).Add(body);
		wanted("a card for a card", one);
		use(one);
		check("... one down, one up", game.GetHand(me).Count == 1 && game.GetDiscardPile(me).Count == 1 && game.GetHand(ai).Count == 1);

		clear();
		one = Play("DeckSwabber", ai, 1);
		check("Deck Swabber needs something to throw", !one.CanFloop());
		game.GetHand(ai).Add(body);
		wanted("the trade", one);
		use(one);
		check("... 2 for 1", game.GetHand(ai).Count == 2 && game.GetDiscardPile(ai).Count == 1);

		// Mercenaries.
		clear();
		one = Play("OldCampaigner", ai, 1);
		Put(me, 2, Faction.Universal, 2, 40);
		check("Old Campaigner: mercenaries are no nation", !one.CanFloop());
		Put(ai, 0, Faction.Corn, 2, 9); Put(ai, 2, Faction.Corn, 2, 9); Put(ai, 3, Faction.Sand, 2, 9);
		wanted("the campaigner's stories", one);
		use(one);
		check("... +1 for each of 2 nations: " + one.ATK, one.ATK == 7);

		clear();
		one = Play("BountyHunter", ai, 1);
		check("Bounty Hunter needs a target", !one.CanFloop());
		foe = Put(me, 2, Faction.Universal, 9, 20);
		use(one);
		check("... no kill, no pay", foe.Damage == 3 && game.GetMagicPoints(ai) == 4);
		clear();
		one = Play("BountyHunter", ai, 1);
		foe = Put(me, 2, Faction.Universal, 9, 3, Mount.Rider);
		use(one);
		check("... a rider who gets up is not finished", foe.OnFoot && game.GetMagicPoints(ai) == 4);
		clear();
		one = Play("BountyHunter", ai, 1);
		foe = Put(me, 2, Faction.Universal, 9, 3);
		wanted("the bounty", one);
		use(one);
		check("... and gets 2 for the job", foe.Health <= 0 && game.GetMagicPoints(ai) == 6);

		clear();
		one = Play("EggSmuggler", ai, 1);
		two = Put(ai, 0, Faction.Universal, 9, 12, Mount.Rider);
		Put(ai, 2, Faction.Swamp, 9, 12, Mount.Beast);
		Put(ai, 3, Faction.Corn, 9, 12);
		check("Egg Smuggler: not for the mounted, for beasts or two lanes away", !one.CanFloop());
		two.TakeDamage(null, 12);
		check("... but for a rider who lost his mount", two.OnFoot && one.CanFloop());
		use(one);
		check("... who is back at full strength", !two.OnFoot && two.ATK == 9 && two.Health == 12);
		clear();
		one = Play("EggSmuggler", ai, 1);
		two = Put(ai, 0, Faction.Universal, 9, 12);
		Put(me, 3, Faction.Universal, 9, 40);
		two.Damage = 5;
		wanted("an egg", one);
		use(one);
		check("... mounted, same numbers, wounds stay", Mounts.Ready(two) && two.ATK == 9 && two.Health == 7);
		two.TakeDamage(null, 30);
		check("... and the rider fights on at 3/4", two.OnFoot && two.ATK == 3 && two.Health == 4);
		two.TakeDamage(null, 30);
		check("... once", two.Health <= 0);

		clear();
		one = Play("Turncoat", ai, 1);
		foe = Put(me, 2, Faction.Universal, 9, 30);
		check("Turncoat: nothing to gain from the same Attack", !one.CanFloop());
		foe.ATKMod = 7;
		wanted("the other uniform", one);
		use(one);
		check("... 16 for 9", one.ATK == 16 && foe.ATK == 9);

		clear();
		one = Play("FreeCompanyCaptain", ai, 1);
		check("Free Company Captain needs a nation", !one.CanFloop());
		two = Put(ai, 0, Faction.Corn, 2, 9); foe = Put(ai, 3, Faction.Sand, 2, 9);
		wanted("the company", one);
		use(one);
		check("... +2/+2 for all, herself too", two.ATK == 4 && two.DEF == 11 && foe.ATK == 4 && one.ATK == 13 && one.DEF == 27);

		clear();
		one = Play("UnpaidTyrannosaur", ai, 1);
		check("Unpaid Tyrannosaur needs somebody to be angry at", !one.CanFloop());
		foe = Put(me, 2, Faction.Universal, 9, 25);
		wanted("the wages", one);
		use(one);
		check("... 5 left after the Floop, 10 Damage", foe.Damage == 10 && game.GetMagicPoints(ai) == 0 && !one.CanFloop());

		clear();
		for (int i = 0; i < 4; i++) game.GetLane(ai, i).Type = before[i];
		game.CreatureManager = models;
		typeof(CWFloopActionManager).GetField("g_floopManager", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, null);
		UnityEngine.Object.DestroyImmediate(stage);
		return bad;
	}

	private static LaneBuilding Build(string id, PlayerType side, int lane)
	{
		GameState game = GameState.Instance;
		CardForm form = CardDataManager.Instance.GetCard("Building_NC6_" + id, false);
		var b = (LaneBuilding)form.InstanceScript();
		b.Data = new CardItem(form);
		b.Owner = side; b.GameInstance = game; b.CurrentLane = game.GetLane(side, lane);
		b.CurrentLane.Scripts[1] = b;
		b.OnCardEnterPlay(b);
		return b;
	}

	// Our 36 buildings: what each does, what ends it, and that the AI wants it.
	private static int CheckBuildings(StringBuilder report)
	{
		int bad = 0;
		Action<string, bool> check = (what, ok) => { report.AppendLine((ok ? "OK " : "WRONG ") + what); if (!ok) bad++; };
		GameState game = GameState.Instance;
		PlayerType ai = PlayerType.Opponent, me = PlayerType.User;
		var stage = new GameObject("stage");
		CWFloopActionManager effects = Stage<CWFloopActionManager>(stage);
		Stage<CWOpponentActionSequencer>(stage);
		CWBattleSequenceController battle = Stage<CWBattleSequenceController>(stage);
		CreatureManagerScript models = game.CreatureManager;
		game.CreatureManager = game.CreatureManager ?? stage.AddComponent<CreatureManagerScript>();
		LandscapeType[] before = Enumerable.Range(0, 4).Select(i => game.GetLane(ai, i).Type).ToArray();
		CWFloopActionManager.Instant = true;
		CardItem body = new CardItem(CardDataManager.Instance.GetCard("Creature_NC4_BonePicker", false));
		CardItem coin = GearItem("WarBanner");
		Action clear = () =>
		{
			foreach (PlayerType side in new[] { ai, me })
			{
				for (int i = 0; i < 4; i++) game.GetLane(side, i).Scripts[0] = game.GetLane(side, i).Scripts[1] = null;
				NationTraits.StartTurn(game, side);
				game.UndyingUsed[(int)side] = false;
				game.GetHand(side).Clear();
				game.GetDiscardPile(side).Clear();
				game.SetMagicPoints(side, 6);
			}
			game.SetHealth(25, 25);
			battle.result = string.Empty;
		};
		// The hero's health bar is not here.
		Action<Action> quietly = act => { try { act(); } catch (NullReferenceException e) { if (!e.StackTrace.Contains("DealDamage")) throw; } };
		Action<CreatureScript> arrive = c =>
		{
			for (int i = 0; i < 4; i++) foreach (CardScript s in game.GetLane(c.Owner, i).Scripts) if (s != null) s.OnCardEnterPlay(c);
		};
		Action<CreatureScript> floop = c =>
		{
			game.AddMagicPoints(c.Owner, -c.DetermineFloopCost(), false);
			quietly(c.Floop);
			c.Flooped = true;
			Buildings.AfterFloop(game, c);
		};
		CreatureScript one, two, foe;

		// Any army.
		clear();
		one = Put(ai, 1, Faction.Corn, 5, 10); two = Put(ai, 2, Faction.Corn, 5, 10); foe = Put(me, 2, Faction.Corn, 5, 10);
		Build("Palisade", ai, 1);
		check("Palisade: +6 Defense in its lane only", one.DEF == 16 && one.ATK == 5 && two.DEF == 10 && foe.DEF == 10);
		one.Damage = 12;
		check("... four left", one.Health == 4);
		game.GetLane(ai, 1).GetBuilding().OnCardLeftPlay(game.GetLane(ai, 1).GetBuilding());
		check("... gone while it is torn down", one.DEF == 10 && one.Health == 0);
		Build("Smithy", ai, 1);
		check("Smithy: +3 Attack", one.ATK == 8 && one.DEF == 10);
		one.ATKMod = -20;
		check("... never below 0, and what was lost stays lost", one.ATK == 0 && one.ATK == 0);
		game.GetLane(ai, 1).Scripts[1] = null;
		check("... also without it", one.ATK == 0);
		clear();
		one = Put(ai, 1, Faction.Corn, 5, 10);
		Build("Barracks", ai, 1);
		check("Barracks: +2/+3", one.ATK == 7 && one.DEF == 13);

		clear();
		one = Put(ai, 1, Faction.Corn, 5, 10); one.Damage = 6; two = Put(ai, 2, Faction.Corn, 5, 10); two.Damage = 6;
		LaneBuilding house = Build("FieldHospital", ai, 1);
		house.StartTurn();
		check("Field Hospital: heals 4", one.Damage == 2 && two.Damage == 6);
		clear();
		one = Put(ai, 0, Faction.Corn, 5, 10); two = Put(ai, 1, Faction.Corn, 5, 10); one.Damage = 2; two.Damage = 6;
		Build("GreatInfirmary", ai, 3).StartTurn();
		check("Great Infirmary: everybody 3", one.Damage == 0 && two.Damage == 3);

		clear();
		foe = Put(me, 2, Faction.Universal, 5, 10);
		Build("BallistaTower", ai, 1);
		arrive(Put(ai, 2, Faction.Corn, 5, 10));
		check("Ballista Tower: silent about other lanes", foe.Damage == 0);
		arrive(Put(ai, 1, Faction.Corn, 5, 10));
		check("... deals 4", foe.Damage == 4);

		clear();
		Build("CastleMoat", me, 2);
		game.SetMagicPoints(ai, 9);
		CardForm small = CardDataManager.Instance.GetCard("Creature_NC5_EggSmuggler", false), big = CardDataManager.Instance.GetCard("Creature_NC5_SiegeCrew", false);
		check("Castle Moat: 3 may enter, 4 may not, elsewhere it may", !Buildings.KeepsOut(game.GetLane(ai, 1), small) && Buildings.KeepsOut(game.GetLane(ai, 1), big)
			&& !Buildings.KeepsOut(game.GetLane(ai, 2), big) && !Buildings.KeepsOut(game.GetLane(ai, 1), CardDataManager.Instance.GetCard("Building_NC6_Colosseum", false)));
		check("... nor for its own side", !Buildings.KeepsOut(game.GetLane(me, 2), big));

		clear();
		one = Play("RaptorOutrider", ai, 1); two = Play("RaptorOutrider", ai, 2);
		int full = one.DetermineFloopCost();
		Build("TrainingYard", ai, 1);
		check("Training Yard: 1 less in its lane", one.DetermineFloopCost() == full - 1 && two.DetermineFloopCost() == full);
		Build("ThousandSteps", ai, 3);
		check("Palace of a Thousand Steps: 1 less for all", one.DetermineFloopCost() == full - 2 && two.DetermineFloopCost() == full - 1);
		one = Play("CampCook", ai, 1);
		check("... never below 0", one.DetermineFloopCost() == 0);

		clear();
		game.GetDiscardPile(ai).Add(body);
		house = Build("RansomOffice", ai, 1);
		quietly(() => house.OnCreatureDied(body));
		check("Ransom Office: card in hand, office in the discard pile", game.GetHand(ai).Contains(body) && !game.GetDiscardPile(ai).Contains(body) && game.GetDiscardPile(ai).Contains(house.Data) && !game.LaneHasBuilding(ai, 1));
		clear();
		house = Build("RansomOffice", ai, 1);
		house.OnCreatureDied(body);
		check("... not for a card a Mourner has", game.GetHand(ai).Count == 0 && game.LaneHasBuilding(ai, 1));
		game.GetDiscardPile(ai).Add(body);
		for (int i = 0; i < 7; i++) game.GetHand(ai).Add(coin);
		house.OnCreatureDied(body);
		check("... nor with a full hand", game.GetHand(ai).Count == 7 && game.LaneHasBuilding(ai, 1));

		clear();
		Build("RoyalStables", ai, 1);
		arrive(one = Put(ai, 1, Faction.Corn, 5, 10, Mount.Rider));
		check("Royal Stables: +3/+4 for a rider", one.ATK == 8 && one.DEF == 14);
		arrive(one = Put(ai, 1, Faction.Corn, 5, 10));
		check("... not on foot", one.ATK == 5 && one.DEF == 10);

		clear();
		one = Put(ai, 0, Faction.Corn, 5, 10); two = Put(ai, 3, Faction.Corn, 5, 10);
		Build("BeaconTower", ai, 1).OnCreatureDied(body);
		check("Beacon Tower: +3 for neighbors", one.ATK == 8 && two.ATK == 5);

		clear();
		Put(ai, 0, Faction.Corn, 5, 10); Put(ai, 2, Faction.Sand, 5, 10); Put(ai, 3, Faction.Universal, 5, 10);
		Build("MercenaryCamp", ai, 1);
		arrive(one = Put(ai, 1, Faction.Plains, 5, 10));
		check("Mercenary Camp: 3 nations, +6/+6", one.ATK == 11 && one.DEF == 16);

		clear();
		Build("TaxOffice", ai, 1).StartTurn();
		check("Tax Office: 1 magic", game.GetMagicPoints(ai) == 7);

		clear();
		one = Put(ai, 1, Faction.Universal, 5, 40); foe = Put(me, 2, Faction.Universal, 4, 40); two = Put(ai, 2, Faction.Universal, 5, 40);
		Build("Colosseum", ai, 1);
		check("Colosseum: double both ways, not next door", NationTraits.AttackDamage(one, foe) == 10 && NationTraits.AttackDamage(foe, one) == 8 && NationTraits.AttackDamage(two, null) == 5);
		Build("Colosseum", me, 2);
		check("... two are not four times", NationTraits.AttackDamage(one, foe) == 10);

		// Iron Dominion.
		clear();
		one = Put(ai, 1, Faction.Plains, 5, 10); two = Put(ai, 2, Faction.Plains, 5, 10); foe = Put(ai, 3, Faction.Plains, 5, 10);
		Build("GuardPost", ai, 1);
		check("Guard Post: here and beside", one.DEF == 12 && two.DEF == 12 && foe.DEF == 10);
		Build("GreatKeep", ai, 3);
		check("The Great Keep: +5 for all", one.DEF == 17 && foe.DEF == 15);
		clear();
		one = Put(ai, 1, Faction.Plains, 5, 40); two = Put(ai, 2, Faction.Plains, 5, 40);
		int alone = NationTraits.AttackDamage(two, null);
		Build("Gatehouse", ai, 1);
		check("Gatehouse: counts twice for its neighbor (" + alone + " -> " + NationTraits.AttackDamage(two, null) + ")", NationTraits.AttackDamage(two, null) - alone == alone - 5 && alone > 5);
		clear();
		foe = Put(me, 2, Faction.Universal, 5, 40);
		house = Build("SiegeWorkshop", ai, 1);
		house.StartTurn();
		check("Siege Workshop: 3", foe.Damage == 3);

		// Emerald Collective.
		clear();
		one = Put(ai, 1, Faction.Emerald, 6, 40); foe = Put(me, 2, Faction.Universal, 5, 90);
		int first = NationTraits.AttackDamage(one, foe), second = NationTraits.AttackDamage(one, foe);
		Build("HuntersBlind", ai, 1);
		check("Hunter's Blind: " + first + ", " + second + ", then " + first + " each time", second < first && NationTraits.AttackDamage(one, foe) == first && NationTraits.AttackDamage(one, foe) == first);
		Build("PoisonGarden", ai, 1).StartTurn();
		check("Poison Garden: POISON 3", foe.Poison == 3);

		// Ivory Sultanate.
		clear();
		for (int i = 0; i < 3; i++) Put(ai, i, Faction.Sand, 5, 10);
		NationTraits.StartTurn(game, ai);
		int caravan = game.GetMagicPoints(ai) - 6;
		Build("Caravanserai", ai, 1);
		NationTraits.StartTurn(game, ai);
		check("Caravanserai: " + caravan + " and then " + (game.GetMagicPoints(ai) - 6 - caravan), caravan > 0 && game.GetMagicPoints(ai) - 6 - caravan == caravan + 1);
		clear();
		Build("Caravanserai", ai, 1);
		NationTraits.StartTurn(game, ai);
		check("... nothing without a Caravan", game.GetMagicPoints(ai) == 6);

		// Pale Covenant.
		clear();
		one = Put(ai, 1, Faction.Swamp, 5, 10);
		Build("TidyGraveyard", ai, 1);
		game.GetDiscardPile(ai).AddRange(new[] { body, body, coin });
		check("Tidy Graveyard: +2 for two", one.DEF == 12);
		clear();
		CardItem other = new CardItem(body.Form);
		game.GetDiscardPile(ai).AddRange(new[] { body, coin });
		house = Build("OpenCrypt", ai, 1);
		house.OnCreatureDied(body);
		check("Open Crypt: not the one that was destroyed", game.GetHand(ai).Count == 0);
		game.GetDiscardPile(ai).Add(other);
		house.OnCreatureDied(body);
		check("... another one", game.GetHand(ai).Count == 1 && game.GetHand(ai)[0] == other && game.GetDiscardPile(ai).Count == 2);
		clear();
		for (int i = 0; i < 4; i++) game.GetLane(ai, i).Type = LandscapeType.Swamp;
		house = Build("RoyalTomb", ai, 1);
		house.StartTurn();
		check("Royal Tomb: needs a body", !game.LaneHasCreature(ai, 1));
		game.GetDiscardPile(ai).AddRange(new[] { new CardItem(small), coin });
		house.StartTurn();
		one = game.GetCreature(ai, 1);
		check("... raises it with 1 Defense", one != null && one.Health == 1 && one.Data.Form == small && game.GetDiscardPile(ai).Count == 1);
		game.GetDiscardPile(ai).Add(body);
		house.StartTurn();
		check("... not on top of another", game.GetCreature(ai, 1) == one && game.GetDiscardPile(ai).Count == 2);
		clear();
		for (int i = 0; i < 4; i++) game.GetLane(ai, i).Type = LandscapeType.Corn;
		game.GetDiscardPile(ai).Add(body);
		Build("RoyalTomb", ai, 1).StartTurn();
		check("... nor on another nation's land", !game.LaneHasCreature(ai, 1));

		// Frostfang Clans.
		clear();
		Build("FightingPit", ai, 1);
		arrive(one = Put(ai, 1, Faction.Frostfang, 5, 10));
		check("Fighting Pit: 2 Damage, +3 Attack", one.Damage == 2 && one.ATK == 8);
		clear();
		one = Put(ai, 1, Faction.Frostfang, 5, 40);
		Build("MeadHall", ai, 1);
		one.TakeDamage(null, 8);
		int whole = one.Damage;
		one.TakeDamage(null, 8);
		check("Mead Hall: 8 at first, then 5", whole == 8 && one.Damage == 13);
		one.TakeDamage(null, 2);
		check("... at least 1", one.Damage == 14);

		// Sapphire Armada.
		clear();
		int[] bonus = (int[])typeof(GameState).GetField("BonusPoints", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).GetValue(game);
		bonus[(int)ai] = 0;
		one = Put(ai, 1, Faction.Sapphire, 50, 40); foe = Put(me, 2, Faction.Corn, 5, 10);
		Build("FishMarket", ai, 1);
		foe.TakeDamage(one, 5);
		int early = bonus[(int)ai] + game.GetMagicPoints(ai);
		foe.TakeDamage(one, 50);
		check("Fish Market: 2 magic for a win only", early == 6 && bonus[(int)ai] + game.GetMagicPoints(ai) == 8);
		bonus[(int)ai] = 0;
		clear();
		one = Put(ai, 1, Faction.Sapphire, 5, 40);
		int draws = game.GetCardsInDeck(ai).Count;
		var deckCards = new[] { new CardItem(small), new CardItem(small), new CardItem(small) };
		foreach (CardItem c in deckCards) game.GetCardsInDeck(ai).Add(c);
		Build("SmugglersCove", ai, 1);
		Buildings.AfterHeroHit(one, 0);
		check("Smuggler's Cove: nothing for a miss", game.GetHand(ai).Count == 0);
		Buildings.AfterHeroHit(one, 5);
		check("... a card for a hit", game.GetHand(ai).Count == 1);
		Build("GrandBazaar", ai, 1).StartTurn();
		check("Grand Bazaar: a card", game.GetHand(ai).Count == 2);
		Build("KiteTower", ai, 2);
		arrive(Put(ai, 2, Faction.Cotton, 5, 5));
		check("Kite Tower: a card", game.GetHand(ai).Count == 3 && game.GetCardsInDeck(ai).Count == draws);
		foe = Put(me, 2, Faction.Universal, 5, 40);
		Build("CannonFort", ai, 1).StartTurn();
		check("Cannon Fort: 3 for three cards", foe.Damage == 3);

		// Skybound Order.
		clear();
		one = Put(ai, 1, Faction.Cotton, 5, 40); foe = Put(me, 2, Faction.Universal, 5, 40);
		quietly(() => NationTraits.AfterFight(game, one, foe));
		int plain = 25 - game.GetHealth(me);
		Build("LaunchTower", ai, 1);
		quietly(() => NationTraits.AfterFight(game, one, foe));
		check("Launch Tower: " + plain + " and then " + (25 - game.GetHealth(me) - plain), plain > 0 && 25 - game.GetHealth(me) - plain == plain + 2);
		game.SetHealth(25, 25);
		battle.result = "Crit";
		house = Build("BombFactory", ai, 1);
		quietly(house.StartTurn);
		check("Bomb Factory: 2, whatever happened before", game.GetHealth(me) == 23);

		// Jade Dynasty: together they must not Floop forever.
		clear();
		one = Play("OldCampaigner", ai, 1);
		for (int i = 0; i < 4; i += (i == 0 ? 2 : 1)) Put(ai, i, Faction.Corn, 5, 5);
		Build("MountainDojo", ai, 1);
		check("Mountain Dojo: first Floop", !one.Flooped && one.CanFloop());
		floop(one);
		check("... a second one", !one.Flooped);
		floop(one);
		check("... no third", one.Flooped);
		game.GetLane(ai, 1).GetBuilding().StartTurn(); one.Flooped = false;
		floop(one);
		check("... again next turn", !one.Flooped);
		clear();
		Build("MountainDojo", ai, 0); Build("ThousandSteps", ai, 1); Build("HallOfMasters", ai, 2); Build("TrainingYard", ai, 3);
		for (int i = 0; i < 4; i++) { one = Play(i == 0 ? "CampCook" : "HiredBlade", ai, i); one.ATKMod = 0; Put(me, i, Faction.Universal, 5, 90); }
		two = game.GetCreature(ai, 2);
		int attack = two.ATK, defense = two.DEF, used = 0;
		game.SetMagicPoints(ai, 20);
		for (int round = 0; round < 50; round++)
		{
			one = Enumerable.Range(0, 4).Select(i => game.GetCreature(ai, i)).FirstOrDefault(c => !c.Flooped && game.GetMagicPoints(ai) >= c.DetermineFloopCost());
			if (one == null) break;
			floop(one);
			used++;
		}
		check("Four creatures, a Dojo, a Palace, a Hall and a Yard: " + used + " Floops, not more", used == 5);
		check("Hall of Masters: +1/+1 for each", two.ATK == attack + 5 && two.DEF == defense + 5);

		// The AI wants each of them somewhere, and asking changes nothing. Same board, with and without a creature in the lane.
		foreach (CardForm form in CardDataManager.Instance.GetCards(CardType.Building).Where(c => c.ID.Contains("_NC6_")))
		{
			string told = string.Empty;
			bool wanted = false, same = true;
			for (int variant = 0; variant < 4; variant++)
			{
				clear();
				Faction own = (form.Faction == Faction.Universal) ? Faction.Corn : form.Faction;
				Put(ai, 0, own, 6, 20).Damage = 6;
				Put(ai, 2, own, 6, 20).Damage = 6;
				if (variant % 2 == 0) { Play("RaptorOutrider", ai, 1).Damage = 6; if (own != Faction.Corn) Put(ai, 1, own, 6, 20).Damage = 6; }
				if (variant < 2) Put(me, 2, Faction.Universal, 7, 20);
				Put(me, 1, Faction.Universal, 5, 20);
				game.GetDiscardPile(ai).AddRange(new[] { body, body });
				game.GetHand(ai).AddRange(new[] { coin, coin, coin });
				int now = game.ScoreBoard(), then = new CardItem(form).EvaluateLanePlacement(ai, game.GetLane(ai, 1));
				same &= game.ScoreBoard() == now && !game.LaneHasBuilding(ai, 1);
				wanted |= then > now;
				told += " " + now + ">" + then;
			}
			check("AI wants " + form.Name + ":" + told, wanted && same);
		}

		clear();
		CWFloopActionManager.Instant = false;
		for (int i = 0; i < 4; i++) game.GetLane(ai, i).Type = before[i];
		game.CreatureManager = models;
		typeof(CWFloopActionManager).GetField("g_floopManager", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, null);
		UnityEngine.Object.DestroyImmediate(stage);
		return bad;
	}

	// The original creatures of the nations are gone and everything that named them now finds a new card.
	// Our 36 spells: what each does, that it is only offered when it does something, and that the AI can weigh it without changing anything.
	private static int CheckSpells(StringBuilder report)
	{
		int bad = 0;
		Action<string, bool> check = (what, ok) => { report.AppendLine((ok ? "OK " : "WRONG ") + what); if (!ok) bad++; };
		GameState game = GameState.Instance;
		PlayerType ai = PlayerType.Opponent, me = PlayerType.User;
		var stage = new GameObject("stage");
		CWFloopActionManager effects = Stage<CWFloopActionManager>(stage);
		typeof(CWFloopActionManager).GetField("persistantFX", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(effects, new Dictionary<CardScript, GameObject>());
		typeof(CWFloopActionManager).GetField("persistantContext", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(effects, new Dictionary<CardScript, string>());
		Stage<CWOpponentActionSequencer>(stage);
		CWBattleSequenceController battle = Stage<CWBattleSequenceController>(stage);
		CreatureManagerScript models = game.CreatureManager;
		game.CreatureManager = game.CreatureManager ?? stage.AddComponent<CreatureManagerScript>();
		LandscapeType[] before = Enumerable.Range(0, 4).Select(i => game.GetLane(ai, i).Type).ToArray();
		var decks = (Deck[])typeof(GameState).GetField("Decks", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(game);
		Deck[] own = { decks[0], decks[1] };
		int turn = GameDataScript.GetInstance().Turn;
		GameDataScript.GetInstance().Turn = 6;
		CWFloopActionManager.Instant = true;
		Func<string, CardItem> card = id => new CardItem(CardDataManager.Instance.GetCard(id, false));
		Action<LandscapeType> land = type => { for (int i = 0; i < 4; i++) game.GetLane(ai, i).Type = type; };
		Action clear = () =>
		{
			foreach (PlayerType side in new[] { ai, me })
			{
				for (int i = 0; i < 4; i++) game.GetLane(side, i).Scripts[0] = game.GetLane(side, i).Scripts[1] = null;
				NationTraits.StartTurn(game, side);
				game.UndyingUsed[(int)side] = false;
				game.FallenSince[(int)side] = 0;
				game.GetHand(side).Clear();
				game.GetDiscardPile(side).Clear();
				game.ResetCasting(side);
				game.SetFlatFloopCost(side, -1);
				game.SetMagicPoints(side, 6);
			}
			decks[0] = new Deck(); decks[1] = new Deck();
			game.SetHealth(25, 25);
			battle.result = string.Empty;
			land(LandscapeType.Corn);
		};
		// Everything a spell could touch, as text.
		Func<string> snapshot = () =>
		{
			var all = new StringBuilder();
			foreach (PlayerType side in new[] { me, ai })
			{
				all.Append(game.GetHealth(side) + "/" + game.GetMagicPoints(side) + "/" + game.GetFlatFloopCost(side) + "/" + game.GetFloopCostMod(side) + "/" + game.FormedUp[(int)side] + "/" + game.FallenSince[(int)side] + "/" + game.UndyingUsed[(int)side] + "/" + game.IsCastingEnabled(side, CardType.Creature)
					+ " hand " + string.Join(",", game.GetHand(side).Select(c => c.Form.ID).ToArray()) + " deck " + string.Join(",", game.GetDeck(side).GetCards().Select(c => c.Form.ID).ToArray()) + " pile " + string.Join(",", game.GetDiscardPile(side).Select(c => c.Form.ID).ToArray()));
				for (int i = 0; i < 4; i++)
				{
					CreatureScript c = game.GetLane(side, i).GetCreature();
					all.Append(" | " + (game.GetLane(side, i).HasBuilding() ? "B" : string.Empty) + (c == null ? "-" : c.GetHashCode() + ":" + c.CurrentLane.Index + ":" + c.ATKMod + ":" + c.DEFMod + ":" + c.Damage + ":" + c.Poison + ":" + c.HasAttacked + c.CantAttack + c.Flooped + c.OnFoot));
				}
			}
			return all.ToString();
		};
		string played = string.Empty;
		// GameState.CastSpell without the screen, by the AI, who first looks at what it would be worth.
		Func<string, bool> offered = id => card("Spell_NC7_" + id).Form.CanPlay(ai, -1);
		Func<string, bool> cast = id =>
		{
			CardItem item = card("Spell_NC7_" + id);
			game.GetHand(ai).Add(item);
			string was = snapshot();
			if (!item.Form.CanPlay(ai, -1)) { check(id + " can't be played", false); return false; }
			int worth = item.EvaluateLanePlacement(ai, null);
			if (snapshot() != was) { check(id + " changes the board while the AI thinks\n  " + was + "\n  " + snapshot(), false); return false; }
			if (worth < -2000) check(id + " is worth " + worth, false);
			game.AddMagicPoints(ai, -item.Form.DetermineCost(ai), false);
			game.GetHand(ai).Remove(item);
			game.DiscardCard(ai, item);
			var spell = (SpellScript)item.Form.InstanceScript();
			spell.Owner = ai; spell.Data = item; spell.GameInstance = game;
			// The hero's health bar and the player's hand are not on this stage.
			try { spell.Cast(); } catch (NullReferenceException e) { if (!e.StackTrace.Contains("DealDamage") && !e.StackTrace.Contains("PlaceCardInHand")) throw; }
			played += id + " ";
			return true;
		};
		// The rest of it is the hand on the screen.
		GameDataScript data = game.GameData;
		game.GameData = GameDataScript.GetInstance();
		Action<PlayerType> endTurn = side => { try { game.EndTurn(side); } catch (NullReferenceException) { if (side != me) throw; } };
		CreatureScript one, two, foe, other;
		Action four = () =>
		{
			clear();
			one = Put(ai, 1, Faction.Corn, 5, 10); two = Put(ai, 2, Faction.Corn, 4, 12); foe = Put(me, 2, Faction.Corn, 6, 9); other = Put(me, 1, Faction.Corn, 3, 7);
		};
		one = two = foe = other = null;

		clear();
		check("no spell for an empty board but those for cards", CardDataManager.Instance.GetCards(CardType.Spell).Where(c => c.ID.Contains("_NC7_") && c.CanPlay(ai, -1)).Select(c => c.ScriptName).OrderBy(n => n).SequenceEqual(new[] { "CutTheBridge" }));

		clear();
		one = Put(ai, 0, Faction.Corn, 5, 10); foe = Put(me, 0, Faction.Corn, 6, 9);
		cast("ForcedMarch");
		check("Forced March: to the lane next to it", game.GetLane(ai, 1).GetCreature() == one && one.CurrentLane.Index == 1 && !game.GetLane(ai, 0).HasCreature());
		clear();
		for (int i = 0; i < 4; i++) Put(ai, i, Faction.Corn, 1, 1);
		check("... not when every lane is full", !offered("ForcedMarch") && !offered("Tailwind"));

		four();
		one.Damage = 9;
		one.GearCard = GearItem("WarBanner");
		cast("Retreat");
		check("Retreat: back in hand, gear too", game.GetLanes(ai).Count(l => l.HasCreature()) == 1 && game.GetHand(ai).Count >= 1);

		clear();
		one = Put(ai, 1, Faction.Corn, 5, 10);
		game.GetHand(ai).Add(card("Creature_NC5_CampCook"));
		check("Sell the Silver: the AI wants something to spend it on", !offered("SellTheSilver"));
		game.GetHand(ai).Add(card("Creature_NC5_CampCook"));
		CardItem silver = card("Spell_NC7_SellTheSilver");
		var seller = (SpellScript)silver.Form.InstanceScript();
		seller.Owner = ai; seller.Data = silver; seller.GameInstance = game;
		seller.Cast();
		check("... hand gone, 4 Magic Points", game.GetHand(ai).Count == 0 && game.GetDiscardPile(ai).Count == 2 && game.GetMagicPoints(ai) == 10);
		played += "SellTheSilver ";

		clear();
		one = Put(ai, 1, Faction.Corn, 1, 1);
		game.SetMagicPoints(ai, 2);
		check("Early Retirement: not for nothing", !offered("EarlyRetirement"));
		game.GetHand(ai).Add(card("Creature_NC5_UnpaidTyrannosaur"));
		cast("EarlyRetirement");
		check("... destroyed for 4 Magic Points", one.Health == 0 && game.GetMagicPoints(ai) == 5);
		clear();
		game.SetMagicPoints(ai, 2);
		game.GetHand(ai).Add(card("Creature_NC5_UnpaidTyrannosaur"));
		one = Put(ai, 1, Faction.Swamp, 1, 5);
		cast("EarlyRetirement");
		check("... and Undying still works", one.Health == 1 && game.UndyingUsed[(int)ai]);

		four();
		cast("BoilingOil");
		check("Boiling Oil: 4 Damage to one", foe.Damage + other.Damage == 4 && one.Damage + two.Damage == 0);
		four();
		cast("ArrowStorm");
		check("Arrow Storm: 2 to each of them", foe.Damage == 2 && other.Damage == 2 && one.Damage + two.Damage == 0);
		four();
		cast("SmallMeteor");
		check("Small Meteor: 6 to everybody", new[] { one, two, foe, other }.All(c => c.Damage == 6));

		four();
		check("The King's Surgeon: nobody is hurt", !offered("KingsSurgeon"));
		two.Damage = 11;
		cast("KingsSurgeon");
		check("... heals 10", two.Damage == 1);

		four();
		cast("SackOfBees");
		check("Sack of Bees: one of them cannot attack", foe.CantAttack != other.CantAttack && !one.CantAttack);
		endTurn(me);
		check("... until its next turn is over", !foe.CantAttack && !other.CantAttack);

		clear();
		one = Put(ai, 1, Faction.Corn, 3, 10);
		one.Damage = 6;
		cast("BorrowedArmor");
		check("Borrowed Armor: 3/10 becomes 10/3 and lives", one.ATK == 10 && one.DEF == 3 && one.Health == 1);
		Build("Palisade", ai, 1);
		Build("Smithy", ai, 1);
		cast("BorrowedArmor");
		check("... with a building, too: " + one.ATK + "/" + one.DEF, one.ATK == 3 && one.DEF == 13);

		clear();
		for (int i = 0; i < 3; i++) { game.GetHand(ai).Add(card("Creature_NC5_CampCook")); game.GetDeck(ai).AddCard(card("Creature_NC5_HiredBlade")); }
		cast("ChangeOfPlans");
		check("Change of Plans: five new cards", game.GetHand(ai).Count == 5 && game.GetDeck(ai).CardCount() == 1 && game.GetDiscardPile(ai).Count == 1);

		clear();
		game.DiscardCard(ai, card("Creature_NC5_CampCook"));
		game.DiscardCard(ai, card("Spell_NC7_DiggingParty"));
		game.DiscardCard(ai, GearItem("WarBanner"));
		check("Digging Party: not another one, no gear, no creature", !offered("DiggingParty"));
		game.DiscardCard(ai, card("Building_NC6_Smithy"));
		cast("DiggingParty");
		check("... digs up a building", game.GetHand(ai).Single().Form.ID == "Building_NC6_Smithy" && game.GetDiscardPile(ai).Count == 4);

		four();
		check("Battering Ram: nothing to ram", !offered("BatteringRam"));
		Build("Smithy", me, 2);
		check("(the Smithy works)", foe.ATK == 9);
		cast("BatteringRam");
		check("... one building less", !game.GetLane(me, 2).HasBuilding() && foe.ATK == 6 && game.GetDiscardPile(me).Count == 1);

		four();
		cast("WarDrums");
		check("War Drums: +3 Attack", one.ATK == 8 && two.ATK == 7 && foe.ATK == 6);
		NationTraits.StartTurn(game, me);
		check("... for this turn", one.ATK == 5 && two.ATK == 4);

		four();
		game.GetHand(me).Add(card("Creature_NC5_CampCook"));
		check("(the other side can play creatures)", card("Creature_NC5_CampCook").Form.CanPlay(me, 0));
		cast("CutTheBridge");
		check("Cut the Bridge: no creatures, but buildings", !card("Creature_NC5_CampCook").Form.CanPlay(me, 0) && card("Building_NC6_Smithy").Form.CanPlay(me, 0) && !offered("CutTheBridge"));
		endTurn(me);
		check("... for one turn", card("Creature_NC5_CampCook").Form.CanPlay(me, 0) || game.GetMagicPoints(me) < 1);

		Func<string, int, CreatureScript> real = (id, lane) =>
		{
			CardItem item = card("Creature_" + id);
			var c = (CreatureScript)item.Form.InstanceScript();
			c.Data = item; c.Owner = ai; c.GameInstance = game; c.CurrentLane = game.GetLane(ai, lane);
			return (CreatureScript)(c.CurrentLane.Scripts[0] = c);
		};
		clear();
		foe = Put(me, 2, Faction.Corn, 6, 30); other = Put(me, 1, Faction.Corn, 3, 30);
		one = real("NC5_HiredBlade", 1); two = real("NC5_HiredBlade", 2);
		check("Double Rations: nobody has eaten yet", !offered("DoubleRations") && !offered("MastersLesson"));
		one.Flooped = two.Flooped = true;
		game.SetMagicPoints(ai, 10);
		int seen = card("Spell_NC7_DoubleRations").EvaluateLanePlacement(ai, null);
		cast("DoubleRations");
		check("... both ready again, and worth " + seen, !one.Flooped && !two.Flooped);
		one.Flooped = two.Flooped = true;
		cast("MastersLesson");
		check("Master's Lesson: one of them", one.Flooped != two.Flooped);
		one.Flooped = two.Flooped = false;
		game.SetMagicPoints(ai, 10);
		cast("PerfectMorning");
		check("Perfect Morning: free Floops", one.DetermineFloopCost() == 0 && two.DetermineFloopCost() == 0 && !offered("PerfectMorning"));
		endTurn(ai);
		check("... for this turn", one.DetermineFloopCost() > 0);

		four();
		cast("KingsAssassin");
		check("The King's Assassin: the stronger one falls", foe.Health == 0 && other.Health == 7);
		clear();
		foe = Put(me, 2, Faction.Corn, 9, 12, Mount.Rider);
		cast("KingsAssassin");
		check("... or loses the mount", foe.Health == 4 && foe.OnFoot);

		// Nations.
		four();
		check("a nation's spell needs its land", !offered("EveryoneDigs") && offered("ForcedMarch"));
		game.GetLane(ai, 3).Type = LandscapeType.Plains;
		check("... one lane of it, wherever it is dropped", offered("EveryoneDigs") && card("Spell_NC7_EveryoneDigs").Form.CanPlay(ai, 0));
		land(LandscapeType.Plains);
		cast("EveryoneDigs");
		check("Everyone Digs: +4 Defense", one.DEF == 14 && two.DEF == 16 && foe.DEF == 9);
		four(); land(LandscapeType.Plains);
		check("Requisition Form: no building in the deck", !offered("RequisitionForm"));
		game.GetDeck(ai).AddCard(card("Creature_NC5_CampCook"));
		game.GetDeck(ai).AddCard(card("Building_NC6_Smithy"));
		cast("RequisitionForm");
		check("... it arrives", game.GetHand(ai).Single().Form.ID == "Building_NC6_Smithy" && game.GetDeck(ai).CardCount() == 1);
		int hit = BoardForecast.Hit(foe, one);
		cast("FormUp");
		check("Form Up: 2 less Damage", BoardForecast.Hit(foe, one) == hit - Formation.COVER && card("Spell_NC7_FormUp").Val1 == Formation.COVER && !offered("FormUp"));
		one.TakeDamage(null, 5);
		two.TakeDamage(null, 1);
		check("... never less than 1", one.Damage == 3 && two.Damage == 1);
		NationTraits.StartTurn(game, me);
		check("... through the other side's turn", game.FormedUp[(int)ai]);
		NationTraits.StartTurn(game, ai);
		one.TakeDamage(null, 5);
		check("... and no longer", one.Damage == 8);

		four(); land(LandscapeType.Emerald);
		foe.Poison = 1;
		cast("PoisonedWell");
		check("Poisoned Well: everybody over there", foe.Poison == Gears.Poison(1, 2) && other.Poison == 2 && one.Poison == 0);
		clear(); land(LandscapeType.Emerald);
		one = Put(ai, 1, Faction.Emerald, 9, 10); two = Put(ai, 2, Faction.Corn, 9, 10); foe = Put(me, 2, Faction.Universal, 1, 30);
		check("Back into the Trees: nobody has shown up yet", !offered("BackIntoTheTrees"));
		one.HasAttacked = two.HasAttacked = true;
		cast("BackIntoTheTrees");
		check("... Emerald creatures hide again", !one.HasAttacked && two.HasAttacked);

		four(); land(LandscapeType.Sand);
		check("Collect the Tolls: the AI wants something to spend it on", !offered("CollectTheTolls"));
		game.SetMagicPoints(ai, 4);
		game.GetHand(ai).Add(card("Creature_NC5_UnpaidTyrannosaur"));
		cast("CollectTheTolls");
		check("... 1 for each creature", game.GetMagicPoints(ai) == 5);
		four(); land(LandscapeType.Sand);
		cast("GenerousOffer");
		check("Generous Offer: back to its owner's hand", game.GetLanes(me).Count(l => l.HasCreature()) == 1 && game.GetHand(me).Count == 1);
		for (int i = 0; i < 6; i++) game.GetHand(me).Add(card("Creature_NC5_CampCook"));
		cast("GenerousOffer");
		check("... or to the discard pile when that is full", !game.GetLanes(me).Any(l => l.HasCreature()) && game.GetHand(me).Count == 7 && game.GetDiscardPile(me).Count == 1);

		clear(); land(LandscapeType.Swamp);
		game.DiscardCard(ai, card("Building_NC6_Smithy"));
		check("Wake-up Call: nobody sleeps", !offered("WakeUpCall") && !offered("OpenGraves"));
		game.DiscardCard(ai, card("Creature_NC5_CampCook"));
		game.DiscardCard(ai, card("Creature_NC4_BoneTyrant"));
		cast("WakeUpCall");
		check("... the biggest gets up", game.GetHand(ai).Single().Form.ID == "Creature_NC4_BoneTyrant");
		game.DiscardCard(ai, card("Creature_NC4_BonePicker"));
		game.DiscardCard(ai, card("Creature_NC4_JadeShogun"));
		Put(ai, 0, Faction.Swamp, 1, 1);
		game.SetMagicPoints(ai, 6);
		cast("OpenGraves");
		check("Night of the Open Graves: two of three, on their land, with 1 Defense", game.GetLanes(ai).Count(l => l.HasCreature()) == 3 && game.GetLanes(ai).Where(l => l.HasCreature()).All(l => l.GetCreature().Health == 1) && game.GetDiscardPile(ai).Any(c => c.Form.ID == "Creature_NC4_JadeShogun"));

		clear(); land(LandscapeType.Swamp);
		one = Put(ai, 1, Faction.Corn, 1, 1); two = Put(ai, 2, Faction.Corn, 8, 2); foe = Put(me, 2, Faction.Corn, 12, 8);
		cast("BlackCandle");
		check("Black Candle: one burns, one gets its Attack", one.Health == 1 && two.Health == 0 && foe.Health == 0);

		four(); land(LandscapeType.Frostfang);
		cast("SpicedMead");
		check("Spiced Mead: 2 Damage and +3 Attack", one.Damage == 2 && two.Damage == 2 && one.ATK == 8 && two.ATK == 7 && foe.Damage == 0);
		four(); land(LandscapeType.Frostfang);
		check("Ax-Throwing Contest: nobody is hurt", !offered("AxThrowingContest"));
		one.Damage = 1;
		cast("AxThrowingContest");
		check("... 3 to whoever stands across", one.Enemy.Damage == 3 && two.Enemy.Damage == 0);

		four(); land(LandscapeType.Sapphire);
		for (int i = 0; i < 4; i++) game.GetDeck(ai).AddCard(card("Creature_NC5_CampCook"));
		check("Message in a Bottle: nobody was lost", !offered("MessageInABottle"));
		Formation.Bury(game, one); Formation.Bury(game, foe);
		cast("MessageInABottle");
		check("... a card for each", game.GetHand(ai).Count == 2 && game.FallenSince[(int)me] == 2);
		endTurn(ai);
		check("... since your last turn", !offered("MessageInABottle") && game.FallenSince[(int)me] == 2);
		four(); land(LandscapeType.Sapphire);
		check("Boarding Party: an empty hand", !offered("BoardingParty"));
		game.GetHand(me).Add(card("Creature_NC5_CampCook"));
		cast("BoardingParty");
		check("... changes ships", game.GetHand(me).Count == 0 && game.GetHand(ai).Count == 1);
		check("Broadside: works with a card in hand", offered("Broadside"));
		game.GetHand(ai).Add(card("Creature_NC5_CampCook"));
		cast("Broadside");
		check("... 1 for each of two cards", foe.Damage == 2 && other.Damage == 2 && one.Damage == 0);

		clear(); land(LandscapeType.Cotton);
		one = Put(ai, 0, Faction.Corn, 5, 10); foe = Put(me, 0, Faction.Corn, 6, 9);
		game.SetHealth(1, 25);
		cast("Tailwind");
		check("Tailwind: anywhere, with +3 Attack", one.CurrentLane.Index != 0 && one.CurrentLane.GetCreature() == one && one.ATK == 8);
		NationTraits.StartTurn(game, me);
		check("... for this turn", one.ATK == 5);
		four(); land(LandscapeType.Cotton);
		cast("DropEverything");
		check("Drop Everything: 2 for each creature", game.GetHealth(me) == 21);

		List<CardForm> all36 = CardDataManager.Instance.GetCards(CardType.Spell).Where(c => c.ID.Contains("_NC7_")).ToList();
		check("36 spells, all tried here", all36.Count == 36 && all36.All(c => played.Contains(c.ScriptName + " ")));
		check("... seventeen for any army", all36.Count(c => c.Faction == Faction.Universal) == 17);
		string shows = File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Blueprints/db_FloopActions.json"));
		check("... each with something to see " + string.Join(", ", all36.Where(c => Resources.Load("Particles/" + ((SpellCard)c).ParticleName) == null).Select(c => c.ScriptName + " lacks " + ((SpellCard)c).ParticleName).ToArray()),
			all36.All(c => shows.Contains("\"FloopActionID\":\"" + c.ScriptVizName + "\"") && Resources.Load("Particles/" + ((SpellCard)c).ParticleName) != null));
		check("52 spells, all ours", CardDataManager.Instance.GetCards(CardType.Spell).Count == 52);
		int gone = 0;
		foreach (Dictionary<string, object> row in SQUtils.ReadJSONData("db_Spells.json"))
		{
			string id = (string)row["ID"];
			if (id.Contains("_NC") || id.Contains("_Gear_") || id.Contains("_Mount_")) continue;
			CardForm now = CardDataManager.Instance.GetCard(id, false);
			if (CardSwap.IsReplaced(id) && now != null && now.ID.Contains("_NC7_") && now.Faction == Faction.Universal && Math.Abs(now.Cost - int.Parse(row["Cost"].ToString())) <= 1) gone++;
			else check(id + " becomes " + (now == null ? "nothing" : now.ID), false);
		}
		check("48 original spells replaced: " + gone, gone == 48);

		clear();
		CWFloopActionManager.Instant = false;
		decks[0] = own[0]; decks[1] = own[1];
		GameDataScript.GetInstance().Turn = turn;
		typeof(CWFloopActionManager).GetField("g_floopManager", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, null);
		for (int i = 0; i < 4; i++) game.GetLane(ai, i).Type = before[i];
		game.CreatureManager = models;
		game.GameData = data;
		UnityEngine.Object.DestroyImmediate(stage);
		return bad;
	}

	private static int CheckSwap(StringBuilder report)
	{
		int bad = 0, replaced = 0;
		Action<string, bool> check = (what, ok) => { report.AppendLine((ok ? "OK " : "WRONG ") + what); if (!ok) bad++; };
		List<CardForm> listed = CardDataManager.Instance.GetCards(CardType.Creature);
		foreach (LandscapeType nation in NationExtensions.Nations)
		{
			List<CardForm> own = listed.Where(c => (int)c.Faction == (int)nation).ToList();
			string strays = string.Join(", ", own.Where(c => !c.ID.Contains("_NC")).Select(c => c.ID).ToArray());
			string costs = string.Join(string.Empty, own.Where(c => c.Quality == Quality.Standard).Select(c => c.Cost).OrderBy(c => c).Select(c => c.ToString()).ToArray());
			check(nation.NationName() + " has twelve creatures of its own, and in gold, costs " + costs + " " + strays,
				strays.Length == 0 && costs == "111222334455" && own.Count(c => c.Quality == Quality.Gold) == 12 && own.Count == 24);
		}
		foreach (Dictionary<string, object> row in SQUtils.ReadJSONData("db_Creatures.json"))
		{
			string id = (string)row["ID"];
			if (!CardSwap.IsReplaced(id)) continue;
			replaced++;
			CardForm now = CardDataManager.Instance.GetCard(id, false);
			int cost = int.Parse(row["Cost"].ToString());
			if (now == null || !now.ID.Contains("_NC") || (cost > 0 && now.Cost != cost) || (now.Quality == Quality.Standard) != ((string)row["Quality"] == "Standard" || (string)row["Quality"] == "FionnaCake")) check(id + " becomes " + (now == null ? "nothing" : now.ID), false);
		}
		check("341 original cards replaced: " + replaced, replaced == 341);
		List<CardForm> hired = listed.Where(c => c.Faction == Faction.Universal).ToList();
		check("twelve mercenaries, and in gold, no original left", hired.Count == 24 && hired.All(c => c.ID.Contains("_NC5_")) && hired.Count(c => c.Quality == Quality.Gold) == 12
			&& string.Join(string.Empty, hired.Where(c => c.Quality == Quality.Standard).Select(c => c.Cost).OrderBy(c => c).Select(c => c.ToString()).ToArray()) == "111222334455");

		int houses = 0;
		foreach (Dictionary<string, object> row in SQUtils.ReadJSONData("db_Buildings.json"))
		{
			string id = (string)row["ID"];
			if (id.Contains("_NC")) continue;
			CardForm now = CardDataManager.Instance.GetCard(id, false);
			if (CardSwap.IsReplaced(id) && now != null && now.ID.Contains("_NC") && now.Type == CardType.Building && now.Faction == Faction.Universal) houses++;
			else check(id + " becomes " + (now == null ? "nothing" : now.ID), false);
		}
		check("27 original buildings replaced: " + houses, houses == 27);
		check("38 buildings, all ours", CardDataManager.Instance.GetCards(CardType.Building).Count == 38 && CardDataManager.Instance.GetCards(CardType.Building).All(c => c.ID.Contains("_NC")));

		var recipes = FusionManager.Instance.Load();
		while (recipes.MoveNext()) { }
		check(FusionManager.Instance.recipes.Count + " recipes, none asks for its own card", FusionManager.Instance.recipes.Count > 50 && FusionManager.Instance.recipes.All(r => r.Value.ingredients.All(part => part.Form != r.Key)));

		check("the crafting tutorial finds its recipe", FusionManager.Instance.GetRecipe(CardDataManager.Instance.GetCard("Creature_CareCrow")) != null);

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
		var told = new Dictionary<string, string>();     // each flavor line and the card that has it
		foreach (CardForm form in CardDataManager.Instance.GetCards())
		{
			string flavor = CardText.Flavor(form);
			if (CardText.Notes(new CardItem(form)).Contains("MISSING")) check("missing text in the notes of " + form.ID, false);
			if (!form.ID.Contains("_NC") && form.Gear == Gear.None && form.Steed == global::Steed.None) continue;
			string folder = (form.Type == CardType.Creature) ? "Creatures/" + form.Faction.VisualBase() : (form.Type == CardType.Building) ? "Buildings" : "Spells";
			if (Resources.Load<Texture>("Textures/CardArt/" + folder + "/" + form.SpriteName) == null) check("picture of " + form.ID + " in " + folder, false);
			if (form.Type == CardType.Creature && Resources.Load<GameObject>("Summons/" + ((CreatureCard)form).ObjectName) == null) check("model of " + form.ID, false);
			if (form.Type == CardType.Building && (Resources.Load<GameObject>("Building/" + ((BuildingCard)form).ObjectName) == null || form.GetScriptClass() == null)) check("model or effect of " + form.ID, false);
			if (form.Type == CardType.Creature && !IsNewFloop(form)) check("floop of " + form.ID, false);
			string text = new CardItem(form).Description.Split('\n')[0];
			string slip = banned.FirstOrDefault(word => System.Text.RegularExpressions.Regex.IsMatch(text, "\\b" + word + "\\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
			if (slip == null && text.EndsWith(".") && text.Length <= 110 && flavor.Length > 0 && Said(flavor).Split(' ').Length <= 18 && Fresh(told, flavor, form)) written++;
			else check("writing rules: " + form.ID + ": " + text + " / " + flavor, false);
		}
		check("306 new cards follow the writing rules (" + written + ")", written == 306);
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
		check("84 cards with riders, 8 with beasts: " + riders + ", " + beasts, riders == 84 && beasts == 8);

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
		check("Beasts can't ride", !Mounts.CanRide(CardDataManager.Instance.GetCard("Creature_NC4_BoneRaptor")) && Mounts.CanRide(CardDataManager.Instance.GetCard("Creature_NC_TideCaptain", false) ?? c.Data.Form));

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

		CardForm jade = CardDataManager.Instance.GetCard("Creature_NC4_RiceFieldGuard");
		same("Discipline: Rice Field Guard's floop, 2 in the data", jade.FloopCost, 1);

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
