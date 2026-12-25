using System.Collections;
using UnityEngine;

// Prototype helper: gives the player one of each new-nation card if they own none of them,
// so decks from all eight nations can be built straight away. Remove once cards are earned properly.
public class NationStarterPack : MonoBehaviour
{
	private const string PREFIX = "Creature_NC_";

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
		Destroy(gameObject);
	}

	private static bool CWQuestLoadMissing()
	{
		return PlayerInfoScript.GetInstance() == null || PlayerInfoScript.GetInstance().DeckManager == null || FindFirstObjectByType<CWQuestLoad>(FindObjectsInactive.Include) == null;
	}

	private static void Give(PlayerInfoScript info)
	{
		if (info.DeckManager.Inventory.Exists(card => card.Form.ID.StartsWith(PREFIX)))
		{
			return;
		}
		foreach (CardForm form in CardDataManager.Instance.GetCards())
		{
			if (form.ID.StartsWith(PREFIX))
			{
				info.DeckManager.AddCard(new CardItem(form));
			}
		}
		info.Save();
	}
}
