using System;
using UnityEngine;

// Mounted cards are two bodies in one: when the creature should die, one of the two falls and the other
// fights on, weaker. Which cards are mounted, and who survives, is data: "Mount" in db_Creatures.json.
public enum Mount
{
	None,
	Rider,      // the mount dies, the rider fights on and keeps the floop
	Beast       // Pale Covenant: the rider dies, the beast fights on but can't floop
}

public static class Mounts
{
	private const float RIDER_SHARE = 1f / 3f;     // of the card's attack and health
	private const float BEAST_SHARE = 0.5f;
	private const float RIDER_SIZE = 0.6f;
	private const float BEAST_SIZE = 0.8f;

	public static string Describe(Mount mount)
	{
		switch (mount)
		{
		case Mount.Rider:
			return "Mounted: rider fights on at 1/3.";
		case Mount.Beast:
			return "Mounted: beast fights on at 1/2, no floop.";
		default:
			return string.Empty;
		}
	}

	// A mounted card's attack or health once only one of the two is left.
	public static int Survivor(Mount mount, int stat)
	{
		return (stat <= 0) ? stat : Math.Max(1, Mathf.FloorToInt(stat * (mount == Mount.Beast ? BEAST_SHARE : RIDER_SHARE) + 0.5f));
	}

	public static bool Ready(CreatureScript creature)
	{
		return creature.Data.Form.Mount != Mount.None && !creature.OnFoot;
	}

	// Bonuses, penalties and gear carry over to the survivor; damage and poison don't, and left-over damage is lost.
	public static bool TryFall(CreatureScript creature)
	{
		if (creature.MarkedForDeath || !Ready(creature))
		{
			return false;
		}
		creature.OnFoot = true;
		creature.Damage = 0;
		creature.Poison = 0;
		if (creature.DEF < 1)
		{
			creature.DEFMod = 1 - creature.BaseDEF;
			creature.DEFFactor = 1f;
		}
		bool beast = creature.Data.Form.Mount == Mount.Beast;
		if (beast)
		{
			creature.FloopDisabled = true;
		}
		NationTraits.Report(creature, beast ? "Rider down!" : "Dismounted!", string.Empty, "FX_Battle_AttackDown");
		MountFallen.Shrink(creature, beast ? BEAST_SIZE : RIDER_SIZE);
		if (beast)
		{
			MountFallen.ColorFloopButton((int)creature.Owner, creature.CurrentLane.Index, FloopButtonColor.Red);
		}
		return true;
	}
}

// Until there is art for it, a creature that lost its mount or rider is its own model, smaller.
// Models are reused, so the size has to go back when it leaves play.
public class MountFallen : MonoBehaviour
{
	private Vector3 size;
	private float share;
	private Transform bar;
	private Vector3 barSize;

	public static void Shrink(CreatureScript creature, float share)
	{
		CreatureManagerScript creatures = CreatureManagerScript.GetInstance();
		GameObject model = (creatures == null) ? null : creatures.Instances[(int)creature.Owner, creature.CurrentLane.Index, 0];
		if (model == null)
		{
			return;
		}
		MountFallen fallen = model.AddComponent<MountFallen>();
		// Not the model's size right now: it can be in the middle of an animation.
		fallen.size = Resources.Load<GameObject>("Summons/" + creature.Data.Form.ObjectName).transform.localScale;
		fallen.share = share;
		model.transform.localScale = fallen.size * share;
		SummonScript summon = model.GetComponentInChildren<SummonScript>();
		if (summon != null && summon.hpBar != null && summon.hpBar.transform.IsChildOf(model.transform))
		{
			fallen.bar = summon.hpBar.transform;
			fallen.barSize = fallen.bar.localScale;
			fallen.bar.localScale = fallen.barSize / share;
		}
	}

	// The game's own sign that a creature can't floop.
	public static void ColorFloopButton(int player, int lane, FloopButtonColor color)
	{
		PanelManagerBattle panels = PanelManagerBattle.GetInstance();
		if (panels != null && CWFloopActionManager.GetInstance() != null)
		{
			CWCreatureStatsFloorDisplay display = (player == (int)PlayerType.User) ? panels.P1FloorDisplays[lane] : panels.P2FloorDisplays[lane];
			display.floopButton.GetComponent<CWFloopButtonTextureController>().SetButtonColor(color);
		}
	}

	// Some models' own animations set their size, so this has the last word every frame.
	private void LateUpdate()
	{
		transform.localScale = size * share;
	}

	public static void Restore(GameObject model, int player, int lane)
	{
		MountFallen fallen = model.GetComponent<MountFallen>();
		if (fallen == null)
		{
			return;
		}
		ColorFloopButton(player, lane, FloopButtonColor.Green);
		model.transform.localScale = fallen.size;
		if (fallen.bar != null)
		{
			fallen.bar.localScale = fallen.barSize;
		}
		DestroyImmediate(fallen);
	}
}
