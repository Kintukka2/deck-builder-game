using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// The pages of the Expedition where Silver is spent, the Paymaster and the Forge, and the choice of an artifact.
public partial class RunScreen
{
	private static void Say(Transform root, string text, float x, float y, float width, float height, int size = 22)
	{
		RunWidgets.Sign(root, text, x, y, width, height, size, Color.white);
	}

	// ---- an elite's treasure ----

	private void ShowArtifacts(RunOffer offer)
	{
		Transform root = NewPage("Artifacts", offer.Title, true);
		for (int i = 0; i < offer.Artifacts.Count; i++)
		{
			Artifact artifact = offer.Artifacts[i];
			Image card = RunWidgets.ArtifactCard(root, "Take " + i, artifact, (i - (offer.Artifacts.Count - 1) / 2f) * 350f, 12f, 1.12f, () =>
			{
				RunRules.Choose(Run, artifact);
				RunWidgets.Play("Artifact");
				Next();
			});
			card.gameObject.AddComponent<RunReveal>().Delay = 0.1f + i * 0.15f;
		}
		RunWidgets.Push(root, "Skip", "Skip", 0f, -290f, 220f, 60f, RunWidgets.Faded, () => { RunRules.Choose(Run, Artifact.None); Next(); });
	}

	// ---- the Paymaster ----

	private void ShowPaymaster()
	{
		Transform root = NewPage("Paymaster", "Paymaster: spend your Silver", true);
		RunWidgets.Icon(root, "Paymaster", -458f, 12f, 400f);
		if (Run.Stock.Count == 0)
		{
			Image sold = RunWidgets.Window(root, "Sold", 3f, 26f, 560f, 372f);
			Say(sold.transform, "Every visitor can buy one artifact.\n\nThe Paymaster has packed the other one away.", 0f, 0f, 430f, 200f, 24);
		}
		for (int i = 0; i < Run.Stock.Count; i++)
		{
			Artifact artifact = Run.Stock[i];
			bool rich = Run.Silver >= RunRules.ARTIFACT_PRICE;
			float x = -141f + i * 288f;
			Image card = RunWidgets.ArtifactCard(root, "Buy " + i, artifact, x, 26f, 0.96f, !rich ? (System.Action)null : () =>
			{
				RunRules.Buy(Run, artifact);
				RunWidgets.Play("Silver");
				Next();
			});
			RunWidgets.Price(root, RunRules.ARTIFACT_PRICE, x, -194f, rich);
			Dim(card, rich);
		}
		bool can = RunRules.CanDrop(Run);
		string text = (Run.Deck.Count <= RunRules.SMALLEST_DECK) ? "An army needs at least " + RunRules.SMALLEST_DECK + " cards."
			: "One card leaves your army for good.\n\nThe price goes up every time.";
		Button drop = RunWidgets.Choice(root, "Drop", "Tray_DiscardCount", "Drop a card", text, 451f, 26f, 290f, 384f, () =>
		{
			if (RunRules.CanDrop(Run))
			{
				ShowDeck("Which card leaves your army?", null, null, card =>
				{
					RunRules.Drop(Run, card);
					RunWidgets.Play("Silver");
					Next();
				});
			}
		});
		RunWidgets.Price(root, RunRules.DropPrice(Run), 451f, -194f, Run.Silver >= RunRules.DropPrice(Run));
		Dim(drop.GetComponent<Image>(), can);
		RunWidgets.BigPush(root, "Leave", "March on", 0f, -290f, 200f, () => { RunRules.Leave(Run); Next(); });
	}

	private static void Dim(Image card, bool bright)
	{
		if (!bright)
		{
			card.gameObject.AddComponent<CanvasGroup>().alpha = 0.7f;
		}
	}

	// ---- the Forge ----

	private const float SLOT = 0.86f;
	private const float SLOTS_Y = 158f;

