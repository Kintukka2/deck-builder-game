using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public enum RunChestTier
{
	Supply,
	War,
	Royal
}

[Serializable]
public class RunChest
{
	public RunChestTier Tier;
	public LandscapeType Nation;
	public int Seed;            // what is inside is decided when the run ends, not when it is opened
}

// What stays after an Expedition: wins per nation and the chests brought home. Opening a chest is the only
// moment a run touches the player's collection. A lost run earns a chest too, like Slay the Spire's unlocks.
[Serializable]
public class RunRecord
{
	public int[] Wins = new int[16];        // by LandscapeType
	public List<RunChest> Chests = new List<RunChest>();

	private static RunRecord current;

	public static RunRecord Current
	{
		get { return current = current ?? Load(); }
	}

	private static string FilePath
	{
		get { return Path.Combine(Application.persistentDataPath, "expedition-record.json"); }
	}

	private static RunRecord Load()
	{
		try
		{
			RunRecord record = File.Exists(FilePath) ? JsonUtility.FromJson<RunRecord>(File.ReadAllText(FilePath)) : null;
			return record ?? new RunRecord();
		}
		catch (Exception e)
		{
			UnityEngine.Debug.LogWarning("The expedition record can't be read: " + e.Message);
			return new RunRecord();
		}
	}

	private void Save()
	{
		string fresh = FilePath + ".new";
		File.WriteAllText(fresh, JsonUtility.ToJson(this));
		File.Copy(fresh, FilePath, true);
		File.Delete(fresh);
	}

	// Call once when a run ends. Does nothing for a run that goes on.
	public static void Finish(RunState run)
	{
		if (run.End == RunEnd.None)
		{
			return;
		}
		if (run.End == RunEnd.Won)
		{
			Current.Wins[(int)run.Nation]++;
		}
		RunChest chest = RunRules.ChestFor(run);
		if (chest != null)
		{
			Current.Chests.Add(chest);
		}
		Current.Save();
	}

	// The game doesn't let you play with more cards than the box holds, so a chest waits until its cards fit.
	public static bool Fits(RunChest chest)
	{
		PlayerInfoScript info = PlayerInfoScript.GetInstance();
		return info.DeckManager.CardCount() + RunRules.CardsIn(chest).Count <= info.MaxInventory;
	}

	// Puts the contents in the collection. Returns the cards, and the commander if there was a new one.
	public static List<CardItem> Open(RunChest chest, out LeaderItem commander)
	{
		if (!Fits(chest) || !Current.Chests.Remove(chest))
		{
			throw new InvalidOperationException("this chest can't be opened");
		}
		Current.Save();
		PlayerInfoScript info = PlayerInfoScript.GetInstance();
		List<CardItem> cards = RunRules.CardsIn(chest).ConvertAll(id => new CardItem(CardDataManager.Instance.GetCard(id)));
		cards.ForEach(info.DeckManager.AddCard);
		commander = (chest.Tier == RunChestTier.Royal) ? LeaderManager.Instance.AddNewLeaderIfUnique(RunRules.CommanderOf(chest.Nation)) : null;
		info.Save();
		return cards;
	}
}
