using System.Collections;
using UnityEngine;

// Prototype helper: gives the player one of each of our own cards, set by set, if they
// own none of that set, so decks with them can be built straight away. Remove once cards are earned properly.
public class NationStarterPack : MonoBehaviour
{
	private static readonly string[] Prefixes = { "Creature_NC_", "Spell_Gear_", "Creature_NC2_", "Building_NC2_", "Spell_NC2_" };

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Create()
	{
		DontDestroyOnLoad(new GameObject("NationStarterPack", typeof(NationStarterPack)));
	}

	private IEnumerator Start()
	{
		// The main menu only exists once the player's save and all card data are loaded.
		while (CWQuestLoadMissing() || !CardDataManager.Instance.Loaded || PlayerInfoScript.GetInstance().GetSelectedDeck() == null)
		{
			yield return new WaitForSeconds(0.5f);
		}
		Give(PlayerInfoScript.GetInstance());
		OpenBox(PlayerInfoScript.GetInstance());
		Destroy(gameObject);
	}

	// The card box starts at the port's largest size instead of growing for gems.
	private static void OpenBox(PlayerInfoScript info)
	{
		if (info.MaxInventory < CardBoxManager.Instance.MaxBoxCapacity)
		{
			info.MaxInventory = CardBoxManager.Instance.MaxBoxCapacity;
			info.Save();
		}
	}

	private static bool CWQuestLoadMissing()
	{
		return PlayerInfoScript.GetInstance() == null || PlayerInfoScript.GetInstance().DeckManager == null || FindFirstObjectByType<CWQuestLoad>(FindObjectsInactive.Include) == null;
	}

	private static void Give(PlayerInfoScript info)
	{
		foreach (string prefix in Prefixes)
		{
			if (info.DeckManager.Inventory.Exists(card => card.Form.ID.StartsWith(prefix)))
			{
				continue;
			}
			foreach (CardForm form in CardDataManager.Instance.GetCards())
			{
				if (form.ID.StartsWith(prefix))
				{
					info.DeckManager.AddCard(new CardItem(form));
				}
			}
			info.Save();
		}
	}
}
