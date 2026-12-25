using UnityEngine;

// Shows that a trait or matchup did something: its name floats up over the creature in the
// nation's colour, with one of the game's own particle effects.
public class NationTraitEffect : MonoBehaviour
{
	private const float DURATION = 1.8f;
	private const float RISE = 0.9f;        // in label heights
	private const float BELOW_BAR = 2.0f;   // in label heights
	private const float SIZE = 0.8f;

	// The part of each camera's picture the text must stay in: clear of the edges and of the hand of cards.
	private static readonly Rect Visible = Rect.MinMaxRect(0.25f, 0.4f, 0.75f, 0.85f);

	private UILabel label;
	private Vector3 start;
	private float age;

	public static void Show(CreatureScript creature, string text, string particle)
	{
		CreatureManagerScript creatures = CreatureManagerScript.GetInstance();
		if (creatures == null || creature.CurrentLane == null)
		{
			return;
		}
		int lane = creature.CurrentLane.Index;
		GameObject instance = creatures.Instances[(int)creature.Owner, lane, 0];
		SummonScript summon = (instance == null) ? null : instance.GetComponent<SummonScript>();
		CWCreatureHPBar bar = (summon == null || summon.hpBar == null) ? null : summon.hpBar.GetComponentInChildren<CWCreatureHPBar>(true);
		if (bar == null || bar.creatureATK == null)
		{
			return;
		}
		if (particle != null)
		{
			GameObject fx = CWFloopActionManager.GetInstance().GetSpawnedFX(particle, creatures.Spawn_Points[(int)creature.Owner, lane, 0].gameObject);
			if (fx != null)
			{
				Destroy(fx, 4f);
			}
		}

		// Copying the bar's own label keeps its font, layer and facing. Several at once stack downwards.
		UILabel source = bar.creatureATK;
		int stacked = bar.GetComponentsInChildren<NationTraitEffect>().Length;
		GameObject copy = Instantiate(source.gameObject, source.transform.parent);
		copy.name = "NationTrait";
		NationTraitEffect effect = copy.AddComponent<NationTraitEffect>();
		effect.label = copy.GetComponent<UILabel>();
		effect.label.pivot = UIWidget.Pivot.Center;
		effect.label.text = text;
		effect.label.color = Color.Lerp(FactionManager.Instance.GetFactionData(creature.Data.Form.Faction).FactionColor, Color.white, 0.25f);
		effect.label.effectStyle = UILabel.Effect.Outline;
		effect.label.effectColor = Color.black;
		float height = source.transform.localScale.y;
		copy.transform.localScale = source.transform.localScale * SIZE;
		Vector3 center = (bar.creatureHPBar == null) ? source.transform.localPosition : source.transform.parent.InverseTransformPoint(bar.creatureHPBar.transform.position);
		effect.start = new Vector3(center.x, source.transform.localPosition.y - height * (BELOW_BAR + stacked * SIZE), source.transform.localPosition.z);
		copy.transform.localPosition = effect.start;
	}

	private void Update()
	{
		age += Time.deltaTime;
		if (age >= DURATION)
		{
			Destroy(gameObject);
			return;
		}
		float t = age / DURATION;
		transform.localPosition = start + Vector3.up * (transform.localScale.y * RISE * t);
		label.alpha = Mathf.Clamp01((1f - t) * 3f);
	}

	// Fights are shown split between two cameras that keep moving, so this runs after they have moved.
	private void LateUpdate()
	{
		Camera watching = null;
		Vector3 seen = Vector3.zero;
		float nearest = 1f;                 // further from the middle than this: that camera isn't watching the creature
		foreach (Camera camera in Camera.allCameras)
		{
			if ((camera.cullingMask & (1 << gameObject.layer)) == 0)
			{
				continue;
			}
			Vector3 point = camera.WorldToViewportPoint(transform.position);
			float distance = Mathf.Abs(point.x - 0.5f);
			if (point.z > 0f && distance < nearest)
			{
				watching = camera;
				seen = point;
				nearest = distance;
			}
		}
		if (watching != null)
		{
			seen.x = Mathf.Clamp(seen.x, Visible.xMin, Visible.xMax);
			seen.y = Mathf.Clamp(seen.y, Visible.yMin, Visible.yMax);
			transform.position = watching.ViewportToWorldPoint(seen);
		}
	}
}
