using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Cards print only the name of a keyword. This says what it means, with the card's flavor text, in a box
// beside an enlarged card. How to write all of it: docs/card-text.md.
public static class CardText
{
	private const string GEAR = "Worn by one of your creatures. Returns to your hand when that creature is destroyed.";
	private const string MOUNT = "Played on one of your creatures. When the mount is destroyed, its rider fights on with a third of its Attack and Defense.";
	private const string MOUNTED = "A creature with a mount. When the mount is destroyed, its rider fights on with a third of its Attack and Defense.";
	private const string POISON = "Poisoned creatures take this much Damage each turn, and then the Poison drops by 1.";

	private const string VETERAN = "Two of the same creature, forged into one. It has 60% more Attack and Defense.";

	// "AMBUSH, MOUNTED": the line under a creature's Floop.
	public static string Keywords(CardForm card)
	{
		// A beast fights on instead of Undying.
		var words = new[] { (card.Mount == Mount.Beast) ? string.Empty : NationTraits.Name(card.Faction), (card.Mount == Mount.None) ? string.Empty : "Mounted" };
		return string.Join(", ", words.Where(word => word.Length > 0).ToArray()).ToUpper();
	}

	// Gold cards share the text of the standard ones.
	public static string Flavor(CardForm card)
	{
		string key = "!!FLAVOR_" + card.ID.Replace("_GL_", "_").ToUpper(), text = KFFLocalization.Get(key);
		return (string.IsNullOrEmpty(text) || text.Contains(key)) ? string.Empty : text;
	}

	// Everything there is to say about a card besides what is printed on it.
	public static string Notes(CardItem card)
	{
		var notes = new List<string>();
		CardForm form = card.Form;
		if (form.Type == CardType.Creature)
		{
			if (form.Mount != Mount.Beast)
			{
				Add(notes, NationTraits.Name(form.Faction), NationTraits.Rule(form.Faction));
			}
			Add(notes, "Mounted", Mounts.Describe(form.Mount));
		}
		if (form.Type != CardType.Creature && NationTraits.Name(form.Faction).Length > 0 && (form.RawDescription.Contains(NationTraits.Name(form.Faction)) || form.ScriptName == "HuntersBlind"))
		{
			Add(notes, NationTraits.Name(form.Faction), NationTraits.Rule(form.Faction));
		}
		if (card.Saddled != null)
		{
			AddCard(notes, new CardItem(card.Saddled));
		}
		if (card.Riveted != null)
		{
			AddCard(notes, new CardItem(card.Riveted));
		}
		if (card.Recruit != null)
		{
			Add(notes, "Veteran", card.Recruit.Veteran ? VETERAN : string.Empty);
			Add(notes, "Reforged", string.IsNullOrEmpty(card.Recruit.Floop) ? string.Empty : "Has the Floop of " + CardDataManager.Instance.GetCard(card.Recruit.Floop).Name + ".");
		}
		foreach (CardItem worn in Gears.WornBy(card))
		{
			AddCard(notes, worn);
		}
		Add(notes, "Gear", (form.Gear != Gear.None) ? GEAR : string.Empty);
		Add(notes, "Mount", (form.Steed != Steed.None) ? MOUNT : string.Empty);
		Add(notes, "Mounted", (form.Mount == Mount.None && (form.RawDescription.Contains("Mounted") || form.RawDescription.Contains("its mount"))) ? MOUNTED : string.Empty);
		Add(notes, "Poison", (form.Gear == Gear.VenomFang || form.RawDescription.Contains("POISON")) ? POISON : string.Empty);
		AddFlavor(notes, Flavor(form));
		return string.Join("\n\n", notes.ToArray());
	}

	public static string Notes(Artifact artifact)
	{
		var notes = new List<string>();
		Add(notes, Artifacts.Name(artifact), Artifacts.Text(artifact));
		AddFlavor(notes, Artifacts.Flavor(artifact));
		return string.Join("\n\n", notes.ToArray());
	}

	private static void AddFlavor(List<string> notes, string flavor)
	{
		if (flavor.Length > 0)
		{
			notes.Add("<color=#9FC4CE><i>" + flavor + "</i></color>");
		}
	}

	private static void AddCard(List<string> notes, CardItem card)
	{
		Add(notes, card.Form.Name, card.Description);
	}