	// A workbench: the army lies below, and every card that is clicked goes into the first empty place.
	private void ShowForge(RunCard first, RunCard second)
	{
		Transform root = NewPage("Forge", "Forge: make one card out of two", true);
		RunWidgets.Icon(root, "Smith", -498f, 128f, 300f);
		Slot(root, "First", first, -256f, "A creature", () => ShowForge(second, null));
		RunWidgets.Sign(root, "+", -138f, SLOTS_Y, 60f, 70f, 60, RunWidgets.Gold);
		Slot(root, "Second", second, -20f, (first == null) ? "Its twin, gear or another creature" : "What fits?", () => ShowForge(first, null));
		RunWidgets.Sign(root, "=", 98f, SLOTS_Y, 60f, 70f, 60, RunWidgets.Gold);
		bool ready = first != null && second != null, rich = Run.Silver >= RunRules.FORGE_PRICE;
		RunCard made = ready ? RunRules.Forged(first, second) : null;
		Slot(root, "Result", made, 216f, "The new card", null);
		Say(root, ready ? Explain(first, second) : "Two of the same creature make a Veteran. Gear joins a creature for good.\nTwo different creatures make the first one with the Floop of the second.", -20f, -1f, 650f, 46f, 20);
		if (ready && RunRules.FusionOf(second, first) != Fusion.None && first.Id != second.Id)
		{
			RunWidgets.Push(root, "Swap", "Swap", 474f, 48f, 120f, 46f, RunWidgets.Moss, () => ShowForge(second, first));
		}
		if (ready && rich)
		{
			RunWidgets.BigPush(root, "Forge it", "Forge", 474f, 170f, 220f, () =>
			{
				RunCard result = RunRules.Forge(Run, first, second);
				Run.Save();
				ShowForged(first, second, result);
			});
		}
		else
		{
			Say(root, rich ? "Choose two cards from your army." : "You need " + RunRules.FORGE_PRICE + " Silver.", 474f, 170f, 230f, 90f, 24);
		}
		RunWidgets.Price(root, RunRules.FORGE_PRICE, 474f, 100f, rich);
		ShowBench(root, first, second);
		RunWidgets.Push(root, "Leave", "March on", 0f, -330f, 200f, 50f, RunWidgets.Faded, () => { RunRules.Leave(Run); Next(); });
	}

	private static string Explain(RunCard first, RunCard second)
	{
		string body = CardDataManager.Instance.GetCard(first.Id).Name, part = second.ToCard().Form.Name;
		switch (RunRules.FusionOf(first, second))
		{
		case Fusion.Veteran:
			return "One " + body + " with 60% more Attack and Defense, for the same Magic Points.";
		case Fusion.Gear:
			return body + " wears the " + part + " in every battle. It never leaves.";
		default:
			return body + " keeps its Attack, Defense and trait, and gets the Floop of " + part + ".";
		}
	}

	private static void Slot(Transform root, string name, RunCard card, float x, string hint, System.Action clear)
	{
		if (card != null)
		{
			RunWidgets.Card(root, name, card.ToCard(), x, SLOTS_Y, SLOT, clear);
			return;
		}
		Vector2 size = RunWidgets.CardSize * SLOT;
		Image empty = RunWidgets.Panel(root, name, "EmptyCardSlot", x, SLOTS_Y, size.x, size.y, new Color(0f, 0f, 0f, 0.35f));
		empty.color = new Color(0.36f, 0.3f, 0.26f, 0.95f);
		empty.raycastTarget = false;
		RunWidgets.Sign(empty.transform, hint, 0f, 0f, size.x - 44f, 120f, 20, new Color(0.9f, 0.86f, 0.78f));
	}

	// The army in small, with the cards that don't fit greyed out. The pointer makes one big.
	private void ShowBench(Transform root, RunCard first, RunCard second)
	{
		List<RunCard> cards = Run.Deck.OrderBy(card => CardDataManager.Instance.GetCard(card.Id).Type).ThenBy(card => CardDataManager.Instance.GetCard(card.Id).Cost).ThenBy(card => card.Id).ToList();
		int rows = (cards.Count > 9) ? 2 : 1, columns = Mathf.CeilToInt(cards.Count / (float)rows);
		float scale = Mathf.Min((rows == 1) ? 0.72f : 0.47f, 1200f / columns / (RunWidgets.CardSize.x + 14f));
		float stepX = (RunWidgets.CardSize.x + 14f) * scale, stepY = (RunWidgets.CardSize.y + 10f) * scale;
		for (int i = 0; i < cards.Count; i++)
		{
			RunCard card = cards[i];
			bool taken = card == first || card == second;
			bool fits = !taken && ((first == null) ? RunRules.CanForge(Run, card) : (second == null && Fits(first, card)));
			CardItem item = card.ToCard();
			Image face = RunWidgets.Card(root, "Card " + i, item, (i % columns - (columns - 1) / 2f) * stepX, -167f + ((rows - 1) / 2f - i / columns) * stepY, scale, !fits ? (System.Action)null : () => Place(first, card));
			face.GetComponent<RunNotes>().Enlarge = item;
			face.gameObject.AddComponent<CanvasGroup>().alpha = taken ? 0.12f : (fits ? 1f : 0.35f);
		}
	}

