using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The Expedition: a roguelite mode next to the campaign. This is everything the player sees of it outside
// battle: choosing a nation, the map, rewards, the camp and the end. The rules are in RunRules.
public class RunScreen : MonoBehaviour
{
	private const float WIDTH = 1280f;
	private const float HEIGHT = 720f;
	private const float MAP_WIDTH = 830f;
	private const float MAP_X = -205f;

	// Set when a fight ends: the menu opens straight on the run.
	public static bool OpenOnReturn { get; set; }

	private Transform canvas;
	private GameObject entrance;
	private GameObject page;
	private readonly List<UICamera> silenced = new List<UICamera>();
	private MenuController pausedMenu;
	private LandscapeType picked = LandscapeType.Plains;
	private bool surrender;             // "Give up" was clicked once
	private int looking = -1;           // the stop shown beside the map

	public bool IsOpen { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Create()
	{
		DontDestroyOnLoad(new GameObject("RunScreen", typeof(RunScreen)));
	}

	private void Awake()
	{
		Canvas root = gameObject.AddComponent<Canvas>();
		root.renderMode = RenderMode.ScreenSpaceOverlay;
		root.sortingOrder = 500;
		CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(WIDTH, HEIGHT);
		scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
		gameObject.AddComponent<GraphicRaycaster>();
		canvas = root.transform;
	}

	private void Update()
	{
		if (IsOpen)
		{
			if (Input.GetKeyDown(KeyCode.Escape))
			{
				Close();
			}
			return;
		}
		MenuController menu = MenuController.GetInstance();
		bool atMenu = menu != null && (menu.MenuState == MenuController.MenuStates.MainMenu || menu.MenuState == MenuController.MenuStates.Battle);
		if (atMenu && OpenOnReturn)
		{
			Open();
			return;
		}
		if (atMenu && entrance == null)
		{
			entrance = RunWidgets.Push(canvas, "Expedition", "Expedition", 0f, 0f, 230f, 62f, RunWidgets.Blood, Open).gameObject;
		}
		if (entrance != null)
		{
			// Just above the main menu's row of buttons, and on the bare table beside the battle menu's choices.
			Vector2 spot = (menu.MenuState == MenuController.MenuStates.Battle) ? new Vector2(470f, -60f) : new Vector2(0f, -165f);
			((RectTransform)entrance.transform).anchoredPosition = spot;
			entrance.SetActive(atMenu && !Covered(menu, spot));
		}
	}

	// Both spots are empty on the plain menus, so anything clickable there is a pop-up such as the calendar.
	private static bool Covered(MenuController menu, Vector2 spot)
	{
		UICamera input = UICamera.FindCameraForLayer(menu.CalendarShow.gameObject.layer);
		if (input == null)
		{
			return true;
		}
		Camera view = input.GetComponent<Camera>();
		Ray ray = view.ViewportPointToRay(new Vector3(0.5f + spot.x / HEIGHT / view.aspect, 0.5f + spot.y / HEIGHT, 0f));
		return Physics.Raycast(ray, view.farClipPlane - view.nearClipPlane, view.cullingMask & input.eventReceiverMask);
	}

	public void Open()
	{
		OpenOnReturn = false;
		IsOpen = true;
		if (entrance != null)
		{
			entrance.SetActive(false);
		}
		// The menu behind this page must not react to clicks or Escape.
		foreach (UICamera input in FindObjectsByType<UICamera>(FindObjectsSortMode.None).Where(c => c.enabled))
		{
			input.enabled = false;
			silenced.Add(input);
		}
		pausedMenu = MenuController.GetInstance();
		pausedMenu.enabled = false;
		if (EventSystem.current == null)
		{
			new GameObject("RunEvents", typeof(EventSystem), typeof(StandaloneInputModule));
		}
		RunState.Current = RunState.Current ?? RunState.Load();
		Show();
	}

	public void Close()
	{
		IsOpen = false;
		if (page != null)
		{
			Destroy(page);
		}
		silenced.Where(input => input != null).ToList().ForEach(input => input.enabled = true);
		silenced.Clear();
		if (pausedMenu != null)
		{
			pausedMenu.enabled = true;
		}
	}

	private static RunState Run
	{
		get { return RunState.Current; }
	}

	// Saves and shows whatever the run is waiting for.
	private void Next()
	{
		Run.Save();
		looking = -1;
		surrender = false;
		Show();
	}

	private void Show()
	{
		if (Run == null)
		{
			ShowNations();
		}
		else if (Run.End != RunEnd.None)
		{
			ShowEnd();
		}
		else if (Run.Offers.Count > 0)
		{
			ShowOffer();
		}
		else if (Run.Busy && Run.Here.Stop == RunStop.Camp)
		{
			ShowCamp();
		}
		else
		{
			ShowMap();
		}
	}

	private Transform NewPage(string name, string title)
	{
		if (page != null)
		{
			Destroy(page);
		}
		RectTransform root = RunWidgets.Area(canvas, name, 0f, 0f, 0f, 0f);
		root.anchorMin = Vector2.zero;
		root.anchorMax = Vector2.one;
		page = root.gameObject;
		Image back = page.AddComponent<Image>();
		back.color = RunWidgets.Leather;
		RunWidgets.Label(root, title, 0f, 326f, 700f, 50f, 38, RunWidgets.Gold);
		return root;
	}

	private void ShowNations()
	{
		Transform root = NewPage("Nations", "Expedition: choose your nation");
		LandscapeType[] nations = NationExtensions.Nations;
		for (int i = 0; i < nations.Length; i++)
		{
			LandscapeType nation = nations[i];
			float x = -450f + (i % 4) * 300f, y = 205f - (i / 4) * 165f;
			if (nation == picked)
			{
				RunWidgets.Box(root, "Picked", x, y, 290f, 160f, RunWidgets.Gold);
			}
			Image banner = RunWidgets.Box(root, "Nation " + nation, x, y, 278f, 148f, RunWidgets.NationColor(nation));
			RunWidgets.Label(banner.transform, nation.NationName(), 0f, 42f, 260f, 40f, 28, RunWidgets.Ink);
			RunWidgets.Label(banner.transform, NationTraits.Describe((Faction)nation), 0f, -24f, 250f, 76f, 20, RunWidgets.Ink);
			RunWidgets.Clickable(banner, () => { picked = nation; Show(); });
		}
		Image box = RunWidgets.Box(root, "Rules", 0f, -150f, 1180f, 200f, RunWidgets.Parchment);
		LeaderItem commander = RunRules.Commander(picked);
		string text = picked.NationName() + "\nCommander: " + commander.Form.Name + ". " + commander.Description.Replace(picked.ToString(), picked.NationName().Split(' ')[0])
			+ "\n" + NationTraits.DescribeStrengths(picked)
			+ "\n\nStart with 12 cards and " + RunRules.START_HEALTH + " health. Pick a path to the boss and add a card after every win."
			+ "\nWounds stay with you between fights. If you fall, the expedition is over.";
		RunWidgets.Label(box.transform, text, 0f, 0f, 1130f, 180f, 23, RunWidgets.Ink);
		RunWidgets.Push(root, "Begin", "March out", 130f, -305f, 260f, 66f, RunWidgets.Blood, () =>
		{
			RunState.Current = RunRules.Begin(picked, new System.Random().Next(1, 1000000));
			Next();
		});
		RunWidgets.Push(root, "Close", "Back", -150f, -305f, 200f, 66f, RunWidgets.Faded, Close);
	}

	private static Vector2 Spot(RunNode node)
	{
		float x = MAP_X - MAP_WIDTH / 2f + 70f + node.Row * (MAP_WIDTH - 140f) / (RunMap.ROWS - 1);
		bool alone = node.Stop == RunStop.Camp || node.Stop == RunStop.Boss;
		var columns = Run.Map.Where(other => other.Stop != RunStop.Camp && other.Stop != RunStop.Boss).Select(other => other.Column);
		float middle = (columns.Min() + columns.Max()) / 2f;
		return new Vector2(x, alone ? -25f : -25f + (middle - node.Column) * 140f);
	}

	private void ShowMap()
	{
		Transform root = NewPage("Map", "Expedition of the " + Run.Nation.NationName());
		ShowStatus(root);
		RunWidgets.Box(root, "Paper", MAP_X, -25f, MAP_WIDTH, 590f, RunWidgets.Parchment);
		List<int> choices = Run.Choices();
		for (int i = 0; i < Run.Map.Count; i++)
		{
			foreach (int next in Run.Map[i].Next)
			{
				bool walked = Run.Visited.Contains(i) && Run.Visited.Contains(next);
				bool open = !Run.Busy && i == Run.At;
				RunWidgets.Line(root, Spot(Run.Map[i]), Spot(Run.Map[next]), (walked || open) ? 7f : 4f, walked ? RunWidgets.Moss : (open ? RunWidgets.Blood : RunWidgets.Faded));
			}
		}
		if (looking < 0 && choices.Count == 1)
		{
			looking = choices[0];
		}
		for (int i = 0; i < Run.Map.Count; i++)
		{
			ShowStop(root, i, choices.Contains(i));
		}
		ShowDetails(root);
		RunWidgets.Push(root, "Give up", surrender ? "Sure? Click again" : "Give up", -545f, -340f, 170f, 34f, surrender ? RunWidgets.Blood : RunWidgets.Faded, () =>
		{
			if (surrender)
			{
				Run.End = RunEnd.GaveUp;
				surrender = false;
				Next();
				return;
			}
			surrender = true;
			ShowMap();
		});
	}

	private void ShowStop(Transform root, int index, bool open)
	{
		RunNode node = Run.Map[index];
		Vector2 spot = Spot(node);
		bool done = Run.Visited.Contains(index) && !(Run.Busy && index == Run.At);
		float size = (node.Stop == RunStop.Boss) ? 104f : 78f;
		if (open)
		{
			RunWidgets.Box(root, "Open", spot.x, spot.y, size + 16f, size + 16f, (index == looking) ? RunWidgets.Blood : RunWidgets.Gold, true);
		}
		Color color = node.IsFight ? RunWidgets.NationColor(node.Enemy) : ((node.Stop == RunStop.Camp) ? new Color(0.95f, 0.6f, 0.25f) : new Color(0.7f, 0.72f, 0.76f));
		RunWidgets.Box(root, "Edge", spot.x, spot.y, size + 6f, size + 6f, RunWidgets.Ink, true);
		Image button = RunWidgets.Box(root, "Stop " + index, spot.x, spot.y, size, size, done ? Color.Lerp(color, RunWidgets.Faded, 0.7f) : color, true);
		RunWidgets.Label(button.transform, done ? "Done" : node.Stop.ToString(), 0f, 0f, size - 8f, 34f, 20, RunWidgets.Ink);
		if (node.IsFight)
		{
			RunWidgets.Label(root, node.Enemy.NationName().Split(' ')[0], spot.x, spot.y - size / 2f - 15f, 110f, 22f, 17, RunWidgets.Ink);
		}
		// Every stop can be looked at, so a path can be planned. Only open ones can be entered.
		RunWidgets.Clickable(button, () => { looking = index; ShowMap(); });
	}

	private void ShowDetails(Transform root)
	{
		Image box = RunWidgets.Box(root, "Details", 425f, -25f, 380f, 590f, RunWidgets.Parchment);
		if (looking < 0)
		{
			RunWidgets.Label(box.transform, "Choose where to go next.\n\nYou can look at any stop on the map to plan ahead.", 0f, 60f, 330f, 200f, 24, RunWidgets.Ink);
			return;
		}
		RunNode node = Run.Map[looking];
		bool open = Run.Choices().Contains(looking);
		string title = node.IsFight ? node.Enemy.NationName() : node.Stop.ToString();
		RunWidgets.Label(box.transform, title, 0f, 250f, 350f, 46f, 32, RunWidgets.Ink);
		RunWidgets.Label(box.transform, Describe(node), 0f, 50f, 340f, 330f, 21, RunWidgets.Ink, TextAnchor.UpperCenter);
		if (open)
		{
			int stop = looking;
			RunWidgets.Push(box.transform, "Go", node.IsFight ? (Run.Busy ? "Fight again" : "Fight") : "Go there", 0f, -240f, 260f, 70f, RunWidgets.Blood, () => Enter(stop));
		}
	}

	private static string Describe(RunNode node)
	{
		switch (node.Stop)
		{
		case RunStop.Armory:
			return "No fight here.\n\nTake one of three pieces of gear.";
		case RunStop.Camp:
			return "The last rest before the boss.\n\nHeal " + Run.MaxHealth * RunRules.REST_PERCENT / 100 + " health, or train a creature for good.";
		}
		string kind = (node.Stop == RunStop.Boss) ? "BOSS. Beat it to win the expedition." : ((node.Stop == RunStop.Elite) ? "ELITE. A harder fight against stronger creatures with gear." : "A battle.");
		string prize = (node.Stop == RunStop.Boss) ? string.Empty : ((node.Stop == RunStop.Elite)
			? "\n\nReward: one of three cards, with a better chance of a rare one, and a piece of gear." : "\n\nReward: one of three cards.");
		return kind + "\nEnemy health: " + RunRules.EnemyHealth(node) + "\n\n" + NationTraits.Describe((Faction)node.Enemy) + "\n\n" + Matchup(node.Enemy) + prize;
	}

	private static string Matchup(LandscapeType enemy)
	{
		bool strong = RPSMatrix.Instance.Factors[(int)Run.Nation, (int)enemy] > 0f, weak = RPSMatrix.Instance.Factors[(int)enemy, (int)Run.Nation] > 0f;
		return (strong && !weak) ? "You are strong against them." : ((weak && !strong) ? "They are strong against you." : "An even match.");
	}

	private void Enter(int stop)
	{
		RunRules.Enter(Run, stop);
		Next();
		if (Run.Busy && Run.Here.IsFight)
		{
			Close();
			RunBattle.Launch(Run);
		}
	}

	// Health, deck and the way out, along the top.
	private void ShowStatus(Transform root)
	{
		RunWidgets.Label(root, "Health " + Run.Health + " / " + Run.MaxHealth, -510f, 326f, 200f, 40f, 26, Color.white);
		RunWidgets.Push(root, "Deck", "Army (" + Run.Deck.Count + ")", 440f, 326f, 130f, 46f, RunWidgets.Moss, () => ShowDeck("Your army", null));
		RunWidgets.Push(root, "Close", "Menu", 560f, 326f, 100f, 46f, RunWidgets.Faded, Close);
	}

	private void ShowOffer()
	{
		RunOffer offer = Run.Offers[0];
		Transform root = NewPage("Offer", offer.Title);
		ShowStatus(root);
		for (int i = 0; i < offer.Cards.Count; i++)
		{
			string id = offer.Cards[i];
			RunWidgets.Card(root, "Take " + i, new RunCard(id).ToCard(), -340f + i * 340f, 20f, 1.45f, () => { RunRules.Take(Run, id); Next(); });
		}
		RunWidgets.Push(root, "Skip", "Take none", 0f, -290f, 220f, 60f, RunWidgets.Faded, () => { RunRules.Take(Run, null); Next(); });
	}

	private void ShowCamp()
	{
		Transform root = NewPage("Camp", "Camp: one thing before the boss");
		ShowStatus(root);
		RunWidgets.Push(root, "Rest", "Rest\n\nHeal " + RunRules.RestAmount(Run) + " health", -230f, 0f, 380f, 260f, RunWidgets.Moss, () => { RunRules.Rest(Run); Next(); });
		RunWidgets.Push(root, "Train", "Train\n\nOne creature gets 30%\nmore attack and health", 230f, 0f, 380f, 260f, RunWidgets.Blood, () =>
			ShowDeck("Choose a creature to train", card => { RunRules.Train(Run, card); Next(); }));
	}

	// The whole deck. With an action, only creatures that can still be trained, each shown as it would become.
	private void ShowDeck(string title, Action<RunCard> choose)
	{
		Transform root = NewPage("Army", title);
		List<RunCard> cards = Run.Deck.Where(card => choose == null || RunRules.CanTrain(card)).OrderBy(card => card.ToCard().Form.Cost).ThenBy(card => card.Id).ToList();
		int columns = Mathf.Max(6, Mathf.CeilToInt(cards.Count / 2f));
		int rows = 2;
		if (cards.Count > 16)
		{
			columns = Mathf.CeilToInt(cards.Count / 3f);
			rows = 3;
		}
		float scale = Mathf.Min(1180f / columns / (RunWidgets.CardSize.x + 12f), 550f / rows / (RunWidgets.CardSize.y + 12f));
		float stepX = (RunWidgets.CardSize.x + 12f) * scale, stepY = (RunWidgets.CardSize.y + 12f) * scale;
		for (int i = 0; i < cards.Count; i++)
		{
			RunCard card = cards[i];
			CardItem shown = card.ToCard();
			shown.Trained |= choose != null;
			float x = (i % columns - (columns - 1) / 2f) * stepX, y = 10f + ((rows - 1) / 2f - i / columns) * stepY;
			RunWidgets.Card(root, "Card " + i, shown, x, y, scale, (choose == null) ? (Action)null : () => choose(card));
		}
		RunWidgets.Push(root, "Back", "Back", 0f, -318f, 200f, 54f, RunWidgets.Faded, Show);
	}

	private void ShowEnd()
	{
		bool won = Run.End == RunEnd.Won;
		Transform root = NewPage("End", won ? "Victory! The expedition is complete" : ((Run.End == RunEnd.Lost) ? "Your army has fallen" : "You turned back"));
		Image box = RunWidgets.Box(root, "Summary", 0f, 40f, 700f, 320f, RunWidgets.Parchment);
		string beaten = string.Join("\n", Run.Visited.Select(i => Run.Map[i]).Where(node => node.IsFight).Take(Run.FightsWon).Select(node => "Beat the " + node.Enemy.NationName() + ((node.Stop == RunStop.Battle) ? string.Empty : " (" + node.Stop.ToString().ToLower() + ")")).ToArray());
		string last = (Run.End == RunEnd.Lost) ? "\nFell to the " + Run.Here.Enemy.NationName() : string.Empty;
		RunWidgets.Label(box.transform, Run.Nation.NationName() + "\nFights won: " + Run.FightsWon + "     Cards: " + Run.Deck.Count + (won ? "     Health left: " + Run.Health : string.Empty) + "\n\n" + beaten + last, 0f, 0f, 660f, 290f, 25, RunWidgets.Ink);
		RunWidgets.Push(root, "Again", "New expedition", 170f, -220f, 300f, 70f, RunWidgets.Blood, () => { RunState.Forget(); Show(); });
		RunWidgets.Push(root, "Deck", "See the army", -150f, -220f, 260f, 70f, RunWidgets.Moss, () => ShowDeck("The army that marched", null));
		RunWidgets.Push(root, "Close", "Menu", 0f, -305f, 200f, 56f, RunWidgets.Faded, () => { RunState.Forget(); Close(); });
	}
}
