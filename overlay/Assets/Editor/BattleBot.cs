using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Plays a real battle by itself and reports what broke. Run it through tools/battle-test.sh.
// It starts the game from StartupScene, launches a quest, places landscapes, spins the bottle,
// plays cards for the player, lets the game's own AI play the enemy, and records creature damage,
// exceptions and pictures into <project>/Logs/battle/.
// It only runs with server_url pointed at this machine, so it never touches the port's live server.
[InitializeOnLoad]
public static class BattleBot
{
	private const string Active = "BattleBot.active";
	private static readonly string Dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs/battle");

	private static string questId, playerDeckId;
	private static int maxTurns;
	private static float speed = 1f;
	private static string shotName;
	private static double shotAt, floopStarted;
	private static bool flooping;
	private static string cast = "";
	private static readonly Queue<string> toCast = new Queue<string>(Env("BOT_CAST", "").Split(',').Where(id => id.Length > 0));
	private static double limit, started, stepAt;
	private static string ringTap = "";
	private static string ringResult;
	private static int ringLane;
	private static double ringCheckAt;
	private static readonly HashSet<string> rings = new HashSet<string>();
	private static int deckStep = -1;   // -1 not started, -2 done
	private static readonly List<string> problems = new List<string>();
	private const string SelfTest = "BattleBot self-test";
	private static bool sawPlay, captureWorks;
	// BOT_RUN: plays an Expedition of that nation through its own screens.
	private static readonly string runNation = Env("BOT_RUN", "");
	private static readonly Queue<Action> runSteps = new Queue<Action>();   // one at a time, so new screens get drawn first
	private static bool runReady, runFight, runQuit, runSkipped;
	private static int runFights, runTurn;
	private static string ownedBefore;
	private static bool launched, placed, spun, readied, finished;
	private static BattlePhase lastPhase = BattlePhase.Start;
	private static int lastTurn = -1, lastShotTurn = -1, shots;
	private static string outcome = "", lastScenes = "", lastWaiting = "";
	private static readonly List<string> log = new List<string>();
	private static readonly Dictionary<string, int> exceptions = new Dictionary<string, int>();
	private static readonly Dictionary<string, int> errors = new Dictionary<string, int>();
	private static readonly Dictionary<CreatureScript, int> damage = new Dictionary<CreatureScript, int>();
	private static readonly SortedDictionary<string, int> combatDamage = new SortedDictionary<string, int>();
	private static readonly SortedDictionary<string, int> played = new SortedDictionary<string, int>();
	private static readonly SortedDictionary<string, int> traits = new SortedDictionary<string, int>();
	private static readonly SortedDictionary<string, int> floops = new SortedDictionary<string, int>();
	private static readonly HashSet<CreatureScript> flooped = new HashSet<CreatureScript>();
	private static readonly HashSet<CreatureScript> dead = new HashSet<CreatureScript>();
	private static readonly HashSet<CreatureScript> geared = new HashSet<CreatureScript>();
	private static readonly HashSet<string> phases = new HashSet<string>();

	static BattleBot()
	{
		if (!SessionState.GetBool(Active, false)) return;
		questId = Env("BOT_QUEST", "2");
		playerDeckId = Env("BOT_PLAYER_DECK", "");
		speed = float.Parse(Env("BOT_SPEED", "1"));
		maxTurns = int.Parse(Env("BOT_TURNS", "10"));
		limit = double.Parse(Env("BOT_SECONDS", "240"));
		ringTap = Env("BOT_RING", "");
		started = EditorApplication.timeSinceStartup;
		NationTraits.Triggered += what =>
		{
			if (!traits.ContainsKey(what)) { shotName = "trait-" + what.Replace(' ', '-'); shotAt = EditorApplication.timeSinceStartup + 0.35 / speed; }
			Count(traits, what, 1);
		};
		Application.logMessageReceived += OnLog;
		EditorApplication.update += Tick;
	}

	private static string Env(string key, string fallback)
	{
		string v = Environment.GetEnvironmentVariable(key);
		return string.IsNullOrEmpty(v) ? fallback : v;
	}

	public static void Run()
	{
		if (!Offline.On)
		{
			Console.Error.WriteLine("BattleBot refuses to run against a live server. Set Offline.On.");
			EditorApplication.Exit(3);
			return;
		}
		Directory.CreateDirectory(Dir);
		SessionState.SetBool(Active, true);
		EditorSceneManager.OpenScene("Assets/Scene/Scenes/StartupScene.unity");
		EditorApplication.EnterPlaymode();
	}

	private static void OnLog(string message, string stack, LogType type)
	{
		if (type == LogType.Log || type == LogType.Warning) return;
		if (message.Contains(SelfTest)) { captureWorks = true; return; }
		string where = string.Join(" < ", (stack ?? "").Split('\n').Where(l => l.Length > 0 && !l.StartsWith("UnityEngine.")).Take(4).ToArray());
		string key = message.Split('\n')[0] + "  @ " + where;
		var bag = (type == LogType.Exception) ? exceptions : errors;
		int n;
		bag.TryGetValue(key, out n);
		bag[key] = n + 1;
		if (n == 0) Note("ERROR " + message.Split('\n')[0]);
	}

	private static void Note(string text)
	{
		log.Add(string.Format("{0,6:0.0}s  {1}", EditorApplication.timeSinceStartup - started, text));
	}

