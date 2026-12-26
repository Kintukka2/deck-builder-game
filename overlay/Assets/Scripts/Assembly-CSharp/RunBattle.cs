using System.Collections;
using UnityEngine;

// Plays one fight of a run in the game's own battle scene and brings the result back.
// The battle's reward and defeat screens are skipped: they pay out campaign rewards and sell a revive.
public class RunBattle : MonoBehaviour
{
	// Tells the battle that the campaign's quests, stars, loot and rewards have nothing to do with this fight.
	private class Resolver : BattleResolver
	{
		public QuestData questData { get; set; }

		public int questStars
		{
			get { return -1; }
		}

		public string questConditionId
		{
			get { return null; }
		}

		public bool SkipRegularLogic()
		{
			return true;
		}

		public void GetOverrideDropCard(ref bool dropCard, ref CardItem card)
		{
			dropCard = false;
		}

		// Only the pause menu's quit button gets here. The stop stays unfinished, so the fight can be tried again.
		public void SetResult(PlayerType winner)
		{
			if (instance != null)
			{
				instance.Finish();
			}
		}
	}

	private const float WIN_PAUSE = 3f;         // seconds to watch the loser fall
	private const float LOSE_PAUSE = 2f;

	private static RunBattle instance;

	private bool ended;
	private int restocked;
	private bool hadTutorialsOff;

	public static bool InProgress
	{
		get { return instance != null; }
	}

	public static void Launch(RunState run)
	{
		RunNode node = run.Here;
		QuestData quest = QuestManager.Instance.GetQuest(RunRules.QuestFor(run, node));
		Deck enemy = RunRules.EnemyDeck(run, node);
		enemy.Leader = LeaderManager.Instance.CreateLeader(quest.LeaderID, 1);

		GameObject host = new GameObject("RunBattle");
		DontDestroyOnLoad(host);
		instance = host.AddComponent<RunBattle>();
		instance.hadTutorialsOff = GlobalFlags.Instance.stopTutorial;
		SetTutorialsOff(true);

		GameState game = GameState.Instance;
		game.ResetFromQuestData(quest, RunRules.PlayerDeck(run), enemy);
		game.BattleResolver = new Resolver { questData = quest };
		game.SetHealth(run.MaxHealth, RunRules.EnemyHealth(run, node));
		game.SetHealth(PlayerType.User, run.Health);
		Artifacts.Begin(run.Artifacts, PlayerType.User);
		ArtifactBar.Show(host, run.Artifacts);
		SLOTGameSingleton<SLOTSceneManager>.GetInstance().LoadLevel("LoadingScreen");
	}

	// Instead of the port's offer to reshuffle and heal for a gem.
	public static void OutOfCards()
	{
		RunRules.Restock(GameState.Instance, PlayerType.User, ++instance.restocked);
	}

	private static void SetTutorialsOff(bool off)
	{
		GlobalFlags.Instance.stopTutorial = off;
		if (DebugFlagsScript.GetInstance() != null)
		{
			DebugFlagsScript.GetInstance().stopTutorial = off;
		}
	}

	private void Update()
	{
		BattlePhaseManager phases = BattlePhaseManager.GetInstance();
		if (ended || phases == null)
		{
			return;
		}
		if (phases.Phase == BattlePhase.Result_P2Defeated)
		{
			StartCoroutine(End(true));
		}
		else if (phases.Phase == BattlePhase.Result_P1Defeated)
		{
			StartCoroutine(End(false));
		}
	}

	private IEnumerator End(bool won)
	{
		ended = true;
		UICamera.useInputEnabler = true;        // no clicks on the screens that are about to be skipped
		RunState run = RunState.Current;
		if (won)
		{
			RunRules.Win(run, GameState.Instance.GetHealth(PlayerType.User));
		}
		else
		{
			RunRules.Lose(run);
		}
		run.Save();
		RunRecord.Finish(run);
		yield return new WaitForSeconds(won ? WIN_PAUSE : LOSE_PAUSE);
		UICamera.useInputEnabler = false;
		Time.timeScale = 1f;
		GlobalFlags.Instance.ReturnToMainMenu = true;
		Finish();
		SLOTGameSingleton<SLOTSceneManager>.GetInstance().LoadLevel("AdventureTime");
	}

	// The next menu opens the run's map instead of the campaign's.
	private void Finish()
	{
		ended = true;
		SetTutorialsOff(hadTutorialsOff);
		GlobalFlags.Instance.BattleResult = new BattleResult();
		RunScreen.OpenOnReturn = true;
		instance = null;
		Artifacts.End();
		Destroy(gameObject);
	}
}