	private static void Add(List<string> notes, string title, string text)
	{
		if (!string.IsNullOrEmpty(text))
		{
			notes.Add("<color=#F5C247>" + title.ToUpper() + "</color>\n" + text);
		}
	}
}

// The box itself. It follows the game's own enlarged card (CWHandCardZoom, CWDeckZoom) or its panel
// for a creature in play (CWCommandCardFill) and goes when that does.
public class CardNotes : MonoBehaviour
{
	private const float WIDTH = 290f;
	private const float GAP = 14f;

	private static CardNotes current;

	private GameObject shown;
	private Transform edge;
	private Camera view;
	private bool above;
	private RectTransform box;

	// Fills a box of the right height. Null when there is nothing to explain.
	public static RectTransform Build(Transform parent, CardItem card)
	{
		return Build(parent, CardText.Notes(card));
	}

	public static RectTransform Build(Transform parent, string notes)
	{
		if (string.IsNullOrEmpty(notes))
		{
			return null;
		}
		Image window = RunWidgets.Window(parent, "Notes", 0f, 0f, WIDTH, 200f);
		Text text = RunWidgets.Label(window.transform, notes, 0f, 0f, WIDTH - 62f, 200f, 18, Color.white, TextAnchor.MiddleLeft);
		text.resizeTextForBestFit = false;
		text.supportRichText = true;
		float height = text.preferredHeight / 2f;     // labels are drawn at twice their size
		text.rectTransform.sizeDelta = new Vector2((WIDTH - 62f) * 2f, height * 2f + 8f);
		foreach (Image part in window.GetComponentsInChildren<Image>())
		{
			part.rectTransform.sizeDelta += new Vector2(0f, height + 58f - 200f);
		}
		window.raycastTarget = false;
		return window.rectTransform;
	}

	// Called by the port's enlarged cards when they open.
	public static void Show(GameObject zoomed, CardItem card)
	{
		if (current == null)
		{
			Canvas canvas = new GameObject("CardNotes").AddComponent<Canvas>();
			DontDestroyOnLoad(canvas.gameObject);
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = 490;
			RunScreen.Scale(canvas.gameObject);
			current = canvas.gameObject.AddComponent<CardNotes>();
		}
		current.Clear();
		current.box = Build(current.transform, card);
		current.shown = zoomed;
		current.edge = zoomed.GetComponentsInChildren<Transform>().Where(part => part.name == "Card_Frame" || part.name == "BG").OrderByDescending(part => part.lossyScale.x).FirstOrDefault() ?? zoomed.transform;
		current.above = zoomed.GetComponent<CWCommandCardFill>() != null;
		UICamera input = UICamera.FindCameraForLayer(zoomed.layer);
		current.view = (input != null) ? input.GetComponent<Camera>() : NGUITools.FindCameraForLayer(zoomed.layer);
		current.LateUpdate();
	}

	private void Clear()
	{
		if (box != null)
		{
			Destroy(box.gameObject);
		}
		box = null;
		shown = null;
	}

	private void LateUpdate()
	{
		if (box == null)
		{
			return;
		}
		if (shown == null || !shown.activeInHierarchy || view == null)
		{
			Clear();
			return;
		}
		CWHandCardZoom hand = shown.GetComponent<CWHandCardZoom>();
		if (hand != null && hand.tapToBringForward != null && !hand.tapToBringForward.zoomed)
		{
			Clear();
			return;
		}
		// Beside the card, on its right unless there is no room, and level with its top.
		Vector2 right = OnCanvas(new Vector3(0.5f, 0.5f)), left = OnCanvas(new Vector3(-0.5f, 0.5f));
		if (above)
		{
			// The panel is a bar along the bottom: stand on its right end.
			box.anchoredPosition = new Vector2(right.x - WIDTH / 2f, right.y + GAP + box.rect.height / 2f);
			return;
		}
		float half = ((RectTransform)transform).rect.width / 2f;
		bool fits = right.x + GAP + WIDTH < half;
		box.anchoredPosition = new Vector2(fits ? right.x + GAP + WIDTH / 2f : left.x - GAP - WIDTH / 2f, right.y - box.rect.height / 2f);
	}

	private Vector2 OnCanvas(Vector3 corner)
	{
		Vector3 spot = view.WorldToViewportPoint(edge.TransformPoint(corner));
		return Vector2.Scale(new Vector2(spot.x - 0.5f, spot.y - 0.5f), ((RectTransform)transform).rect.size);
	}
}