	private static void Tick()
	{
		if (finished) return;
		double now = EditorApplication.timeSinceStartup;
		if (!sawPlay && EditorApplication.isPlaying)
		{
			sawPlay = true;
			Note("play mode started, graphics: " + SystemInfo.graphicsDeviceName);
			UnityEngine.Debug.LogException(new Exception(SelfTest));   // proves exceptions reach OnLog
		}
		if (now - started > limit) { Finish("TIMEOUT in phase " + lastPhase + (launched ? "" : " (battle never launched)")); return; }
		if (exceptions.Values.Sum() > 500) { Finish("stopped: exceptions every frame"); return; }
		if (!EditorApplication.isPlaying) return;
		string scenes = string.Join("+", Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount).Select(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).name).ToArray());
		if (scenes != lastScenes) { lastScenes = scenes; Note("scenes: " + scenes); }
		if (now < stepAt) return;
		stepAt = now + 0.05;
		try { Step(); }
		catch (Exception e) { Finish("BOT ERROR " + e); }
	}

	private static void Wait(double seconds) { stepAt = EditorApplication.timeSinceStartup + seconds; }

	// BOT_ZOOM=all puts each of the player's cards in the hand by itself and takes a picture of it.
	private static bool ZoomAll(BattlePhase phase)
	{
		if (Env("BOT_ZOOM", "") != "all" || phase != BattlePhase.P1Setup) return false;
		string[] ids = Env("BOT_PLAYER_CARDS", "").Split(',');
		if (zoomStep == ids.Length * 3) { Finish("every card pictured"); return true; }
		if (zoomStep % 3 == 0)
		{
			foreach (CardItem old in GameState.Instance.GetHand(PlayerType.User).ToArray()) GameState.Instance.RemoveCardFromHand(PlayerType.User, old);
			GameState.Instance.PlaceCardInHand(PlayerType.User, new CardItem(CardDataManager.Instance.GetCard(ids[zoomStep / 3])));
			zoomStep++;
			Wait(0.4);
			return true;
		}
		CWTBTapToBringForward card = UnityEngine.Object.FindObjectsByType<CWTBTapToBringForward>(FindObjectsSortMode.None).FirstOrDefault(c => c.card != null && c.card.Form.ID == ids[zoomStep / 3]);
		if (card == null) { Finish("not in hand: " + ids[zoomStep / 3]); return true; }
		if (zoomStep % 3 == 1) card.PlayZoomTween(true);
		else
		{
			// The panel fills itself in when it opens, so it has to be closed before the next card.
			GameObject panel = PanelManagerBattle.GetInstance().zoomCard;
			if (!panel.GetComponentsInChildren<UILabel>().Any(l => l.text.Contains(card.card.Form.Name))) { Finish("the enlarged card is not " + card.card.Form.Name); return true; }
			Shot("card-" + card.card.Form.Name);
			card.PlayZoomTween(false);
			panel.SetActive(false);
		}
		Wait(zoomStep % 3 == 1 ? 0.8 : 0.4);
		zoomStep++;
		return true;
	}

	// Pictures of the enlarged card in hand and its notes.
	private static bool ZoomStep(BattlePhase phase)
	{
		if (zoomStep > 2 || phase != BattlePhase.P1Setup) return false;
		CWTBTapToBringForward card = UnityEngine.Object.FindObjectsByType<CWTBTapToBringForward>(FindObjectsSortMode.None).Where(c => c.card != null).OrderByDescending(c => c.card.Form.ID == Env("BOT_ZOOM", "")).ThenByDescending(c => CardText.Notes(c.card).Length).FirstOrDefault();
		if (card == null) return false;
		if (zoomStep == 0) card.PlayZoomTween(true);
		if (zoomStep == 1) { Shot("card-" + card.card.Form.Name); card.PlayZoomTween(false); }
		if (zoomStep == 2) Check(GameObject.Find("Notes") == null, "the card's notes go when it is put back");
		zoomStep++;
		Wait(1.5);
		return true;
	}

	private static int zoomStep;

	// Taps an enemy creature, as a player does to read its card.
	private static bool TapStep(BattlePhase phase)
	{
		if (tapStep > 2 || phase != BattlePhase.P1Setup) return false;
		CWCommandCardSet foe = UnityEngine.Object.FindObjectsByType<CWCommandCardSet>(FindObjectsSortMode.None).FirstOrDefault(c => c.creatureFlag && c.playerType == 1 && GameState.Instance.LaneHasCreature(1, c.lane - 1));
		if (foe == null) return false;
		if (tapStep == 0) foe.SendMessage("OnClick");
		if (tapStep == 1) { Shot("tapped"); foe.cardFillScript.closeButton.SendMessage("OnClick"); }
		if (tapStep == 2) Check(GameObject.Find("Notes") == null, "the tapped creature's notes go with its panel");
		tapStep++;
		Wait(2);
		return true;
	}

	private static int tapStep;

	private static void Step()
	{
		if (!launched && deckStep >= 0) { DeckBuilder(); return; }
		if (!launched) { TryLaunch(); return; }
		if (runNation.Length > 0 && RunStep()) return;
		LandscapeManagerScript lands = LandscapeManagerScript.GetInstance();
		BattlePhaseManager phaseMgr = BattlePhaseManager.GetInstance();
		if (lands == null || phaseMgr == null || !GameState.Instance.IsSetUp || GameState.Instance.LandscapeManager == null) return;

		if (ringTap.Length > 0 && TapRing()) return;

		if (Env("BOT_SIM", "") == "1")
		{
			finished = true;
			string result = BattleSim.Run();
			if (exceptions.Count > 0) result += "\nlogged exceptions:\n" + string.Join("\n", exceptions.Select(e => "  x" + e.Value + " " + e.Key).ToArray());
			File.WriteAllText(Path.Combine(Dir, "report.txt"), result);
			SessionState.SetBool(Active, false);
			EditorApplication.Exit(result.Contains("failed games: 0") && exceptions.Count == 0 ? 0 : 1);
			return;
		}

		BattlePhase phase = phaseMgr.Phase;
		int turn = GameDataScript.GetInstance().Turn;
		if (speed > 1f && Time.timeScale == 1f) Time.timeScale = speed;
		if (shotName != null && EditorApplication.timeSinceStartup >= shotAt) { Shot(shotName); shotName = null; }
		TrackDamage(phase);
		if (phase != lastPhase || turn != lastTurn)
		{
			phases.Add(phase.ToString());
			Note("turn " + turn + "  " + phase + "  HP " + GameState.Instance.GetHealth(PlayerType.User) + " vs " + GameState.Instance.GetHealth(PlayerType.Opponent));
			if (phase == BattlePhase.P1Setup && turn != lastShotTurn) { lastShotTurn = turn; Shot("turn" + turn); }
			if (runNation.Length > 0 && phase.ToString().StartsWith("Result_")) { lastPhase = phase; Wait(0.5); return; }
			if (phase.ToString().StartsWith("Result_") || phase == BattlePhase.GameOver) { Shot("end"); Finish("battle ended: " + phase); return; }
			lastPhase = phase;
			lastTurn = turn;
		}
		if (runNation.Length > 0) HurryFight(phase, turn);
		if (turn > maxTurns) { Finish("stopped after " + maxTurns + " turns"); return; }

		if (!placed) { PlaceLandscapes(lands); return; }
		if (!spun) { Spin(); return; }
		if (!readied) { Ready(); return; }
		int magic = int.Parse(Env("BOT_MAGIC", "0"));
		if (magic > 0 && GameState.Instance.CurrentMagicPoints < magic) GameState.Instance.CurrentMagicPoints = magic;
		if (PickDiscard()) return;
		if (flooping) { ContinueFloop(phase); return; }
		if (ZoomAll(phase) || ZoomStep(phase) || TapStep(phase)) return;
		if (phase == BattlePhase.P1Setup) PlayerTurn(phaseMgr);
		else if (phase == BattlePhase.LootAfterP1Battle || phase == BattlePhase.LootAfterP2Battle) OpenChest();
		else if (phase == BattlePhase.OutOfCards) Finish("player ran out of cards");
	}

	private static void TryLaunch()
	{
		PlayerInfoScript info = PlayerInfoScript.GetInstance();
		string waiting = "info=" + (info != null) + " decks=" + AIDeckManager.Instance.Loaded + " flags=" + (DebugFlagsScript.GetInstance() != null)
			+ " map=" + UnityEngine.Object.FindObjectsOfType<CWQuestLoad>(true).Length + " quest=" + (QuestManager.Instance.GetQuest(questId) != null)
			+ " deck=" + (info != null && info.DeckManager != null && info.GetSelectedDeck() != null) + " leader=" + (info != null && info.DeckManager != null && info.GetSelectedDeck() != null && info.GetSelectedDeck().Leader != null);
		if (waiting != lastWaiting) { lastWaiting = waiting; Note("waiting: " + waiting); }
		if (info == null || info.DeckManager == null || !AIDeckManager.Instance.Loaded || DebugFlagsScript.GetInstance() == null) return;
		if (UnityEngine.Object.FindObjectsOfType<CWQuestLoad>(true).Length == 0) return;
		QuestData quest = QuestManager.Instance.GetQuest(questId);
		if (quest == null || info.GetSelectedDeck() == null || info.GetSelectedDeck().Leader == null) return;

		if (Env("BOT_DECK_BUILDER", "") == "1" && deckStep == -1) { deckStep = 0; Wait(12); return; }   // let the startup logos finish
		if (runNation.Length > 0)
		{
			// Past the logos and the first start's terms screen, to "Tap anywhere to start".
			if (!runReady) { runReady = true; info.AcceptTOS(); info.AcceptPP(); }
			if (MenuController.GetInstance().MenuState != MenuController.MenuStates.Start) { Wait(0.5); return; }
		}

		DebugFlagsScript.GetInstance().stopTutorial = true;
		GlobalFlags.Instance.stopTutorial = true;
		info.AutoBattleSetting = ringTap.Length == 0;
		// Skip the cutscene that plays before a quest's first win.
		if (quest.NisPreLaunch != null) typeof(QuestData).GetProperty("NisPreLaunch").SetValue(quest, null, null);
		PlayerInfoScript saved = PlayerInfoScript.GetInstance();
		Note("save at the menu: " + saved.DeckManager.CardCount() + " cards, box " + saved.MaxInventory + ", " + saved.Coins + " coins, " + saved.Gems + " gems, own nation cards: " + string.Join(" ", saved.DeckManager.Inventory.Where(c => c.Form.ID.Contains("NC3_") || c.Form.ID.Contains("NC4_") || c.Form.ID.Contains("NC5_") || c.Form.ID.Contains("NC6_")).Select(c => c.Form.ID.Replace("Creature_", string.Empty)).ToArray()));
		Shot("menu");
		if (runNation.Length > 0)
		{
			launched = true;
			MenuController.GetInstance().SwitchToMainMenu();
			Func<bool> entrance = () => GameObject.Find("Expedition") != null;
			runSteps.Enqueue(() =>
			{
				var calendar = UnityEngine.Object.FindFirstObjectByType<CalendarGiftController>();
				if (calendar == null) return;
				Check(!entrance(), "no entrance over a pop-up");
				Shot("run-popup");
				calendar.CalendarHide.Play(true);
				Wait(3);
			});
			// The starter pack arrives a moment after the menu does.
			runSteps.Enqueue(() => { Check(entrance(), "entrance on the main menu"); ownedBefore = Owned(PlayerInfoScript.GetInstance()); Note("owned before: " + ownedBefore); Shot("run-entrance"); if (!entrance()) Finish("BOT ERROR: no way in"); });
			Wait(3);
			return;
		}
		Deck deck = info.GetSelectedDeckCopy();
		if (playerDeckId.Length > 0)
		{
			LeaderItem leader = deck.Leader;
			deck = AIDeckManager.Instance.GetDeckCopy(playerDeckId);
			deck.Leader = leader;
		}
		string mine = Env("BOT_PLAYER_NATION", ""), theirs = Env("BOT_ENEMY_NATION", "");
		if (mine.Length > 0) deck = NationDeck(mine, deck.Leader);
		if (Env("BOT_PLAYER_CARDS", "").Length > 0) deck = CardDeck(Env("BOT_PLAYER_CARDS", "").Split(','), deck.Leader);
		Deck enemy = theirs.Length > 0 ? NationDeck(theirs, LeaderManager.Instance.CreateLeader(quest.LeaderID, 1)) : null;
		if (Env("BOT_ENEMY_CARDS", "").Length > 0) enemy = CardDeck(Env("BOT_ENEMY_CARDS", "").Split(','), LeaderManager.Instance.CreateLeader(quest.LeaderID, 1));
		var go = new GameObject("BattleBot", typeof(AudioSource), typeof(NisLaunchHelper), typeof(QuestLaunchHelper));
		UnityEngine.Object.DontDestroyOnLoad(go);
		go.GetComponent<QuestLaunchHelper>().LaunchQuest(questId, deck, enemy);
		launched = true;
		Note("launched quest " + questId + ", enemy deck " + quest.OpponentDeckID + ", player deck " + (playerDeckId.Length > 0 ? playerDeckId : "(selected)"));
	}

	private static string Owned(PlayerInfoScript info)
	{
		return info.DeckManager.Inventory.Count + " cards, " + info.Coins + " coins, " + info.Gems + " gems, " + info.GetSelectedDeck().Leader.XP + " xp, quest " + info.GetCurrentQuest().QuestID + ", selected deck " + info.GetSelectedDeck().CardCount();
	}

	private static readonly HashSet<RunStop> runSeen = new HashSet<RunStop> { RunStop.Battle };

	// One click on the Expedition's screens. False while a fight is on.
	private static bool RunStep()
	{
		if (RunBattle.InProgress)
		{
			if (!runFight)
			{
				runFight = true;
				runFights++;
				placed = spun = readied = flooping = false;
				lastPhase = BattlePhase.Start;
				lastTurn = lastShotTurn = -1;
				Note("fight " + runFights + ": " + RunState.Current.Here.Stop + " against " + RunState.Current.Here.Enemy + ", quest " + GameState.Instance.ActiveQuest.QuestID + ", health " + GameState.Instance.GetHealth(PlayerType.User) + "/" + GameState.Instance.GetMaxHealth(PlayerType.User) + " vs " + GameState.Instance.GetHealth(PlayerType.Opponent));
			}
			return false;
		}
		RunScreen screen = UnityEngine.Object.FindFirstObjectByType<RunScreen>();
		if (runFight)
		{
			if (!screen.IsOpen) return true;
			runFight = false;
			RunState now = RunState.Current;
			Note("back on the map: health " + now.Health + ", busy " + now.Busy + ", end " + now.End);
			Check(!GlobalFlags.Instance.stopTutorial || DebugFlagsScript.GetInstance().stopTutorial, "tutorial switch put back");
			Wait(1);
			return true;
		}
		Wait(0.4);
		if (runSteps.Count > 0) { runSteps.Dequeue()(); return true; }
		RunState run = RunState.Current;
		Transform root = screen.transform;
		Action<string> click = name => runSteps.Enqueue(() => Click(root.Cast<Transform>().Last(), name));
		Action<string> hover = name => runSteps.Enqueue(() => UnityEngine.EventSystems.ExecuteEvents.Execute(GameObject.Find(name), new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current), UnityEngine.EventSystems.ExecuteEvents.pointerEnterHandler));
		Action<string> shot = name => runSteps.Enqueue(() => Shot("run-" + name));
		if (!screen.IsOpen)
		{
			Click(root, "Expedition");
			return true;
		}
		Transform page = root.Cast<Transform>().Last(t => t.name != "Expedition");
		switch (page.name)
		{
		case "Nations":
			shot("Nations");
			click("Nation " + runNation);
			shot("Nations-picked");
			click("Begin");
			// BOT_RUN_ALL=1: every artifact from the start, and an army of forged cards.
			if (Env("BOT_RUN_ALL", "") == "1") runSteps.Enqueue(() =>
			{
				RunState all = RunState.Current;
				foreach (Artifact artifact in Enum.GetValues(typeof(Artifact)))
					if (artifact != Artifact.None && !all.Artifacts.Contains(artifact)) RunRules.Gain(all, artifact);
				all.Deck.RemoveAll(c => CardDataManager.Instance.GetCard(c.Id).Type != CardType.Creature);
				string[] ids = all.Deck.Select(c => c.Id).Distinct().ToArray();
				for (int i = 0; i < all.Deck.Count; i++)
				{
					if (i % 3 == 0) all.Deck[i].Veteran = true;
					if (i % 3 == 1) all.Deck[i].Gear = "Spell_Gear_WarBanner";
					if (i % 3 == 2) all.Deck[i].Floop = ids.First(id => id != all.Deck[i].Id);
				}
				all.Deck.Add(new RunCard("Spell_NC7_ForcedMarch"));
				all.Deck.Add(new RunCard("Spell_Mount_Raptor"));
				click("Deck");
				shot("All-army");
				click("Back");
			});
			// BOT_RUN_AT=Forge: the first step is this kind of stop, with Silver to spend, and the test ends after the second.
			if (Env("BOT_RUN_AT", "").Length > 0) runSteps.Enqueue(() =>
			{
				RunState.Current.Silver = 200;
				foreach (RunNode node in RunState.Current.Map.Where(n => n.Row <= 1))
				{
					node.Stop = (RunStop)Enum.Parse(typeof(RunStop), Env("BOT_RUN_AT", ""));
					node.Enemy = LandscapeType.None;
				}
				click("Deck");
				click("Back");
			});
			// BOT_RUN_LATE=<health>: walks straight to a stable, with that much health left and two mount cards.
			if (Env("BOT_RUN_LATE", "").Length > 0) runSteps.Enqueue(() =>
			{
				RunState late = RunState.Current;
				Func<int, bool> toStable = null;
				toStable = i => late.Map[i].Stop == RunStop.Stable || late.Map[i].Next.Any(toStable);
				while (late.Here == null || late.Here.Next.All(i => late.Map[i].Stop != RunStop.Stable)) { late.At = late.Choices().First(toStable); late.Visited.Add(late.At); }
				late.Health = int.Parse(Env("BOT_RUN_LATE", ""));
				late.Deck.Add(new RunCard("Spell_Mount_Raptor"));
				late.Deck.Add(new RunCard("Spell_Mount_Tyrannosaur"));
				click("Deck");
				click("Back");
			});
			break;
		case "Map":
			// Stables, elites and armories first, to see everything.
			if (Env("BOT_RUN_AT", "").Length > 0 && run.Visited.Count == 2) { Finish("expedition ended: both stops seen"); return true; }
			if (runFights < 3 || run.Busy) shot("Map");
			int next = run.Choices().OrderBy(i => runSeen.Contains(run.Map[i].Stop) ? 2 : run.Map[i].Stop == RunStop.Battle ? 1 : 0).ThenByDescending(i => Ahead(run, i)).First();
			runSeen.Add(run.Map[next].Stop);
			click("Stop " + next);
			if (runFights < 3 || run.Busy) shot("Map-stop");
			click("Go");
			break;
		case "Artifacts":
		{
			int before = run.Artifacts.Count;
			Artifact first = run.Offers[0].Artifacts[0];
			Wait(1);
			shot("Artifacts");
			hover("Take 0");
			shot("Artifacts-notes");
			click("Take 0");
			runSteps.Enqueue(() => Check(run.Artifacts.Count == before + 1 && run.Artifacts.Last() == first, "won " + first));
			break;
		}
		case "Paymaster":
			shot("Paymaster");
			if (run.Stock.Count > 0 && run.Silver >= RunRules.ARTIFACT_PRICE)
			{
				Artifact buy = run.Stock[1];
				click("Buy 1");
				runSteps.Enqueue(() => Check(run.Artifacts.Last() == buy && run.Stock.Count == 0, "bought " + buy + ", Silver left " + run.Silver));
				shot("Paymaster-sold");
				break;
			}
			if (RunRules.CanDrop(run))
			{
				int cards = run.Deck.Count;
				click("Drop");
				shot("Drop");
				click("Card 0");
				runSteps.Enqueue(() => Check(run.Deck.Count == cards - 1, "dropped a card, Silver left " + run.Silver));
				break;
			}
			click("Leave");
			runSteps.Enqueue(() => Check(!run.Busy, "left the Paymaster"));
			break;
		case "Forge":
		{
			shot("Forge");
			var bench = screen.GetComponentsInChildren<RunNotes>().Where(n => n.name.StartsWith("Card ")).ToList();
			if (run.Silver < RunRules.FORGE_PRICE) run.Silver = RunRules.FORGE_PRICE;
			hover(bench[0].name);
			shot("Forge-hover");
			// A twin, gear and another creature: whatever this run hasn't tried, by clicking through the bench.
			List<RunCard> own = run.Deck.OrderBy(card => CardDataManager.Instance.GetCard(card.Id).Type).ThenBy(card => CardDataManager.Instance.GetCard(card.Id).Cost).ThenBy(card => card.Id).ToList();
			var pairs = own.SelectMany(a => own.Where(b => RunRules.FusionOf(a, b) != Fusion.None).Select(b => new[] { a, b })).ToList();
			foreach (Fusion kind in new[] { Fusion.Gear, Fusion.Floop, Fusion.Veteran })
			{
				RunCard[] pair = pairs.LastOrDefault(p => RunRules.FusionOf(p[0], p[1]) == kind);
				if (pair == null) continue;
				click("Card " + own.IndexOf(pair[0]));
				if (kind == Fusion.Gear) shot("Forge-half");
				click("Card " + own.IndexOf(pair[1]));
				shot("Forge-" + kind);
				if (kind == Fusion.Veteran) continue;
				click("Second");
				click("First");
			}
			int size = run.Deck.Count;
			click("Forge it");
			runSteps.Enqueue(() => Wait(0.1));
			shot("Forged-start");
			runSteps.Enqueue(() => Wait(0.1));
			shot("Forged-crash");
			runSteps.Enqueue(() => Wait(1.5));
			shot("Forged");
			runSteps.Enqueue(() => Check(run.Deck.Count == size - 1 && !run.Busy, "forged " + string.Join(", ", run.Deck.Where(c => c.Veteran || c.Gear != null || c.Floop != null).Select(c => c.ToCard().Form.Name).ToArray())));
			click("Done");
			click("Deck");
			shot("Forge-army");
			click("Back");
			break;
		}
		case "Offer":
			shot("Offer-" + run.Here.Stop);
			hover("Take 0");
			shot("Offer-notes");
			int had = run.Deck.Count;
			string wanted = run.Offers[0].Cards[1];
			if (run.Offers[0].Stable)
			{
				click("Take 1");
				shot("Mount");
				click("Saddle");
				shot("Saddle");
				click("Card 0");
				runSteps.Enqueue(() => Check(run.Deck.Count == had && run.Deck.Any(c => c.Mount == wanted), "saddled " + string.Join(",", run.Deck.Where(c => c.Mount == wanted).Select(c => c.Id).ToArray())));
				click("Deck");
				shot("Saddled");
				click("Back");
				break;
			}
			if (run.Visited.Count == 2 && !runSkipped)
			{
				runSkipped = true;
				click("Skip");
				runSteps.Enqueue(() => Check(run.Deck.Count == had, "took none"));
				break;
			}
			click("Take 1");
			runSteps.Enqueue(() => Check(run.Deck.Count == had + 1 && run.Deck.Last().Id == wanted, "took " + wanted));
			break;
		case "Camp":
			shot("Camp");
			if (run.Health < run.MaxHealth / 2)
			{
				int hurt = run.Health;
				click("Rest");
				runSteps.Enqueue(() => Check(run.Health > hurt, "rested from " + hurt + " to " + run.Health));
				break;
			}
			click("Train");
			shot("Train");
			click("Card 0");
			runSteps.Enqueue(() => Check(run.Deck.Any(c => c.Trained), "trained " + string.Join(",", run.Deck.Where(c => c.Trained).Select(c => c.Id).ToArray())));
			break;
		case "End":
			shot("End");
			click("Deck");
			shot("Army");
			click("Back");
			runSteps.Enqueue(() => Check(JsonUtility.ToJson(RunState.Load()) == JsonUtility.ToJson(run), "the finished run is on disk"));
			runSteps.Enqueue(() => Check(Owned(PlayerInfoScript.GetInstance()) == ownedBefore, "nothing gained before the chest is opened"));
			int found = 0;
			if (runFights > 0 && run.FightsWon > 0)
			{
				click("Chests");
				runSteps.Enqueue(() => { found = screen.GetComponentsInChildren<RunReveal>().Length; Note("chest of " + found); Wait(3); });
				shot("Chest");
				click("Back");
				runSteps.Enqueue(() => Check(RunRecord.Current.Chests.Count == 0, "chest is gone"));
			}
			click("Close");
			runSteps.Enqueue(() =>
			{
				Check(!screen.IsOpen && RunState.Load() == null, "closing the end screen forgets the run");
				Shot("run-after");
				Note("menu state " + MenuController.GetInstance().MenuState + ", entrance " + (GameObject.Find("Expedition") != null));
				Check(UnityEngine.Object.FindObjectsByType<UICamera>(FindObjectsSortMode.None).Any(c => c.enabled), "the menu works again");
				string owned = Owned(PlayerInfoScript.GetInstance());
				int cardsBefore = int.Parse(ownedBefore.Split(' ')[0]);
				Check(owned == (cardsBefore + found) + ownedBefore.Substring(ownedBefore.IndexOf(' ')), "only the chest's cards were added: " + owned);
				Note("commanders: " + LeaderManager.Instance.leaders.Count);
				Finish("expedition ended: " + run.End + " after " + runFights + " fights");
			});
			break;
		default:
			Check(false, "unexpected page " + page.name);
			Finish("BOT ERROR: unexpected page " + page.name);
			break;
		}
		return true;
	}

	// How many kinds of stops not seen yet are ahead of this one.
	private static int Ahead(RunState run, int stop)
	{
		return run.Map[stop].Next.Select(i => (runSeen.Contains(run.Map[i].Stop) ? 0 : 1) + Ahead(run, i)).DefaultIfEmpty(0).Max();
	}

	// Presses a button of ours after checking that a click there would really reach it.
	private static bool Click(Transform root, string name)
	{
		var button = root.GetComponentsInChildren<UnityEngine.UI.Button>().LastOrDefault(b => b.name == name);
		if (button == null) { Note("no button " + name + " yet"); Wait(0.5); return false; }
		Canvas.ForceUpdateCanvases();
		var events = UnityEngine.EventSystems.EventSystem.current;
		var hits = new List<UnityEngine.EventSystems.RaycastResult>();
		if (events != null) events.RaycastAll(new UnityEngine.EventSystems.PointerEventData(events) { position = button.transform.position }, hits);
		bool reached = hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(button.transform);
		if (!reached) Check(false, "a click on " + name + " lands on " + (hits.Count == 0 ? "nothing" : hits[0].gameObject.name));
		Note("click " + name);
		button.onClick.Invoke();
		return true;
	}

	// BOT_RUN_WIN=1 makes enemies weak and keeps you alive, to get through a whole run. The second fight is left once
	// through the pause menu's quit button, and tried again.
	private static void HurryFight(BattlePhase phase, int turn)
	{
		GameState game = GameState.Instance;
		if (phase != BattlePhase.P1Setup || turn == runTurn) return;
		runTurn = turn;
		if (runFights == 2 && !runQuit)
		{
			runQuit = true;
			runTurn = 0;
			Note("quitting this fight");
			new GameObject("Quit", typeof(CWReturnToMainMenu)).SendMessage("OnClick");
			Wait(1);
			return;
		}
		if (Env("BOT_RUN_WIN", "") == "1" && turn > 1)
		{
			game.SetHealth(PlayerType.Opponent, Math.Min(game.GetHealth(PlayerType.Opponent), 1));
			game.SetHealth(PlayerType.User, Math.Max(game.GetHealth(PlayerType.User), RunState.Current.MaxHealth));
			for (int i = 0; i < 4; i++) if (game.GetLane(PlayerType.Opponent, i).HasCreature()) game.RemoveCardFromPlay(PlayerType.Opponent, i, CardType.Creature);
		}
		// Otherwise the boss fight starts with an empty deck, to run out of cards.
		else if (Env("BOT_RUN_WIN", "") != "1" && RunState.Current.Here.Stop == RunStop.Boss && turn <= 2)
		{
			Deck deck = game.GetDeck(PlayerType.User);
			while (deck.CardCount() > 0) game.DiscardCard(PlayerType.User, deck.DealCard());
			Note("deck emptied");
		}
	}

	// Exactly these cards, repeated, on landscapes that fit them.
	private static Deck CardDeck(string[] ids, LeaderItem leader)
	{
		var deck = new Deck { Name = "Bot_Cards" };
		var lands = ids.Select(id => CardDataManager.Instance.GetCard(id).Faction).Where(f => f != Faction.Universal).ToList();
		for (int i = 0; i < 4; i++) deck.AddLandscape((LandscapeType)lands[i % lands.Count]);
		for (int i = 0; i < 16; i++) deck.AddCard(new CardItem(CardDataManager.Instance.GetCard(ids[i % ids.Length])));
		deck.Leader = leader;
		return deck;
	}

	// Up to 16 of a nation's ordinary creatures, cheapest first, on four of its landscapes.
	private static Deck NationDeck(string nation, LeaderItem leader)
	{
		var type = (LandscapeType)Enum.Parse(typeof(LandscapeType), nation);
		var deck = new Deck { Name = "Bot_" + nation };
		for (int i = 0; i < 4; i++) deck.AddLandscape(type);
		var cards = CardDataManager.Instance.GetCards(CardType.Creature).Where(c => (int)c.Faction == (int)type && c.Quality == Quality.Standard && c.Cost > 0).OrderBy(c => c.Cost).ThenBy(c => c.ID).Take(8).ToList();
		foreach (CardForm card in cards.Concat(cards)) deck.AddCard(new CardItem(card));
		deck.Leader = leader;
		return deck;
	}

	private static GameObject Find(string path)
	{
		return Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.isLoaded && Path3(t).EndsWith(path)).Select(t => t.gameObject).FirstOrDefault();
	}

	private static string Path3(Transform t)
	{
		return (t.parent == null ? "" : (t.parent.parent == null ? "" : t.parent.parent.name + "/") + t.parent.name + "/") + t.name;
	}

	private static void Check(bool ok, string what)
	{
		Note((ok ? "ok: " : "PROBLEM: ") + what);
		if (!ok) problems.Add(what);
	}

	// Builds a deck from all eight nations' cards through the real picker, then checks it survives a save.
	private static void DeckBuilder()
	{
		PlayerInfoScript info = PlayerInfoScript.GetInstance();
		PlayerDeckManager decks = info.DeckManager;
		Deck deck = info.GetSelectedDeck();
		switch (deckStep)
		{
		case 0:
			var fresh = decks.Inventory.Where(c => c.Form.ID.StartsWith("Creature_NC_")).ToList();
			Check(fresh.Count == 18, "starter pack gave " + fresh.Count + " of 18 new-nation cards, " + decks.Inventory.Count + " of " + info.MaxInventory + " cards owned");
			while (deck.CardCount() > 3) deck.RemoveCard(deck.GetCard(deck.CardCount() - 1));
			foreach (CardItem card in fresh.OrderBy(c => c.Form.Cost).Take(12)) deck.AddCard(card);
			decks.DetermineMembership();
			Find("DeckManager UI Panel/TweenController_Build").SendMessage("OnClick", SendMessageOptions.DontRequireReceiver);
			Wait(3);
			break;
		case 1:
			Find("A_0_DeckMenu/1_Custom").SendMessage("OnClick", SendMessageOptions.DontRequireReceiver);
			Wait(3);
			break;
		case 2:
			// The menu's Deck button normally switches these cameras on.
			foreach (Camera cam in Resources.FindObjectsOfTypeAll<Camera>().Where(c => c.gameObject.scene.name == "DeckManagerScene" && c.name.StartsWith("DeckManager UI")))
			{
				cam.gameObject.SetActive(true);
				cam.enabled = true;
			}
			// A fresh save shows the Terms popup over everything; hide it (without accepting) to see the screen.
			foreach (UILabel label in UnityEngine.Object.FindObjectsByType<UILabel>(FindObjectsSortMode.None).Where(l => l.text.Contains("Terms of")))
			{
				Transform t = label.transform;
				while (t.parent != null && t.parent.GetComponent<UIPanel>() == null) t = t.parent;
				Note("hiding popup " + Path3(t));
				(t.parent != null ? t.parent : t).gameObject.SetActive(false);
			}
			Shot("deck-builder");
			int gear = decks.Inventory.Count(c => c.Form.Gear != Gear.None);
			Check(gear == 8, "starter pack gave " + gear + " of 8 pieces of gear");
			Find("BottomButtons/LandscapeButton").SendMessage("OnClick", SendMessageOptions.DontRequireReceiver);
			Wait(2);
			break;
		case 3:
			Shot("picker-before");
			ManualLandscapeToggle[] cards = UnityEngine.Object.FindObjectsByType<ManualLandscapeToggle>(FindObjectsSortMode.None).OrderBy(c => c.LaneID).ToArray();
			Check(cards.Length == 4, "picker shows " + cards.Length + " lane cards");
			if (cards.Length != 4) break;
			var seen = new List<string>();
			UICamera.currentTouchID = -1;
			for (int i = 0; i < 8; i++)
			{
				cards[0].SendMessage("OnClick");
				seen.Add(deck.GetLandscape(0) + "=" + cards[0].LandscapeName.text);
				bool art = cards[0].LandscapeArt.atlas.GetSprite(cards[0].LandscapeArt.spriteName) != null;
				if (!art) Check(false, "no picture " + cards[0].LandscapeArt.spriteName);
			}
			Check(seen.Distinct().Count() == 8, "tapping reaches: " + string.Join(", ", seen.ToArray()));
			LandscapeType now = deck.GetLandscape(0);
			cards[0].SendMessage("OnClick");
			UICamera.currentTouchID = -2;
			cards[0].SendMessage("OnClick");
			UICamera.currentTouchID = -1;
			Check(deck.GetLandscape(0) == now, "right click goes back");
			LandscapeType[] want = { LandscapeType.Emerald, LandscapeType.Frostfang, LandscapeType.Sapphire, LandscapeType.Swamp };
			for (int lane = 0; lane < 4; lane++)
				for (int i = 0; i < 8 && deck.GetLandscape(lane) != want[lane]; i++) cards[lane].SendMessage("OnClick");
			Check(Enumerable.Range(0, 4).All(l => deck.GetLandscape(l) == want[l]), "picked Emerald/Frostfang/Sapphire/Swamp by tapping");
			Wait(0.5);
			break;
		case 4:
			Shot("picker-after");
			string before = decks.Serialize();
			var saved = JsonFx.Json.JsonReader.Deserialize<Dictionary<string, object>>(before);
			var loaded = new PlayerDeckManager();
			loaded.InventoryFromDict(saved);
			Check(loaded.Serialize().Substring(0, 200) == before.Substring(0, 200) && loaded.Inventory.Count == decks.Inventory.Count, "deck and cards survive save and load");
			break;
		default:
			deckStep = -2;
			return;
		}
		deckStep++;
	}

	// Taps the battle ring where BOT_RING says (Hit, Crit or Miss, whichever of them is there) and notes
	// what came of it. True while the ring is turning.
	private static bool TapRing()
	{
		CWBattleSequenceController ring = CWBattleSequenceController.GetInstance();
		if (ring == null) return false;
		if (ringResult != null && EditorApplication.timeSinceStartup >= ringCheckAt)
		{
			Note(ringResult + " -> " + LaneHealth());
			ringResult = null;
			ring.roundLimit = 1000000;
		}
		if (!ring.animateFlag) return false;
		float at = ring.currentAngle;
		bool hit = at >= ring.hitAreaStart && at < ring.hitAreaEnd, crit = at >= ring.critAreaStart && at <= ring.critAreaEnd;
		if (ring.round < 4 && !(ringTap == "Hit" ? hit : ringTap == "Crit" ? crit : !hit && !crit)) return true;
		bool attack = ring.player == PlayerType.User;
		ringLane = attack ? ring.lane : 3 - ring.lane;
		ringResult = (attack ? "you attack" : "you defend") + " in lane " + ringLane + ", ring " + (ring.hitAreaEnd - ring.hitAreaStart).ToString("0.00") + "/" + (ring.critAreaEnd - ring.critAreaStart).ToString("0.00")
			+ ", " + (hit ? "Hit" : crit ? "Crit" : "Miss") + ": " + LaneHealth();
		if (rings.Add(ringResult.Split(':')[0].Split(',')[1])) Shot("ring");
		// Lets the game's own waiting loop stop the ring, as a tap does, so the battle waits for the attack.
		ring.animateFlag = false;
		ring.roundLimit = ring.round;
		ringCheckAt = EditorApplication.timeSinceStartup + 1.7 / speed;
		return true;
	}

	private static string LaneHealth()
	{
		GameState game = GameState.Instance;
		Func<PlayerType, int, string> show = (side, lane) =>
		{
			CreatureScript c = game.GetCreature(side, lane);
			return game.GetHealth(side) + (c == null ? "" : " (" + c.ATK + " attack, " + c.Health + " health" + (c.GearCard == null ? "" : ", " + c.GearCard.Form.Name) + ")");
		};
		return "you " + show(PlayerType.User, ringLane) + " enemy " + show(PlayerType.Opponent, 3 - ringLane);
	}

	private static void PlaceLandscapes(LandscapeManagerScript lands)
	{
		if (lands.ReadyButton == null || !lands.ReadyButton.scene.isLoaded) return;
		Shot("landscapes");
		for (int i = 0; i < 4; i++)
		{
			GameState.Instance.SetLandscape(PlayerType.User, i, GameState.Instance.GetLandscapeInDeck(PlayerType.User, i));
			lands.populatedLandscapeCount++;
		}
		lands.UpdateLandscapes();
		lands.ReadyButton.SendMessage("OnClick", SendMessageOptions.DontRequireReceiver);
		placed = true;
		Note("lanes: " + Lanes(PlayerType.User));
		Wait(3);
	}

	private static string Lanes(PlayerType p)
	{
		return string.Join("/", Enumerable.Range(0, 4).Select(i => GameState.Instance.GetLandscapeType(p, i).ToString()).ToArray());
	}

	private static void Spin()
	{
		var bottle = UnityEngine.Object.FindObjectOfType<CWKetchupBottleScript>();
		if (bottle == null) return;
		bottle.SetSpinFlag();
		spun = true;
		Wait(1);
	}

	private static void Ready()
	{
		var bottle = UnityEngine.Object.FindObjectOfType<CWKetchupBottleScript>();
		if (bottle == null || GameDataScript.GetInstance().FirstPlayer == 0) return;
		Note("enemy lanes: " + Lanes(PlayerType.Opponent) + ", first player " + GameDataScript.GetInstance().FirstPlayer);
		bottle.battleReadyButton.SendMessage("OnClick", SendMessageOptions.DontRequireReceiver);
		readied = true;
		int hp = (runNation.Length > 0) ? 0 : int.Parse(Env("BOT_HP", "300"));
		if (hp > 0) GameState.Instance.SetHealth(hp, hp);   // long enough to see plenty of combat
		Wait(1);
	}

	// Uses one ready ability the way the FLOOP button does. Returns false when none is ready.
	private static bool Floop()
	{
		GameState game = GameState.Instance;
		foreach (Lane lane in game.GetLanes(PlayerType.User))
		{
			if (!lane.HasCreature() || !game.CanFloopCard(PlayerType.User, lane.GetCreature())) continue;
			CWFloopActionManager mgr = CWFloopActionManager.GetInstance();
			mgr.anim = CreatureManagerScript.GetInstance().Instances[0, lane.Index, 0].GetComponent<Animation>();
			mgr.lane = lane.Index;
			mgr.card = lane.GetCreature().Data;
			mgr.player = 0;
			mgr.StartCoroutine(mgr.PlayFloopAction());
			flooping = true;
			floopStarted = EditorApplication.timeSinceStartup;
			Note("player floops " + lane.GetCreature().Data.Form.Name);
			Wait(1.2 / speed);
			return true;
		}
		return false;
	}

	// Some floops open the discard pile and wait until the player taps a card in it.
	private static bool PickDiscard()
	{
		CWDiscardCard pick = UnityEngine.Object.FindObjectsByType<CWDiscardCard>(FindObjectsSortMode.None).FirstOrDefault(c => c.filterScript != null && c.card != null && !c.filterScript.CardSelected && c.filterScript.CardFilter(c.card));
		if (pick == null) return false;
		Note("  picks " + pick.card.Form.Name + " from the discard pile");
		pick.SendMessage("OnClick");
		Wait(1);
		return true;
	}

	private static void ContinueFloop(BattlePhase phase)
	{
		GameState game = GameState.Instance;
		if (phase == BattlePhase.P1SetupLanePlyr || phase == BattlePhase.P1SetupLaneOpp)
		{
			var listener = (CardScript)typeof(GameState).GetField("TargetingListener", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(game);
			PlayerType side = phase == BattlePhase.P1SetupLanePlyr ? PlayerType.User : PlayerType.Opponent;
			Lane target = listener == null ? null : game.GetLanes(side).OrderBy(l => l.HasCreature() && (l.GetCreature().GearCard != null || l.GetCreature().SteedCard != null)).FirstOrDefault(l => listener.SelectionFilter(l));
			if (target != null && listener.Flooping) { Note("  targets lane " + target.Index); game.SelectTarget(target.Index); Wait(0.5); return; }
		}
		double waited = EditorApplication.timeSinceStartup - floopStarted;
		if (phase == BattlePhase.LootAfterP1Battle || phase == BattlePhase.LootAfterP2Battle) { OpenChest(); return; }
		if (phase == BattlePhase.P1Setup && !UICamera.useInputEnabler)
		{
			flooping = false;
			// A look at the board after every new spell.
			if (cast.StartsWith("Spell_NC7_")) Shot("after-" + cast.Substring(10));
			cast = "";
			if (Env("BOT_CAST", "") != "" && toCast.Count == 0) maxTurns = Math.Min(maxTurns, GameDataScript.GetInstance().Turn + 1);
		}
		else if (waited > 15) { problems.Add("a floop never finished, phase " + phase); flooping = false; }
	}

	// BOT_CAST: three creatures of our own first, then each of those spells is put into the hand and cast as soon as it can be.
	private static bool GiveSpell()
	{
		GameState game = GameState.Instance;
		if (toCast.Count == 0) return false;
		List<CardItem> hand = game.GetHand(PlayerType.User);
		if (hand.Count > 5) hand.RemoveRange(0, hand.Count - 5);
		if (game.GetLanes(PlayerType.User).Count(l => l.HasCreature()) < 3)
		{
			foreach (Lane lane in game.GetLanes(PlayerType.User).Where(l => !l.HasCreature()))
			{
				CardForm form = Env("BOT_PLAYER_CARDS", "").Split(',').Select(id => CardDataManager.Instance.GetCard(id)).FirstOrDefault(f => f.Type == CardType.Creature && f.CanPlay(PlayerType.User, lane.Index));
				if (form == null) continue;
				var card = new CardItem(form);
				hand.Add(card);
				Note("player plays " + form.Name + " in lane " + lane.Index);
				game.Summon(PlayerType.User, lane.Index, card);
				Wait(1.5);
				return true;
			}
		}
		for (int tries = toCast.Count; tries > 0; tries--)
		{
			string id = toCast.Dequeue();
			CardForm form = CardDataManager.Instance.GetCard(id);
			if (!form.CanPlay(PlayerType.User, -1)) { toCast.Enqueue(id); continue; }
			var card = new CardItem(form);
			hand.Add(card);
			Note("player casts " + form.Name + ", " + toCast.Count + " more to come");
			cast = id;
			// Rare ones get the leader's entrance first; the spin of an ordinary card needs a real one in the hand.
			if (form.Rarity >= 5) CWPlayerHandsController.GetInstance().TriggerSpell(PlayerType.User, card);
			else PanelManagerBattle.GetInstance().StartCoroutine(PanelManagerBattle.GetInstance().PlaySpellFx(card, PlayerType.User));
			flooping = true;
			floopStarted = EditorApplication.timeSinceStartup;
			Wait(1.2 / speed);
			return true;
		}
		return false;
	}

	// Play the best creature or building that fits, one per step; end the turn when nothing does.
	private static void PlayerTurn(BattlePhaseManager phaseMgr)
	{
		GameState game = GameState.Instance;
		if (game.IsSummoning(PlayerType.User)) return;
		if (Env("BOT_FLOOP", "") != "0" && Floop()) return;
		if (GiveSpell()) return;
		foreach (CardItem card in game.GetHand(PlayerType.User).OrderByDescending(c => c.Form.Cost).ToList())
		{
			bool mount = card.Form.Steed != Steed.None;
			if ((mount || card.Form.Gear != Gear.None) && game.GetLanes(PlayerType.User).Any(l => l.HasCreature() && (mount ? l.GetCreature().SteedCard == null && Mounts.CanRide(l.GetCreature().Data.Form) : l.GetCreature().GearCard == null)) && card.Form.CanPlay(PlayerType.User, -1))
			{
				Note("player plays " + card.Form.Name);
				Count(played, mount ? "player mount" : "player gear", 1);
				// What happens once a spell card has been dragged onto the board.
				PanelManagerBattle panels = PanelManagerBattle.GetInstance();
				panels.StartCoroutine(panels.PlaySpellFx(card, PlayerType.User));
				flooping = true;
				floopStarted = EditorApplication.timeSinceStartup;
				Wait(1.2 / speed);
				return;
			}
			if ((card.Form.ID.StartsWith("Spell_NC2_") || card.Form.ID.StartsWith("Spell_NC7_")) && card.Form.CanPlay(PlayerType.User, -1))
			{
				Note("player casts " + card.Form.Name);
				cast = card.Form.ID;
				PanelManagerBattle.GetInstance().StartCoroutine(PanelManagerBattle.GetInstance().PlaySpellFx(card, PlayerType.User));
				flooping = true;
				floopStarted = EditorApplication.timeSinceStartup;
				Wait(1.2 / speed);
				return;
			}
			if (card.Form.Type != CardType.Creature && card.Form.Type != CardType.Building) continue;
			// Lanes facing an enemy creature first, so creatures actually fight each other.
			foreach (Lane lane in game.GetLanes(PlayerType.User).OrderByDescending(l => l.OpponentLane.HasCreature()))
			{
				if (lane.HasCard(card.Form.Type) || !card.Form.CanPlay(PlayerType.User, lane.Index)) continue;
				Count(played, "player " + card.Form.Faction, 1);
				Note("player plays " + card.Form.Name + " in lane " + lane.Index);
				game.Summon(PlayerType.User, lane.Index, card);
				Wait(1);
				return;
			}
		}
		var branch = UnityEngine.Object.FindObjectsOfType<CWP1SetupBranch>(true).FirstOrDefault();
		if (branch == null || !branch.gameObject.activeInHierarchy) return;
		branch.Advance();
		Wait(1);
	}

	// A beaten creature can leave a chest that the player has to tap before the battle continues.
	private static void OpenChest()
	{
		foreach (var chest in UnityEngine.Object.FindObjectsOfType<CWLootingSequenceTrigger>())
		{
			Collider col = chest.GetComponent<Collider>();
			if (chest.awarded || col == null || !col.enabled) continue;
			Note("opens chest in lane " + chest.lane);
			Shot("chest");
			chest.SendMessage("OnClick", SendMessageOptions.DontRequireReceiver);
			Wait(1);
			return;
		}
	}

	private static void TrackDamage(BattlePhase phase)
	{
		foreach (PlayerType side in new PlayerType[] { PlayerType.User, PlayerType.Opponent })
		{
			foreach (Lane lane in GameState.Instance.GetLanes(side))
			{
				if (lane == null || !lane.HasCreature()) continue;
				CreatureScript c = lane.GetCreature();
				int before;
				if (c.Flooped && !flooped.Contains(c)) { flooped.Add(c); Count(floops, (side == PlayerType.User ? "player " : "enemy ") + c.Data.Form.Name, 1); }
				if (!c.Flooped) flooped.Remove(c);
				if (!damage.TryGetValue(c, out before) && side == PlayerType.Opponent) Count(played, "enemy " + c.Data.Form.Faction, 1);
				if (c.Health <= 0 && dead.Add(c)) Note((side == PlayerType.User ? "player " : "enemy ") + c.Data.Form.Name + " in lane " + lane.Index + " dies" + (phase.ToString().EndsWith("1Battle") == (side == PlayerType.User) ? " in its own attack or from poison" : "") + ", poison " + c.Poison);
				if (c.GearCard != null && geared.Add(c)) Note((side == PlayerType.User ? "player " : "enemy ") + c.Data.Form.Name + " in lane " + lane.Index + " wears " + c.GearCard.Form.Name);
				if (c.Damage > before && (phase == BattlePhase.P1Battle || phase == BattlePhase.P2Battle))
				{
					string by = c.Enemy == null ? "?" : c.Enemy.Data.Form.Faction.ToString();
					Count(combatDamage, (side == PlayerType.User ? "enemy " : "player ") + by + " hit " + c.Data.Form.Faction, c.Damage - before);
				}
				damage[c] = c.Damage;
			}
		}
	}

	private static void Count(IDictionary<string, int> bag, string key, int n)
	{
		int old;
		bag.TryGetValue(key, out old);
		bag[key] = old + n;
	}

	// Batch mode has no Game window, so draw every active camera into a texture in depth order.
	private static void Shot(string name)
	{
		if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null || shots >= (runNation.Length > 0 || Env("BOT_ZOOM", "") == "all" || Env("BOT_CAST", "") != "" ? 60 : 30)) return;
		var rt = new RenderTexture(1280, 720, 24);
		foreach (Camera cam in Camera.allCameras.Where(c => c.targetTexture == null).OrderBy(c => c.depth))
		{
			cam.targetTexture = rt;
			cam.Render();
			cam.targetTexture = null;
		}
		// Our own screens are drawn over all cameras, so they need one here.
		foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).OrderBy(c => c.sortingOrder))
		{
			Camera lens = new GameObject("Lens").AddComponent<Camera>();
			lens.clearFlags = CameraClearFlags.Depth;
			lens.cullingMask = 1 << canvas.gameObject.layer;
			lens.transform.position = new Vector3(0f, 9000f, 0f);
			lens.targetTexture = rt;
			canvas.renderMode = RenderMode.ScreenSpaceCamera;
			canvas.worldCamera = lens;
			Canvas.ForceUpdateCanvases();
			if (canvas.GetComponent<CardNotes>() != null)
			{
				// Its place depends on the shape of the picture.
				Camera[] cams = Camera.allCameras.Where(c => c.targetTexture == null).ToArray();
				foreach (Camera cam in cams) cam.targetTexture = rt;
				canvas.SendMessage("LateUpdate");
				foreach (Camera cam in cams) cam.targetTexture = null;
				Canvas.ForceUpdateCanvases();
			}
			lens.Render();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.worldCamera = null;
			lens.targetTexture = null;
			UnityEngine.Object.DestroyImmediate(lens.gameObject);
		}
		RenderTexture old = RenderTexture.active;
		RenderTexture.active = rt;
		var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
		tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
		RenderTexture.active = old;
		File.WriteAllBytes(Path.Combine(Dir, string.Format("{0:00}-{1}.png", shots++, name)), tex.EncodeToPNG());
		UnityEngine.Object.DestroyImmediate(tex);
		UnityEngine.Object.DestroyImmediate(rt);
	}

	private static void Finish(string result)
	{
		if (toCast.Count > 0) problems.Add("never cast " + string.Join(", ", toCast));
		finished = true;
		outcome = result;
		bool reachedCombat = phases.Contains("P1Battle") || phases.Contains("P2Battle");
		bool ok = captureWorks && problems.Count == 0 && exceptions.Count == 0 && reachedCombat && (combatDamage.Count > 0 || Env("BOT_RUN_WIN", "") == "1") && !result.StartsWith("TIMEOUT") && !result.StartsWith("BOT ERROR");
		var sb = new StringBuilder();
		sb.AppendLine((ok ? "PASS" : "FAIL") + "  " + outcome);
		foreach (string p in problems) sb.AppendLine("PROBLEM: " + p);
		sb.AppendLine("\ncards played:");
		foreach (var p in played) sb.AppendLine("  " + p.Key + ": " + p.Value);
		sb.AppendLine("\ncreature combat damage:" + (combatDamage.Count == 0 ? " NONE" : ""));
		foreach (var p in combatDamage) sb.AppendLine("  " + p.Key + ": " + p.Value);
		if (!captureWorks) sb.AppendLine("\nWARNING: exceptions are not being captured, so this run proves nothing");
		sb.AppendLine("\ntraits used:" + (traits.Count == 0 ? " none" : ""));
		foreach (var p in traits) sb.AppendLine("  " + p.Key + ": " + p.Value);
		sb.AppendLine("\nfloops used:" + (floops.Count == 0 ? " none" : ""));
		foreach (var p in floops) sb.AppendLine("  " + p.Key + ": " + p.Value);
		sb.AppendLine("\nexceptions: " + exceptions.Values.Sum());
		foreach (var p in exceptions) sb.AppendLine("  x" + p.Value + " " + p.Key);
		sb.AppendLine("\nerrors logged: " + errors.Values.Sum());
		foreach (var p in errors.Take(15)) sb.AppendLine("  x" + p.Value + " " + p.Key);
		sb.AppendLine("\ntimeline:");
		foreach (string l in log) sb.AppendLine("  " + l);
		File.WriteAllText(Path.Combine(Dir, "report.txt"), sb.ToString());
		SessionState.SetBool(Active, false);
		EditorApplication.Exit(ok ? 0 : 1);
	}
}
