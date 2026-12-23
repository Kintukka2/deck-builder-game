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
