using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The player's artifacts down the left edge of the battle screen. One that does something jumps and says what;
// one that is used up for this battle goes grey. Lives on RunBattle, so it goes when the fight does.
public class ArtifactBar : MonoBehaviour
{
	private const float SIZE = 52f;
	private const float LEFT = 36f;         // from the edge of the screen
	private const float TOP = 38f;
	private const float JUMP = 0.45f;

	private readonly Dictionary<Artifact, Image> badges = new Dictionary<Artifact, Image>();
	private readonly Dictionary<Artifact, float> jumps = new Dictionary<Artifact, float>();
	private RectTransform page;

	public static void Show(GameObject battle, List<Artifact> artifacts)
	{
		GameObject holder = new GameObject("ArtifactBar", typeof(RectTransform));
		holder.transform.SetParent(battle.transform, false);
		Canvas canvas = holder.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 480;
		RunScreen.Scale(holder);
		holder.AddComponent<GraphicRaycaster>();
		ArtifactBar bar = holder.AddComponent<ArtifactBar>();
		bar.page = RunWidgets.Area(holder.transform, "Bar", 0f, 0f, 0f, 0f);
		bar.page.anchorMin = bar.page.anchorMax = new Vector2(0f, 1f);
		bar.page.anchoredPosition = new Vector2(LEFT, -TOP);
		for (int i = 0; i < artifacts.Count; i++)
		{
			bar.badges[artifacts[i]] = RunWidgets.Badge(bar.page, artifacts[i], 0f, -i * (SIZE + 6f), SIZE);
			bar.badges[artifacts[i]].gameObject.AddComponent<CanvasGroup>();
		}
		bar.page.gameObject.SetActive(false);
	}

	private void OnEnable()
	{
		Artifacts.Used += Jump;
	}

	private void OnDisable()
	{
		Artifacts.Used -= Jump;
	}

	private void Jump(Artifact artifact, string what)
	{
		Image badge;
		if (!badges.TryGetValue(artifact, out badge) || !page.gameObject.activeSelf)
		{
			return;
		}
		jumps[artifact] = 0f;
		Text words = RunWidgets.Sign(page, what, SIZE / 2f + 98f, badge.rectTransform.anchoredPosition.y, 180f, 36f, 26, RunWidgets.Gold, TextAnchor.MiddleLeft);
		words.gameObject.AddComponent<RunToast>().Rise = 14f;
	}

	private void Update()
	{
		// Not over the loading screen, nor over the fall of the loser.
		BattlePhaseManager phases = BattlePhaseManager.GetInstance();
		bool playing = phases != null && GameState.Instance.IsSetUp && phases.Phase != BattlePhase.Result_P1Defeated && phases.Phase != BattlePhase.Result_P2Defeated;
		if (page.gameObject.activeSelf != playing)
		{
			page.gameObject.SetActive(playing);
		}
		if (!playing)
		{
			return;
		}
		if (EventSystem.current == null)
		{
			new GameObject("ArtifactEvents", typeof(EventSystem), typeof(StandaloneInputModule)).transform.SetParent(transform, false);
		}
		foreach (KeyValuePair<Artifact, Image> badge in badges)
		{
			float age;
			if (jumps.TryGetValue(badge.Key, out age))
			{
				age += Time.unscaledDeltaTime;
				jumps[badge.Key] = age;
				badge.Value.transform.localScale = Vector3.one * (1f + 0.45f * Mathf.Sin(Mathf.Clamp01(age / JUMP) * Mathf.PI));
			}
			badge.Value.GetComponent<CanvasGroup>().alpha = Artifacts.IsSpent(badge.Key) ? 0.5f : 1f;
		}
	}
}
