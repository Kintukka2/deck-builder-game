using System;
using System.IO;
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
		bad += CheckForecast(report);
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

	private static CreatureScript Put(PlayerType side, int lane, Faction nation, int atk, int def, Mount mount = Mount.None)
	{
		GameState game = GameState.Instance;
		var card = new CreatureCard { ID = "check", Name = "check", Faction = nation, BaseATK = atk, BaseDEF = def, Type = CardType.Creature, Mount = mount };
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
			if (card.Mount != Mount.None && !card.RawDescription.Contains(Mounts.Describe(card.Mount))) check("text on " + card.ID, false);
		}
		check("18 cards with riders, 10 with beasts: " + riders + ", " + beasts, riders == 18 && beasts == 10);
		return bad;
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
