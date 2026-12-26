using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public enum RunStop
{
	Battle,
	Elite,
	Armory,
	Camp,
	Boss,
	Stable,
	Paymaster,
	Forge           // new kinds go last: saved runs store the number
}

public enum RunEnd
{
	None,
	Won,
	Lost,
	GaveUp
}

[Serializable]
public class RunCard
{
	public string Id;
	public bool Trained;
	public string Mount;        // the mount card a Stablemaster gave it for good
	public bool Veteran;        // from the Forge: two of the same creature in one
	public string Gear;         // from the Forge: the gear it wears in every battle
	public string Floop;        // from the Forge: the creature whose Floop it has now

	public RunCard()
	{
	}

	public RunCard(string id)
	{
		Id = id;
	}

	public CardItem ToCard()
	{
		CardForm form = CardDataManager.Instance.GetCard(Id);
		if (Veteran || !string.IsNullOrEmpty(Floop))
		{
			// Changed on a copy: the other cards like it stay as they are.
			form = form.Copy();
			form.Name = (Veteran ? "Veteran " : "Reforged ") + form.Name;
			if (Veteran)
			{
				form.BaseATK += RunRules.VeteranBonus(form.BaseATK);
				form.BaseDEF += RunRules.VeteranBonus(form.BaseDEF);
			}
			if (!string.IsNullOrEmpty(Floop))
			{
				NationTraits.BorrowFloop(form, CardDataManager.Instance.GetCard(Floop));
			}
		}
		return new CardItem(form) { Trained = Trained, Saddled = Find(Mount), Riveted = Find(Gear), Recruit = this, IsNew = false };
	}

	private static CardForm Find(string id)
	{
		return string.IsNullOrEmpty(id) ? null : CardDataManager.Instance.GetCard(id);
	}

	// Every card it is made of still exists.
	public bool IsUsable()
	{
		return new[] { Id, Mount, Gear, Floop }.All(id => string.IsNullOrEmpty(id) || CardDataManager.Instance.GetCard(id, false) != null);
	}

	public RunCard Copy()
	{
		return (RunCard)MemberwiseClone();
	}
}

// One stop on the map. Next holds the numbers of the stops a path leads to.
[Serializable]
public class RunNode
{
	public int Row;
	public int Column;
	public RunStop Stop;
	public LandscapeType Enemy = LandscapeType.None;
	public List<int> Next = new List<int>();

	public bool IsFight
	{
		get { return Stop == RunStop.Battle || Stop == RunStop.Elite || Stop == RunStop.Boss; }
	}
}

// "Pick one of these", waiting for the player's choice: cards or artifacts.
[Serializable]
public class RunOffer
{
	public string Title;
	public bool Stable;         // mounts, that can also be given to a creature for good
	public List<string> Cards = new List<string>();
	public List<Artifact> Artifacts = new List<Artifact>();
	public int SkipPay;         // Silver for taking none
}

// Everything about the run in progress. Saved in its own file: nothing here touches the player's
// collection, coins or campaign progress. The rules are in RunRules, the map in RunMap.
[Serializable]
public class RunState
{
	public int Seed;
	public LandscapeType Nation;
	public int Health;
	public int MaxHealth;
	public List<RunCard> Deck = new List<RunCard>();
	public List<RunNode> Map = new List<RunNode>();
	public int At = -1;                 // the stop the player is on, -1 before the first
	public bool Busy;                   // that stop isn't finished: a fight to win, or a camp, Paymaster or Forge to leave
	public List<int> Visited = new List<int>();
	public List<RunOffer> Offers = new List<RunOffer>();
	public int FightsWon;
	public int Silver;                  // only for this run: the player's coins are never touched
	public int Earned;                  // the last Silver that came in, shown once
	public List<Artifact> Artifacts = new List<Artifact>();
	public List<Artifact> Stock = new List<Artifact>();     // what the Paymaster has on the table
	public int Dropped;                 // cards the Paymaster has taken out of the army: the next one costs more
	public int RareLuck;                // grows with every reward that had no rare card
	public RunEnd End;

	public static RunState Current { get; set; }

	private static string FilePath
	{
		get { return Path.Combine(Application.persistentDataPath, "expedition.json"); }
	}

	// The run on disk, or null when there is none or it can't be read.
	public static RunState Load()
	{
		try
		{
			RunState run = File.Exists(FilePath) ? JsonUtility.FromJson<RunState>(File.ReadAllText(FilePath)) : null;
			return (run != null && run.IsUsable()) ? run : null;
		}
		catch (Exception e)
		{
			UnityEngine.Debug.LogWarning("The saved expedition can't be read: " + e.Message);
			return null;
		}
	}

	public void Save()
	{
		// Written next to the old file first, so a crash can't leave half a run.
		string fresh = FilePath + ".new";
		File.WriteAllText(fresh, JsonUtility.ToJson(this));
		File.Copy(fresh, FilePath, true);
		File.Delete(fresh);
	}

	public static void Forget()
	{
		Current = null;
		File.Delete(FilePath);
	}

	// A card may have been renamed or removed since the run was saved.
	private bool IsUsable()
	{
		return Map.Count > 0 && At < Map.Count && Deck.Count > 0
			&& Deck.TrueForAll(card => card.IsUsable()) && Artifacts.TrueForAll(global::Artifacts.Exists) && Stock.TrueForAll(global::Artifacts.Exists)
			&& Offers.TrueForAll(offer => offer.Cards.TrueForAll(id => CardDataManager.Instance.GetCard(id, false) != null) && offer.Artifacts.TrueForAll(global::Artifacts.Exists));
	}

	public RunNode Here
	{
		get { return (At < 0) ? null : Map[At]; }
	}

	// The stops the player can go to now. An unfinished stop has to be finished first.
	public List<int> Choices()
	{
		if (End != RunEnd.None || Offers.Count > 0)
		{
			return new List<int>();
		}
		if (Busy)
		{
			return new List<int> { At };
		}
		if (At >= 0)
		{
			return Here.Next;
		}
		return Map.FindAll(node => node.Row == 0).ConvertAll(node => Map.IndexOf(node));
	}
}
