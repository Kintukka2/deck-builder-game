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
				if (form != null && form.Faction == nation) count++;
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
}
