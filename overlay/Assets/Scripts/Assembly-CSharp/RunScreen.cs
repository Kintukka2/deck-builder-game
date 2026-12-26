using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The Expedition: a roguelite mode next to the campaign. This is everything the player sees of it outside
// battle: choosing a nation, the map, rewards, the camp, the end and the chests. The Paymaster, the Forge and
// artifacts are in RunStops.cs. The rules are in RunRules.
public partial class RunScreen : MonoBehaviour
{
	private const float WIDTH = 1280f;
	private const float HEIGHT = 720f;
	private const float MAP_WIDTH = 866f;
	private const float MAP_X = -186f;
	private const float MAP_Y = -10f;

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

	private static readonly Color Stall = new Color(0.78f, 0.6f, 0.42f);

	// Pictures out of the game for the stops on the map.
	private static readonly Dictionary<RunStop, string> StopIcons = new Dictionary<RunStop, string>
	{
		{ RunStop.Battle, "Combat_Icon_ATK" }, { RunStop.Elite, "UI_Star_Full" }, { RunStop.Boss, "GsSkull" },
		{ RunStop.Armory, "StopArmory" }, { RunStop.Stable, "StopStable" }, { RunStop.Camp, "StopCamp" },
		{ RunStop.Paymaster, "StopPaymaster" }, { RunStop.Forge, "StopForge" }
	};

