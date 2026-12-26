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

// Mount cards: played on a creature they give it a second life and something extra while it rides. They also
// put a rider that lost its mount back in the saddle. At a Stablemaster a creature gets one for the whole run.
// Which card is which, its attack (val1), health (val2) and text are data: patches/013-stables.sh.
public enum Steed
{
	None,
	Raptor,             // attack
	Triceratops,        // health
	Ankylosaur,         // every attack does HIDE less
	Pterosaur,          // fighting a creature also hits the enemy hero for DIVE
	Tyrannosaur         // both, a lot
}

public static class Mounts
{
	public const int HIDE = 2;
	public const int DIVE = 2;

	private const float RIDER_SHARE = 1f / 3f;     // of the card's attack and health
	private const float BEAST_SHARE = 0.5f;
	private const float RIDER_SIZE = 0.6f;
	private const float BEAST_SIZE = 0.8f;

	public static string Describe(Mount mount)
	{
		switch (mount)
		{
		case Mount.Rider:
			return "When destroyed, the rider fights on with a third of its Attack and Defense.";
		case Mount.Beast:
			return "When destroyed, the beast fights on with half its Attack and Defense, but cannot Floop.";
		default:
			return string.Empty;
		}
	}

	// A mounted card's attack or health once only one of the two is left.
	public static int Survivor(Mount mount, int stat)
	{
		return (stat <= 0) ? stat : Math.Max(1, Mathf.FloorToInt(stat * (mount == Mount.Beast ? BEAST_SHARE : RIDER_SHARE) + 0.5f));
	}

	public static string DescribeSaddle(CardItem card)
	{
		return (card.Saddled == null) ? string.Empty : "\nRiding: " + card.Saddled.Name;
	}

	// Beasts of the Pale Covenant are mounts themselves.
	public static bool CanRide(CardForm card)
	{
		return card.Type == CardType.Creature && card.Mount != Mount.Beast;
	}

	// What this creature is, or was before its mount fell.
	public static Mount KindOf(CreatureScript creature)
	{
		return (creature.SteedCard != null || creature.Hatched) ? Mount.Rider : KindOf(creature.Data);
	}

	public static Mount KindOf(CardItem card)
	{
		return (card.Saddled != null) ? Mount.Rider : card.Form.Mount;
	}

	// The mount card it rides now: one played on it goes before one it was given for good.
	public static CardForm Riding(CreatureScript creature)
	{
		return creature.OnFoot ? null : ((creature.SteedCard != null) ? creature.SteedCard.Form : creature.Data.Saddled);
	}

	public static bool Rides(CreatureScript creature, Steed steed)
	{
		CardForm riding = (creature == null) ? null : Riding(creature);
		return riding != null && riding.Steed == steed;
	}

	public static int BaseATK(CreatureScript creature)
	{
		CardForm riding = Riding(creature);
		return creature.OnFoot ? Survivor(KindOf(creature), creature.Data.OwnATK) : creature.Data.OwnATK + ((riding == null) ? 0 : riding.BaseVal1);
	}

	public static int BaseDEF(CreatureScript creature)
	{
		CardForm riding = Riding(creature);
		return creature.OnFoot ? Survivor(KindOf(creature), creature.Data.OwnDEF) : creature.Data.OwnDEF + ((riding == null) ? 0 : riding.BaseVal2);
	}

	public static bool Ready(CreatureScript creature)
	{
		return KindOf(creature) != Mount.None && !creature.OnFoot;
	}

	// Plays a mount card on a creature. Its wounds stay.
	public static void Saddle(CreatureScript creature, CardItem steed)
	{
		// Playing a card discards it at once, but this one is in play now.
		creature.GameInstance.RemoveCardFromDiscardPile(creature.Owner, steed);
		Drop(creature);
		bool fell = creature.OnFoot;
		creature.SteedCard = steed;
		creature.OnFoot = false;
		// Changing to a frailer mount can't kill.
		creature.Damage = Math.Max(0, Math.Min(creature.Damage, creature.DEF - 1));
		if (fell)
		{
			MountFallen.StandUp(creature);
		}
		GearTag.Watch(creature);
		NationTraits.Report(creature, fell ? "Back in the saddle!" : steed.Form.Name, string.Empty, "FX_Battle_AttackUp");
	}

	// A mount of its own, without a card (Egg Smuggler). Its wounds stay, and so do its Attack and Defense.
	public static void Hatch(CreatureScript creature)
	{
		bool fell = creature.OnFoot;
		creature.Hatched = true;
		creature.OnFoot = false;
		if (fell)
		{
			MountFallen.StandUp(creature);
		}
		GearTag.Watch(creature);
		NationTraits.Report(creature, fell ? "Back in the saddle!" : "Mounted", string.Empty, "FX_Battle_AttackUp");
	}

	// What it rides now, by name, or null.
	public static string RidingName(CreatureScript creature)
	{
		return (creature.SteedCard != null) ? creature.SteedCard.Form.Name : (creature.Hatched && !creature.OnFoot) ? "Hatchling" : null;
	}

	// The played mount leaves its rider: back to its owner's hand, like gear.
	public static void Drop(CreatureScript creature)
	{
		if (creature == null || creature.SteedCard == null)
		{
			return;
		}
		CardItem steed = creature.SteedCard;
		creature.SteedCard = null;
		Gears.Return(creature, steed);
	}

	// Turned into something that can't ride.
	public static void Unhorse(CreatureScript creature)
	{
		creature.OnFoot = KindOf(creature) != Mount.None;
		LoseSteed(creature);
	}

	private static void LoseSteed(CreatureScript creature)
	{
		if (creature.SteedCard != null)
		{
			creature.GameInstance.DiscardCard(creature.Owner, creature.SteedCard);
			creature.SteedCard = null;
		}
	}

	// Ankylosaur. An attack that would do something always does at least 1.
	public static int Hide(int amount)
	{
		return (amount <= 1) ? amount : Math.Max(1, amount - HIDE);
	}

	// Its model is new (Formation.Move) and should show that the mount or the rider is gone.
	public static void ShowFallen(CreatureScript creature)
	{
		if (creature.OnFoot)
		{
			bool beast = KindOf(creature) == Mount.Beast;
			MountFallen.Shrink(creature, beast ? BEAST_SIZE : RIDER_SIZE);
			if (beast)
			{
				MountFallen.ColorFloopButton((int)creature.Owner, creature.CurrentLane.Index, FloopButtonColor.Red);
			}
		}
	}

	// Bonuses, penalties and gear carry over to the survivor; damage and poison don't, and left-over damage is lost.
	public static bool TryFall(CreatureScript creature)
	{
		if (creature.MarkedForDeath || !Ready(creature))
		{
			return false;
		}
		bool beast = KindOf(creature) == Mount.Beast;
		creature.OnFoot = true;
		LoseSteed(creature);
		creature.Damage = 0;
		creature.Poison = 0;
		if (creature.DEF < 1)
		{
			creature.DEFMod = 1 - creature.BaseDEF;
			creature.DEFFactor = 1f;
		}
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

	// Back on a mount: full size again.
	public static void StandUp(CreatureScript creature)
	{
		CreatureManagerScript creatures = CreatureManagerScript.GetInstance();
		GameObject model = (creatures == null) ? null : creatures.Instances[(int)creature.Owner, creature.CurrentLane.Index, 0];
		if (model == null)
		{
			return;
		}
		Restore(model, (int)creature.Owner, creature.CurrentLane.Index);
		if (creature.FloopDisabled)
		{
			ColorFloopButton((int)creature.Owner, creature.CurrentLane.Index, FloopButtonColor.Red);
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