	private static bool Fits(RunCard first, RunCard card)
	{
		return RunRules.FusionOf(first, card) != Fusion.None || RunRules.FusionOf(card, first) != Fusion.None;
	}

	private void Place(RunCard first, RunCard card)
	{
		if (first == null)
		{
			ShowForge(card, null);
		}
		// Gear clicked first is still the second half.
		else if (RunRules.FusionOf(first, card) != Fusion.None)
		{
			ShowForge(first, card);
		}
		else
		{
			ShowForge(card, first);
		}
	}

	// The two cards run into each other, and one comes out.
	private void ShowForged(RunCard first, RunCard second, RunCard made)
	{
		const float CRASH = 0.75f;
		Transform root = NewPage("Forged", "A new card for your army", true);
		RunWidgets.Icon(root, "Smith", -434f, 10f, 400f);
		Image burst = RunWidgets.Icon(root, "Fistogoldcard", 60f, 20f, 660f);
		if (burst != null)
		{
			burst.color = new Color(1f, 0.72f, 0.25f, 0.5f);
			burst.gameObject.AddComponent<RunTurn>();
			burst.gameObject.AddComponent<RunReveal>().Delay = CRASH;
		}
		foreach (float side in new[] { -1f, 1f })
		{
			RunCard half = (side < 0f) ? first : second;
			Image card = RunWidgets.Card(root, "Half", half.ToCard(), 60f + side * 330f, 20f, 1.2f, null);
			Destroy(card.GetComponent<RunNotes>());
			card.raycastTarget = false;
			RunCrash crash = card.gameObject.AddComponent<RunCrash>();
			crash.To = 60f;
			crash.Time = CRASH;
		}
		Image result = RunWidgets.Card(root, "Result", made.ToCard(), 60f, 20f, 1.55f, null);
		result.gameObject.AddComponent<RunReveal>().Delay = CRASH;
		RunSparks sparks = RunWidgets.Area(root, "Sparks", 60f, 20f, 0f, 0f).gameObject.AddComponent<RunSparks>();
		sparks.Delay = CRASH;
		RunWidgets.Play("Hammer");
		RunWidgets.BigPush(root, "Done", "March on", 60f, -290f, 200f, Next);
	}
}

// Half of a new card: pulls back, runs into the other half and is gone.
public class RunCrash : MonoBehaviour
{
	public float To;
	public float Time;

	private float age;
	private float from;

	private void Start()
	{
		from = ((RectTransform)transform).anchoredPosition.x;
	}

	private void Update()
	{
		age += UnityEngine.Time.unscaledDeltaTime;
		float t = Mathf.Clamp01(age / Time);
		// A step back first, like a hammer.
		float way = t * t * (2.2f * t - 1.2f);
		RectTransform spot = (RectTransform)transform;
		spot.anchoredPosition = new Vector2(Mathf.LerpUnclamped(from, To, way), spot.anchoredPosition.y);
		spot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sign(from - To) * 9f * (1f - t));
		if (t >= 1f)
		{
			Destroy(gameObject);
		}
	}
}

// Sparks that fly up from the anvil and fall.
public class RunSparks : MonoBehaviour
{
	private const int COUNT = 34;
	private const float LIFE = 1.3f;
	private const float FALL = 900f;

	public float Delay;

	private readonly List<RectTransform> sparks = new List<RectTransform>();
	private readonly List<Vector2> speeds = new List<Vector2>();
	private float age;

	private void Update()
	{
		age += Time.unscaledDeltaTime;
		if (age < Delay)
		{
			return;
		}
		if (sparks.Count == 0)
		{
			RunWidgets.Play("Forged");
			for (int i = 0; i < COUNT; i++)
			{
				Color color = Color.Lerp(new Color(1f, 0.95f, 0.65f), new Color(1f, 0.5f, 0.1f), Random.value);
				float size = Random.Range(7f, 17f);
				Image spark = RunWidgets.Box(transform, "Spark", 0f, 0f, size, size, color, true);
				spark.raycastTarget = false;
				sparks.Add(spark.rectTransform);
				float way = Random.Range(0f, 2f * Mathf.PI);
				speeds.Add(new Vector2(Mathf.Cos(way), Mathf.Sin(way) + 0.5f) * Random.Range(260f, 720f));
			}
		}
		float t = age - Delay;
		for (int i = 0; i < sparks.Count; i++)
		{
			sparks[i].anchoredPosition = speeds[i] * t + new Vector2(0f, -FALL / 2f * t * t);
			sparks[i].localScale = Vector3.one * Mathf.Clamp01(1f - t / LIFE);
		}
		if (t > LIFE)
		{
			Destroy(gameObject);
		}
	}
}