	private static readonly Dictionary<RunStop, Color> StopColors = new Dictionary<RunStop, Color>
	{
		{ RunStop.Armory, new Color(0.7f, 0.72f, 0.76f) }, { RunStop.Stable, Stall }, { RunStop.Camp, new Color(0.95f, 0.6f, 0.25f) },
		{ RunStop.Paymaster, new Color(0.93f, 0.85f, 0.55f) }, { RunStop.Forge, new Color(0.92f, 0.5f, 0.32f) }
	};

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
		Scale(gameObject);
		gameObject.AddComponent<GraphicRaycaster>();
		canvas = root.transform;
	}

	// The size all our pages are drawn for, whatever the window's.
	public static void Scale(GameObject canvas)
	{
		CanvasScaler scaler = canvas.AddComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(WIDTH, HEIGHT);
		scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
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
			entrance = RunWidgets.BigPush(canvas, "Expedition", "Expedition", 0f, 0f, 200f, Open).gameObject;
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
		else if (Run.Busy && Run.Here.Stop == RunStop.Paymaster)
		{
			ShowPaymaster();
		}
		else if (Run.Busy && Run.Here.Stop == RunStop.Forge)
		{
			ShowForge(null, null);
		}
		else
		{
			ShowMap();
		}
	}

	// status: with the player's health, Silver, army and artifacts around the title.
	private Transform NewPage(string name, string title, bool status = false)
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
		Material board = Resources.Load<Material>("ExpeditionBoard");
		if (board != null)
		{
			// The brown half of the game's board, darkened so the page stands out.
			RectTransform table = RunWidgets.Area(root, "Board", 0f, 0f, 0f, 0f);
			table.anchorMin = Vector2.zero;
			table.anchorMax = Vector2.one;
			RawImage wood = table.gameObject.AddComponent<RawImage>();
			wood.texture = board.mainTexture;
			wood.uvRect = new Rect(0.075f, 0.53f, 0.85f, 0.465f);
			wood.color = new Color(0.62f, 0.58f, 0.6f);
			wood.raycastTarget = false;
		}
		float middle = status ? 32f : 0f, width = status ? 586f : 660f;
		RunWidgets.Panel(root, "Plate", "SilverPlate", middle, 324f, width, 62f, RunWidgets.Slate, 1.4f).raycastTarget = false;
		RunWidgets.Sign(root, title, middle, 325f, width - 90f, 46f, 34, RunWidgets.Gold);
		if (status)
		{
			ShowStatus(root);
		}
		return root;
	}

	private void ShowNations()
	{
		Transform root = NewPage("Nations", "Expedition: choose your nation");
		LandscapeType[] nations = NationExtensions.Nations;
		for (int i = 0; i < nations.Length; i++)
		{
			LandscapeType nation = nations[i];
			float x = -450f + (i % 4) * 300f, y = 211f - (i / 4) * 157f;
			if (nation == picked)
			{
				RunWidgets.Box(root, "Picked", x, y, 296f, 166f, RunWidgets.Gold);
			}
			Image banner = RunWidgets.Box(root, "Nation " + nation, x, y, 274f, 144f, RunWidgets.NationColor(nation));
			RunWidgets.Panel(banner.transform, "Frame", "uiButtonFrame", 0f, -2f, 280f, 152f, Color.clear).raycastTarget = false;
			RunWidgets.Label(banner.transform, nation.NationName(), 0f, 40f, 236f, 36f, 28, RunWidgets.Ink);
			int wins = RunRecord.Current.Wins[(int)nation];
			RunWidgets.Label(banner.transform, NationTraits.Describe((Faction)nation), 0f, -10f, 236f, 60f, 20, RunWidgets.Ink);
			RunWidgets.Label(banner.transform, (wins == 0) ? string.Empty : "Won " + wins + ((wins == 1) ? " time" : " times"), 0f, -51f, 200f, 18f, 16, RunWidgets.Ink);
			RunWidgets.Clickable(banner, () => { picked = nation; Show(); });
		}
		Image box = RunWidgets.Window(root, "Rules", 0f, -142f, 1190f, 204f);
		LeaderItem commander = RunRules.Commander(picked);
		string text = picked.NationName() + "\nCommander: " + commander.Form.Name + ". " + commander.Description.Replace(picked.ToString(), picked.NationName().Split(' ')[0])
			+ "\n" + NationTraits.DescribeStrengths(picked)
			+ "\n\nStart with 12 cards and " + RunRules.START_HEALTH + " health. Choose a path to the boss and add a card to your army after every win."
			+ "\nDamage to your Hero carries over between battles. If your Hero falls, the expedition ends.";
		RunWidgets.Sign(box.transform, text, -170f, 2f, 770f, 158f, 22, Color.white);
		Artifact artifact = Artifacts.StartOf(picked);
		RunWidgets.Panel(box.transform, "Line", "none", 232f, 0f, 3f, 150f, RunWidgets.Faded).raycastTarget = false;
		RunWidgets.Badge(box.transform, artifact, 300f, 14f, 104f);
		RunWidgets.Sign(box.transform, "Artifact", 300f, -56f, 110f, 22f, 17, RunWidgets.Faded);
		RunWidgets.Sign(box.transform, Artifacts.Name(artifact), 462f, 46f, 196f, 34f, 24, RunWidgets.Gold);
		RunWidgets.Sign(box.transform, Artifacts.Text(artifact), 462f, -18f, 196f, 90f, 19, Color.white, TextAnchor.UpperCenter);
		RunWidgets.BigPush(root, "Begin", "March out", 110f, -300f, 200f, () =>
		{
			RunState.Current = RunRules.Begin(picked, new System.Random().Next(1, 1000000));
			Next();
		});
		RunWidgets.Push(root, "Close", "Back", -130f, -300f, 200f, 66f, RunWidgets.Faded, Close);
		ShowChestButton(root, 430f, -300f);
	}

	private void ShowChestButton(Transform root, float x, float y)
	{
		int chests = RunRecord.Current.Chests.Count;
		if (chests > 0)
		{
			RunWidgets.Push(root, "Chests", (chests == 1) ? "Open your chest" : "Open a chest (" + chests + ")", x, y, 290f, 66f, RunWidgets.Gold, ShowChest);
		}
	}

	private void ShowChest()
	{
		RunChest chest = RunRecord.Current.Chests.Last();
		string title = chest.Tier + " chest of the " + chest.Nation.NationName();
		if (!RunRecord.Fits(chest))
		{
			PlayerInfoScript info = PlayerInfoScript.GetInstance();
			Transform full = NewPage("Full", title);
			Image note = RunWidgets.Window(full, "Note", 0f, 40f, 860f, 320f);
			RunWidgets.Sign(note.transform, "This chest holds " + RunRules.CardsIn(chest).Count + " cards, but your card box is nearly full (" + info.DeckManager.CardCount() + " of " + info.MaxInventory
				+ ").\n\nSell cards in the deck menu to make room. The chest will still be here when you come back.", 0f, 0f, 760f, 240f, 27, Color.white);
			RunWidgets.Push(full, "Back", "Back", 0f, -220f, 220f, 66f, RunWidgets.Faded, Show);
			return;
		}
		LeaderItem commander;
		List<CardItem> cards = RunRecord.Open(chest, out commander);
		Transform root = NewPage("Chest", title);
		for (int i = 0; i < cards.Count; i++)
		{
			Image face = RunWidgets.Card(root, "Found " + i, cards[i], (i - (cards.Count - 1) / 2f) * 295f, 45f, 1.3f, null);
			face.gameObject.AddComponent<RunReveal>().Delay = 0.3f + i * 0.45f;
		}
		string news = "Added to your collection.";
		if (commander != null)
		{
			news += "\nNew commander for your campaign decks: " + commander.Form.Name + ".";
		}
		RunWidgets.Sign(root, news, 0f, -215f, 1100f, 70f, 25, RunWidgets.Gold);
		RunWidgets.Push(root, "Back", "Done", (RunRecord.Current.Chests.Count > 0) ? -160f : 0f, -305f, 220f, 66f, RunWidgets.Moss, Show);
		ShowChestButton(root, 160f, -305f);
	}

	private static Vector2 Spot(RunNode node)
	{
		// A run saved before the map grew has fewer rows.
		float x = MAP_X - MAP_WIDTH / 2f + 62f + node.Row * (MAP_WIDTH - 134f) / Run.Map.Max(other => other.Row);
		bool alone = node.Stop == RunStop.Camp || node.Stop == RunStop.Boss;
		var columns = Run.Map.Where(other => other.Stop != RunStop.Camp && other.Stop != RunStop.Boss).Select(other => other.Column);
		float middle = (columns.Min() + columns.Max()) / 2f;
		return new Vector2(x, alone ? MAP_Y : MAP_Y + 8f + (middle - node.Column) * 134f);
	}

	private void ShowMap()
	{
		Transform root = NewPage("Map", "Expedition of the " + Run.Nation.NationName(), true);
		RunWidgets.Panel(root, "Paper", "PopUpSprite_1", MAP_X, MAP_Y, MAP_WIDTH + 20f, 580f, RunWidgets.Parchment, 1.8f);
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
		RunWidgets.Push(root, "Give up", surrender ? "Click to confirm" : "Give up", 526f, -330f, 200f, 48f, surrender ? RunWidgets.Blood : RunWidgets.Faded, () =>
		{
			if (surrender)
			{
				Run.End = RunEnd.GaveUp;
				surrender = false;
				Next();
				RunRecord.Finish(Run);
				Show();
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
		float size = (node.Stop == RunStop.Boss) ? 100f : 74f;
		if (open)
		{
			RunWidgets.Box(root, "Open", spot.x, spot.y, size + 16f, size + 16f, (index == looking) ? RunWidgets.Blood : RunWidgets.Gold, true);
		}
		Color color = node.IsFight ? RunWidgets.NationColor(node.Enemy) : StopColors[node.Stop];
		// The game's hand-drawn disc has its own dark edge.
		Image button = RunWidgets.Panel(root, "Stop " + index, "Stack_Circle", spot.x, spot.y, size + 4f, size + 4f, Color.white);
		button.color = done ? Color.Lerp(color, RunWidgets.Faded, 0.7f) : color;
		RunWidgets.Icon(button.transform, done ? "Craft_CheckMark" : StopIcons[node.Stop], 0f, (node.IsFight || done) ? size * 0.14f : 0f, size * (node.IsFight || done ? 0.44f : 0.74f));
		// A fight says what kind it is and names the enemy below. The other stops have a big picture and their name below.
		if (node.IsFight || done)
		{
			RunWidgets.Label(button.transform, done ? "Done" : node.Stop.ToString(), 0f, -size * 0.23f, size - 20f, 20f, 16, RunWidgets.Ink);
		}
		RunWidgets.Label(root, node.IsFight ? node.Enemy.NationName().Split(' ')[0] : node.Stop.ToString(), spot.x, spot.y - size / 2f - 15f, 110f, 22f, 17, RunWidgets.Ink);
		// Every stop can be looked at, so a path can be planned. Only open ones can be entered.
		RunWidgets.Clickable(button, () => { looking = index; ShowMap(); });
	}

	private void ShowDetails(Transform root)
	{
		Image box = RunWidgets.Window(root, "Details", 443f, MAP_Y, 366f, 580f);
		if (looking < 0)
		{
			RunWidgets.Sign(box.transform, "Choose where to go next.\n\nYou can look at any stop on the map to plan ahead.", 0f, 60f, 310f, 200f, 24, Color.white);
			return;
		}
		RunNode node = Run.Map[looking];
		bool open = Run.Choices().Contains(looking);
		string title = node.IsFight ? node.Enemy.NationName() : node.Stop.ToString();
		RunWidgets.Sign(box.transform, title, 0f, 226f, 310f, 46f, 32, RunWidgets.Gold);
		RunWidgets.Sign(box.transform, Describe(node), 0f, 40f, 310f, 310f, 21, Color.white, TextAnchor.UpperCenter);
		if (open)
		{
			int stop = looking;
			RunWidgets.BigPush(box.transform, "Go", node.IsFight ? (Run.Busy ? "Battle again" : "Battle!") : "Travel", 0f, -195f, 220f, () => Enter(stop));
		}
	}

	private static string Describe(RunNode node)
	{
		switch (node.Stop)
		{
		case RunStop.Armory:
			return "No battle here.\n\nChoose 1 of 3 pieces of gear.";
		case RunStop.Stable:
			return "No battle here.\n\nThe Stablemaster offers 3 mounts. Add one to your army as a card, or give it to one of your creatures for the rest of the expedition.";
		case RunStop.Paymaster:
			return "No battle here.\n\nPay Silver to drop cards from your army, or to buy 1 of 2 artifacts.";
		case RunStop.Forge:
			return "No battle here.\n\nPay " + RunRules.FORGE_PRICE + " Silver to make one card out of two. A creature can become a Veteran, wear gear in every battle or learn another creature's Floop.";
		case RunStop.Camp:
			return "The last stop before the boss.\n\nHeal " + Run.MaxHealth * RunRules.REST_PERCENT / 100 + " health, or train one of your creatures.";
		}
		string kind = (node.Stop == RunStop.Boss) ? "The boss.\nDefeat it to win the expedition." : ((node.Stop == RunStop.Elite) ? "An elite battle.\nStronger creatures, with gear and a mount." : "A battle.");
		string prize = (node.Stop == RunStop.Boss) ? string.Empty : ((node.Stop == RunStop.Elite)
			? "\n\nReward: " + RunRules.ELITE_SILVER + " Silver, 1 of 3 cards (rare ones are more likely) and 1 of 2 artifacts." : "\n\nReward: " + RunRules.WIN_SILVER + " Silver and 1 of 3 cards.");
		return kind + "\nEnemy health: " + RunRules.EnemyHealth(Run, node) + "\n\n" + NationTraits.Describe((Faction)node.Enemy) + "\n\n" + Matchup(node.Enemy) + prize;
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

	// Health, Silver, deck and the way out along the top, artifacts in the bottom left corner.
	private void ShowStatus(Transform root)
	{
		RunWidgets.Panel(root, "Health", "SilverPlate", -528f, 324f, 180f, 54f, RunWidgets.Slate, 1.4f).raycastTarget = false;
		RunWidgets.Icon(root, "Heart", -602f, 324f, 56f);
		RunWidgets.Sign(root, Run.Health + " / " + Run.MaxHealth, -516f, 325f, 108f, 40f, 26, Color.white);
		RunWidgets.Panel(root, "Silver", "SilverPlate", -350f, 324f, 150f, 54f, RunWidgets.Slate, 1.4f).raycastTarget = false;
		RunWidgets.Icon(root, "Silver", -404f, 324f, 54f);
		RunWidgets.Sign(root, Run.Silver.ToString(), -336f, 325f, 76f, 40f, 26, Color.white);
		if (Run.Earned > 0)
		{
			RunWidgets.Sign(root, "+" + Run.Earned, -336f, 274f, 90f, 40f, 30, new Color(0.86f, 0.93f, 1f)).gameObject.AddComponent<RunToast>().Rise = 20f;
			RunWidgets.Play("Silver");
			Run.Earned = 0;
		}
		RunWidgets.Shelf(root, Run.Artifacts, -604f, -328f, 50f);
		RunWidgets.Push(root, "Deck", "Army (" + Run.Deck.Count + ")", 425f, 324f, 150f, 56f, RunWidgets.Moss, () => ShowDeck("Your army"));
		RunWidgets.Push(root, "Close", "Menu", 564f, 324f, 112f, 56f, RunWidgets.Faded, Close);
	}

	private void ShowOffer()
	{
		RunOffer offer = Run.Offers[0];
		if (offer.Artifacts.Count > 0)
		{
			ShowArtifacts(offer);
			return;
		}
		Transform root = NewPage("Offer", offer.Title, true);
		float step = (offer.Cards.Count > 3) ? 300f : 340f;
		for (int i = 0; i < offer.Cards.Count; i++)
		{
			string id = offer.Cards[i];
			RunWidgets.Card(root, "Take " + i, new RunCard(id).ToCard(), (i - (offer.Cards.Count - 1) / 2f) * step, 20f, (offer.Cards.Count > 3) ? 1.35f : 1.45f, () =>
			{
				if (offer.Stable)
				{
					ShowMount(id);
					return;
				}
				RunRules.Take(Run, id);
				Next();
			});
		}
		RunWidgets.Push(root, "Skip", (offer.SkipPay > 0) ? "Take " + offer.SkipPay + " Silver instead" : "Skip", 0f, -290f, (offer.SkipPay > 0) ? 310f : 220f, 60f, RunWidgets.Faded, () => { RunRules.Take(Run, null); Next(); });
	}

	private void ShowMount(string id)
	{
		CardItem mount = new RunCard(id).ToCard();
		Transform root = NewPage("Mount", mount.Form.Name, true);
		RunWidgets.Card(root, "Mount", mount, -400f, 10f, 1.45f, null);
		RunWidgets.Choice(root, "Take", "IconChooseCard", "Take the card", "Play it on one of your creatures in battle. It can also put a fallen rider back in the saddle.", 0f, 10f, 370f, 420f, () => { RunRules.Take(Run, id); Next(); });
		RunWidgets.Choice(root, "Saddle", "StopStable", "Give it a rider", "One of your creatures rides it in every battle, for no extra Magic Points.", 400f, 10f, 370f, 420f, () =>
			ShowDeck("Who rides the " + mount.Form.Name + "?", RunRules.CanSaddle, card => card.Saddled = mount.Form, card => { RunRules.Saddle(Run, id, card); Next(); }));
		RunWidgets.Push(root, "Back", "Back", 0f, -290f, 220f, 60f, RunWidgets.Faded, Show);
	}

	private void ShowCamp()
	{
		Transform root = NewPage("Camp", "Camp: rest or train?", true);
		RunWidgets.Choice(root, "Rest", "Heart", "Rest", "Heal " + RunRules.RestAmount(Run) + " health.", -230f, 0f, 400f, 360f, () => { RunRules.Rest(Run); Next(); });
		RunWidgets.Choice(root, "Train", "Combat_Icon_ATK", "Train", "One of your creatures gains 30% more Attack and Defense.", 230f, 0f, 400f, 360f, () =>
			ShowDeck("Choose a creature to train", RunRules.CanTrain, card => card.Trained = true, card => { RunRules.Train(Run, card); Next(); }));
	}

	// The whole deck, or the cards that fit to choose one from, each shown as it would become.
	private void ShowDeck(string title, Func<RunCard, bool> fits = null, Action<CardItem> preview = null, Action<RunCard> choose = null)
	{
		Transform root = NewPage("Army", title);
		List<RunCard> cards = Run.Deck.Where(card => fits == null || fits(card)).OrderBy(card => card.ToCard().Form.Cost).ThenBy(card => card.Id).ToList();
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
			if (preview != null)
			{
				preview(shown);
			}
			float x = (i % columns - (columns - 1) / 2f) * stepX, y = 10f + ((rows - 1) / 2f - i / columns) * stepY;
			RunWidgets.Card(root, "Card " + i, shown, x, y, scale, (choose == null) ? (Action)null : () => choose(card));
		}
		RunWidgets.Push(root, "Back", "Back", 0f, -318f, 200f, 54f, RunWidgets.Faded, Show);
	}

	private void ShowEnd()
	{
		bool won = Run.End == RunEnd.Won;
		Transform root = NewPage("End", won ? "Victory! The expedition is complete" : ((Run.End == RunEnd.Lost) ? "Your army has fallen" : "You turned back"));
		Image box = RunWidgets.Panel(root, "Summary", "GsFrame", 0f, 88f, 800f, 376f, RunWidgets.Parchment, 1.5f);
		string beaten = string.Join("\n", Run.Visited.Select(i => Run.Map[i]).Where(node => node.IsFight).Take(Run.FightsWon).Select(node => "Defeated the " + node.Enemy.NationName() + ((node.Stop == RunStop.Battle) ? string.Empty : " (" + node.Stop.ToString().ToLower() + ")")).ToArray());
		string last = (Run.End == RunEnd.Lost) ? "\nDefeated by the " + Run.Here.Enemy.NationName() : string.Empty;
		RunWidgets.Label(box.transform, Run.Nation.NationName() + "\nBattles won: " + Run.FightsWon + "     Cards: " + Run.Deck.Count + (won ? "     Health left: " + Run.Health : string.Empty) + "\n\n" + beaten + last, 0f, 34f, 640f, 236f, 26, RunWidgets.Ink);
		RunWidgets.Shelf(box.transform, Run.Artifacts, -(Run.Artifacts.Count - 1) * 31f, -122f, 56f);
		RunWidgets.BigPush(root, "Again", "New expedition", 0f, -250f, 270f, () => { RunState.Forget(); Show(); });
		RunWidgets.Push(root, "Deck", "See the army", -290f, -250f, 240f, 80f, RunWidgets.Moss, () => ShowDeck("Your final army"));
		ShowChestButton(root, 0f, -145f);
		RunWidgets.Push(root, "Close", "Menu", 290f, -250f, 240f, 80f, RunWidgets.Faded, () => { RunState.Forget(); Close(); });
	}
}

// A card out of a chest: pops up after its turn has come.
public class RunReveal : MonoBehaviour
{
	private const float TIME = 0.3f;

	public float Delay;

	private Vector3 size;
	private float age;

	private void Awake()
	{
		size = transform.localScale;
		transform.localScale = Vector3.zero;
	}

	private void Update()
	{
		age += Time.unscaledDeltaTime;
		float t = Mathf.Clamp01((age - Delay) / TIME);
		// Grows a little too far, then settles.
		transform.localScale = size * (t + Mathf.Sin(t * Mathf.PI) * 0.15f);
	}
}
