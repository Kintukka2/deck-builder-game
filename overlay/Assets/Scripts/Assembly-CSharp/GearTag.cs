using UnityEngine;

// A line under a creature's health bar with its mount, its gear, its stance and what is wrong with it: "Swift Raptor  Venom Fang  On guard  Poison 3".
// Text until there are icons.
public class GearTag : MonoBehaviour
{
	private const float BELOW_BAR = 1.25f;      // in label heights
	private const float SIZE = 0.55f;

	private static readonly Color GearColor = new Color(1f, 0.85f, 0.45f);
	private static readonly Color HurtColor = new Color(0.65f, 1f, 0.35f);

	private CreatureScript creature;
	private Transform bar;
	private UILabel label;

	public static void Watch(CreatureScript creature)
	{
		CWCreatureHPBar bar = NationTraitEffect.FindBar(creature);
		if (bar == null || bar.GetComponentInChildren<GearTag>() != null)
		{
			return;
		}
		UILabel source = bar.creatureATK;
		GameObject copy = Instantiate(source.gameObject, source.transform.parent);
		copy.name = "GearTag";
		foreach (UITweener tween in copy.GetComponents<UITweener>())
		{
			Destroy(tween);
		}
		GearTag tag = copy.AddComponent<GearTag>();
		tag.creature = creature;
		tag.bar = bar.transform;
		tag.label = copy.GetComponent<UILabel>();
		tag.label.pivot = UIWidget.Pivot.Center;
		tag.label.effectStyle = UILabel.Effect.Outline;
		tag.label.effectColor = Color.black;
		copy.transform.localScale = source.transform.localScale * SIZE;
		copy.transform.localPosition = NationTraitEffect.BelowBar(bar, BELOW_BAR);
		tag.Update();
	}

	private void Update()
	{
		bool inPlay = creature.CurrentLane != null && creature.CurrentLane.GetCreature() == creature;
		string text = Mounts.RidingName(creature) ?? string.Empty;
		text += (creature.GearCard == null) ? string.Empty : "  " + creature.GearCard.Form.Name;
		text += (creature.Braced > 0) ? "  Braced" : string.Empty;
		text += creature.Guarding ? "  On guard" : string.Empty;
		text += creature.Mourning ? "  Mourning" : string.Empty;
		text += creature.Evading ? "  Evading" : string.Empty;
		text += creature.GameInstance.FormedUp[(int)creature.Owner] ? "  Formed up" : string.Empty;
		bool hurt = creature.CantAttack || creature.Poison > 0;
		text += creature.CantAttack ? "  Stunned" : string.Empty;
		text += (creature.Poison > 0) ? "  Poison " + creature.Poison : string.Empty;
		if (!inPlay || text.Trim().Length == 0)
		{
			Destroy(gameObject);
			return;
		}
		// Messages float through the same spot; the tag steps aside for them.
		label.enabled = bar.GetComponentInChildren<NationTraitEffect>() == null;
		label.text = text.Trim();
		label.color = hurt ? HurtColor : GearColor;
	}
}
