using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// Original cards that our own cards have replaced. The game no longer knows the old ones: they are not loaded, and
// CardDataManager.GetCard answers with the new card wherever an old name is still written (enemy decks, quests,
// chests, recipes, saves). The next save then holds the new name. One list per nation as its set is finished.
public static class CardSwap
{
	private const string PREFIX = "Creature_";
	private const string GOLD = "Creature_GL_";

	// New card: the old ones it replaces, of the same cost. Their gold versions become its gold version.
	private static readonly Dictionary<string, string> Iron = new Dictionary<string, string>
	{
		{ "NC3_ShieldSquire", "AngelEye CoolDog" },
		{ "NC3_WallCrossbowman", "GrapeSlimey ManowarElf" },
		{ "NC3_Quartermaster", "Poultrygeist" },
		{ "NC3_IronPikeman", "Axey" },
		{ "NC3_FieldSurgeon", "AncientScholar" },
		{ "NC3_WallCaptain", "DragonClaw" },
		{ "NC3_TriceratopsBreacher", "CowGhost WizardElf" },
		{ "NC3_DrillSergeant", "Ghost PunkCat" },
		{ "NC3_BannerKnight", "ElfMarauder StruzanJinn" },
		{ "NC3_RoyalGuard", "DragonFoot GhostHag" },
		{ "NC3_TyrannosaurKnight", "ElfChief" },
		{ "NC3_MarshaloftheWall", "DiamondDan EmbarrassingBard KnightOfObesity" }
	};

	// Old holiday and Obsidian editions become gold cards.
	private static readonly Dictionary<string, string> IronSpecials = new Dictionary<string, string>
	{
		{ "NC3_FieldSurgeon", "XMAS_BlueSlimey" },
		{ "NC3_WallCaptain", "XMAS_SnowPlain" },
		{ "NC3_BannerKnight", "HW_DjiniGhost GL_DjiniGhost" },
		{ "NC3_TyrannosaurKnight", "HW_MadameSeota VampGhost BL_TimmyMagicEyes BL_CameraDude" },
		{ "NC3_MarshaloftheWall", "BL_InfiniteFigure" }
	};

	private static readonly Dictionary<string, string> Replaced = Build();

	private static Dictionary<string, string> Build()
	{
		var all = new Dictionary<string, string>();
		foreach (KeyValuePair<string, string> row in Iron)
		{
			foreach (string old in row.Value.Split(' '))
			{
				all.Add(PREFIX + old, PREFIX + row.Key);
				all.Add(GOLD + old, GOLD + row.Key);
			}
		}
		foreach (KeyValuePair<string, string> row in IronSpecials)
		{
			foreach (string old in row.Value.Split(' '))
			{
				all.Add(PREFIX + old, GOLD + row.Key);
			}
		}
		return all;
	}

	public static bool IsReplaced(string id)
	{
		return Replaced.ContainsKey(id);
	}

	public static string Current(string id)
	{
		string now;
		return (id != null && Replaced.TryGetValue(id, out now)) ? now : id;
	}

	// Two old cards can have become the same new one, which may put too many copies in a deck. The extra ones become
	// another new card of the same nation and quality, as close in cost as possible.
	public static void Settle(IEnumerable<Deck> decks)
	{
		int most = ParametersManager.Instance.Max_Duplicates_In_Deck;
		List<CardForm> fresh = null;
		foreach (Deck deck in decks)
		{
			foreach (IGrouping<CardForm, CardItem> copies in deck.GetCards().GroupBy(card => card.Form).ToList())
			{
				if (copies.Count() <= most || !Replaced.ContainsValue(copies.Key.ID))
				{
					continue;
				}
				fresh = fresh ?? Replaced.Values.Distinct().Select(id => CardDataManager.Instance.GetCard(id, false)).Where(form => form != null).ToList();
				foreach (CardItem extra in copies.Skip(most).ToList())
				{
					CardForm other = fresh.Where(form => form.Faction == copies.Key.Faction && form.Quality == copies.Key.Quality && deck.GetCards().Count(card => card.Form == form) < most)
						.OrderBy(form => Math.Abs(form.Cost - copies.Key.Cost)).ThenBy(form => form.ID, StringComparer.Ordinal).FirstOrDefault();
					if (other != null)
					{
						extra.Form = other;
					}
				}
			}
		}
	}

	// The game's own backup is renewed at every start. This one is made once, before any old card in a save is replaced,
	// and never touched again.
	public static void KeepOldSave(string path, string contents)
	{
		string copy = Path.Combine(Path.GetDirectoryName(path), "game.before-new-cards.json");
		if (!string.IsNullOrEmpty(contents) && !File.Exists(copy) && File.Exists(path) && Replaced.Keys.Any(id => contents.Contains("\"" + id + "\"")))
		{
			File.Copy(path, copy);
		}
	}
}
