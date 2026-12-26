using System;
using System.Collections.Generic;
using System.Linq;

// What two cards make at the Forge.
public enum Fusion
{
	None,
	Veteran,        // two of the same creature: stronger
	Gear,           // a creature and a piece of gear: it wears it in every battle
	Floop           // two different creatures: the first one, with the Floop of the second
}

// The rules of a run: starting decks, enemies, rewards, Silver and what it buys, and the camp. Numbers are first guesses; balance is parked.
public static class RunRules
{
	public const int START_HEALTH = 45;
	public const int WIN_HEAL = 6;
	public const int REST_PERCENT = 30;
	private const float TRAINING = 0.3f;        // more attack and health for a trained creature
	private const int CHOICES = 3;
	public const int WIN_SILVER = 20, ELITE_SILVER = 40, SKIP_SILVER = 10;
	public const int ARTIFACT_PRICE = 60, FORGE_PRICE = 30;
	private const int DROP_PRICE = 25, DROP_RAISE = 15;
	public const int SMALLEST_DECK = 8;
	private const float VETERAN = 0.6f;         // more attack and health for two of the same creature
	private const int ARTIFACT_CHOICES = 2;
	private const int RARE_ARTIFACT = 17, UNCOMMON_ARTIFACT = 33;       // percent
	private const int HUNGER = 2;

	// Chance of a rare and an uncommon card in a reward, in percent.
	private const int RARE = 5, UNCOMMON = 35;
	private const int ELITE_RARE = 20, ELITE_UNCOMMON = 45;
	private const int LUCK = 5;                 // added to the rare chance after every reward without one

	// What a rewarded card is, in percent: the player's nation, otherwise a mercenary, spell, building or gear.
	private const int OWN_NATION = 65;

	private static readonly Dictionary<LandscapeType, string> Commanders = new Dictionary<LandscapeType, string>
	{
		{ LandscapeType.Plains, "Leader_JakeGhost" },
		{ LandscapeType.Emerald, "Leader_Marceline" },
		{ LandscapeType.Sand, "Leader_MagicMan" },
		{ LandscapeType.Swamp, "Leader_PrincessCookie" },
		{ LandscapeType.Frostfang, "Leader_LadyRainicorn" },
		{ LandscapeType.Sapphire, "Leader_BananaGuard" },
		{ LandscapeType.Corn, "Leader_Jake" },
		{ LandscapeType.Cotton, "Leader_CinnamonBun" }
	};

	// Campaign quests lend a fight its opponent, table and ring speed.
	private static readonly string[] BattleQuests = { "2", "5", "8", "11", "14", "17" };
	private static readonly string[] EliteQuests = { "20", "23", "26", "29" };
	private const string BossQuest = "59";

	public static LeaderItem Commander(LandscapeType nation)
	{
		return LeaderManager.Instance.CreateLeader(Commanders[nation], 1);
	}

	public static RunState Begin(LandscapeType nation, int seed)
	{
		var run = new RunState { Seed = seed, Nation = nation, Health = START_HEALTH, MaxHealth = START_HEALTH };
		run.Map = RunMap.Create(new Random(seed), nation);
		run.Deck = StartingDeck(nation, new Random(seed + 1));
		Gain(run, Artifacts.StartOf(nation));
		return run;
	}

	// Twelve cards: ten creatures of the nation, cheap ones twice, and two easy pieces of gear.
	private static List<RunCard> StartingDeck(LandscapeType nation, Random random)
	{
		var ids = new List<string>();
		foreach (int cost in new[] { 1, 2, 2, 3 })
		{
			string id = Pick(Creatures(nation).Where(c => c.Cost == cost && !ids.Contains(c.ID)), random).ID;
			ids.Add(id);
			ids.Add(id);
		}
		ids.Add(ids[0]);
		ids.Add(Pick(Creatures(nation).Where(c => c.Cost == 4), random).ID);
		foreach (CardForm gear in AllGear().Where(g => g.Rarity == 1))
		{
			ids.Add(gear.ID);
		}
		return ids.ConvertAll(id => new RunCard(id));
	}

	public static Deck PlayerDeck(RunState run)
	{
		var deck = new Deck { Name = "Expedition", Leader = Commander(run.Nation) };
		for (int lane = 0; lane < 4; lane++)
		{
			deck.AddLandscape(run.Nation);
		}
		run.Deck.ForEach(card => deck.AddCard(card.ToCard()));
		return deck;
	}

	public static string QuestFor(RunState run, RunNode node)
	{
		Random random = RandomFor(run, node, 1);
		return (node.Stop == RunStop.Boss) ? BossQuest : Pick((node.Stop == RunStop.Elite) ? EliteQuests : BattleQuests, random);
	}

	public static int EnemyHealth(RunState run, RunNode node)
	{
		int less = run.Artifacts.Contains(Artifact.BrokenCrown) ? Artifacts.CROWN_HEALTH : 0;
		switch (node.Stop)
		{
		case RunStop.Boss:
			return 32 - less;
		case RunStop.Elite:
			return 14 + 3 * node.Row - less;
		default:
			return 10 + 2 * node.Row;
		}
	}

	// Later fights bring dearer creatures. Elites are a step ahead and have gear and a mount, the boss even more.
	public static Deck EnemyDeck(RunState run, RunNode node)
	{
		Random random = RandomFor(run, node, 2);
		int dearest = Math.Min(5, 2 + node.Row / 2 + (node.Stop == RunStop.Elite ? 1 : 0));
		int gear = (node.Stop == RunStop.Boss) ? 4 : ((node.Stop == RunStop.Elite) ? 3 : 0);
		var deck = new Deck { Name = "Expedition_Enemy" };
		for (int lane = 0; lane < 4; lane++)
		{
			deck.AddLandscape(node.Enemy);
		}
		var pool = Creatures(node.Enemy).Where(c => c.Cost <= dearest).ToList();
		for (int i = 0; i < 16; i++)
		{
			// Every cost in turn, so a deck is never all cheap or all dear.
			int cost = 1 + i % dearest;
			deck.AddCard(new CardItem(Pick(pool.Where(c => c.Cost == cost), random)));
		}
		foreach (CardForm piece in Shuffled(AllGear(), random).Take(gear))
		{
			deck.AddCard(new CardItem(piece));
		}
		foreach (CardForm mount in Shuffled(AllMounts(), random).Take(gear / 2))
		{
			deck.AddCard(new CardItem(mount));
		}
		return deck;
	}

	// The player goes to a stop. Fights stay unfinished until they are won; camps, the Paymaster and the Forge until the player moves on.
	public static void Enter(RunState run, int index)
	{
		if (!run.Choices().Contains(index))
		{
			throw new ArgumentException("no path to stop " + index);
		}
		if (run.Busy)
		{
			return;
		}
		run.At = index;
		run.Visited.Add(index);
		if (run.Here.Stop == RunStop.Armory)
		{
			run.Offers.Add(OfferOf(run, "The armory: choose a piece of gear", AllGear(), 4));
		}
		else if (run.Here.Stop == RunStop.Stable)
		{
			RunOffer mounts = OfferOf(run, "The Stablemaster: choose a mount", AllMounts(), 5);
			mounts.Stable = true;
			run.Offers.Add(mounts);
		}
		else
		{
			run.Busy = true;
			if (run.Here.Stop == RunStop.Paymaster)
			{
				run.Stock = PickArtifacts(run, 7);
			}
		}
	}

	public static void Leave(RunState run)
	{
		if (run.Here.Stop != RunStop.Paymaster && run.Here.Stop != RunStop.Forge)
		{
			throw new ArgumentException("nobody walks away from a " + run.Here.Stop);
		}
		run.Stock.Clear();
		run.Busy = false;
	}

	// ---- Silver and artifacts ----

	public static void Earn(RunState run, int silver)
	{
		run.Silver += silver;
		run.Earned = silver;
	}

	private static void Pay(RunState run, int silver)
	{
		if (run.Silver < silver)
		{
			throw new ArgumentException("not enough Silver");
		}
		run.Silver -= silver;
	}

	public static void Gain(RunState run, Artifact artifact)
	{
		run.Artifacts.Add(artifact);
		if (artifact == Artifact.EmptyChair)
		{
			run.MaxHealth -= Artifacts.CHAIR_HEALTH;
			run.Health = Math.Min(run.Health, run.MaxHealth);
		}
	}

	// Different ones that the player doesn't have yet.
	private static List<Artifact> PickArtifacts(RunState run, int purpose)
	{
		Random random = RandomFor(run, run.Here, purpose);
		List<Artifact> left = Artifacts.Found.Where(artifact => !run.Artifacts.Contains(artifact)).ToList();
		var picked = new List<Artifact>();
		while (picked.Count < ARTIFACT_CHOICES && left.Count > 0)
		{
			int roll = random.Next(100);
			ArtifactRarity rarity = (roll < RARE_ARTIFACT) ? ArtifactRarity.Rare : ((roll < RARE_ARTIFACT + UNCOMMON_ARTIFACT) ? ArtifactRarity.Uncommon : ArtifactRarity.Common);
			List<Artifact> fits = left.Where(artifact => Artifacts.Rarity(artifact) == rarity).ToList();
			Artifact found = Pick((fits.Count > 0) ? fits : left, random);
			left.Remove(found);
			picked.Add(found);
		}
		return picked;
	}

	// Takes an artifact from the first offer, or none.
	public static void Choose(RunState run, Artifact artifact)
	{
		if (artifact != Artifact.None)
		{
			if (!run.Offers[0].Artifacts.Contains(artifact))
			{
				throw new ArgumentException(artifact + " is not on offer");
			}
			Gain(run, artifact);
		}
		run.Offers.RemoveAt(0);
	}

	// ---- the Paymaster ----

	public static void Buy(RunState run, Artifact artifact)
	{
		if (!run.Stock.Contains(artifact))
		{
			throw new ArgumentException(artifact + " is not for sale");
		}
		Pay(run, ARTIFACT_PRICE);
		Gain(run, artifact);
		run.Stock.Clear();      // one of the two
	}

	public static int DropPrice(RunState run)
	{
		return DROP_PRICE + DROP_RAISE * run.Dropped;
	}

	public static bool CanDrop(RunState run)
	{
		return run.Deck.Count > SMALLEST_DECK && run.Silver >= DropPrice(run);
	}

	public static void Drop(RunState run, RunCard card)
	{
		if (!CanDrop(run) || !run.Deck.Contains(card))
		{
			throw new ArgumentException(card.Id + " can't be dropped");
		}
		Pay(run, DropPrice(run));
		run.Deck.Remove(card);
		run.Dropped++;
	}

	// ---- the Forge ----

	// Used by RunCard.
	public static int VeteranBonus(int value)
	{
		return (int)Math.Ceiling(value * VETERAN);
	}

	// What the second card does for the first. A creature takes each kind once.
	public static Fusion FusionOf(RunCard first, RunCard second)
	{
		CardForm body = CardDataManager.Instance.GetCard(first.Id), part = CardDataManager.Instance.GetCard(second.Id);
		if (first == second || body.Type != CardType.Creature)
		{
			return Fusion.None;
		}
		if (part.Gear != Gear.None)
		{
			return string.IsNullOrEmpty(first.Gear) ? Fusion.Gear : Fusion.None;
		}
		if (part.Type != CardType.Creature)
		{
			return Fusion.None;
		}
		if (first.Id == second.Id)
		{
			return (first.Veteran || second.Veteran) ? Fusion.None : Fusion.Veteran;
		}
		CardForm now = first.ToCard().Form, floop = second.ToCard().Form;
		bool same = now.ScriptName == floop.ScriptName && now.BaseVal1 == floop.BaseVal1 && now.BaseVal2 == floop.BaseVal2;
		return (string.IsNullOrEmpty(first.Floop) && !same) ? Fusion.Floop : Fusion.None;
	}

	public static bool CanForge(RunState run, RunCard card)
	{
		return run.Deck.Any(other => FusionOf(card, other) != Fusion.None || FusionOf(other, card) != Fusion.None);
	}

	// What comes out, without changing anything.
	public static RunCard Forged(RunCard first, RunCard second)
	{
		RunCard made = first.Copy();
		switch (FusionOf(first, second))
		{
		case Fusion.Gear:
			made.Gear = second.Id;
			break;
		case Fusion.Floop:
			made.Floop = string.IsNullOrEmpty(second.Floop) ? second.Id : second.Floop;
			break;
		case Fusion.Veteran:
			// Nothing either of them has is lost.
			made.Veteran = true;
			made.Trained |= second.Trained;
			made.Mount = string.IsNullOrEmpty(made.Mount) ? second.Mount : made.Mount;
			made.Gear = string.IsNullOrEmpty(made.Gear) ? second.Gear : made.Gear;
			made.Floop = string.IsNullOrEmpty(made.Floop) ? second.Floop : made.Floop;
			break;
		default:
			throw new ArgumentException(first.Id + " and " + second.Id + " don't fit together");
		}
		return made;
	}

	// One fusion a visit: the fire goes out.
	public static RunCard Forge(RunState run, RunCard first, RunCard second)
	{
		RunCard made = Forged(first, second);
		Pay(run, FORGE_PRICE);
		run.Deck[run.Deck.IndexOf(first)] = made;
		run.Deck.Remove(second);
		run.Busy = false;
		return made;
	}

	private static int HealAfterWin(RunState run)
	{
		return run.Artifacts.Contains(Artifact.CursedThrone) ? 0 : WIN_HEAL + (run.Artifacts.Contains(Artifact.RationTin) ? Artifacts.TIN_HEAL : 0);
	}

	public static void Win(RunState run, int healthLeft)
	{
		RunNode node = run.Here;
		run.Health = Math.Max(1, Math.Min(healthLeft + HealAfterWin(run), run.MaxHealth));
		run.Busy = false;
		run.FightsWon++;
		if (node.Stop == RunStop.Boss)
		{
			run.End = RunEnd.Won;
			return;
		}
		Earn(run, ((node.Stop == RunStop.Elite) ? ELITE_SILVER : WIN_SILVER) + (run.Artifacts.Contains(Artifact.SilverTooth) ? Artifacts.TOOTH_SILVER : 0));
		run.Offers.Add(CardOffer(run, node));
		if (node.Stop == RunStop.Elite)
		{
			var offer = new RunOffer { Title = "Elite defeated! Choose an artifact", Artifacts = PickArtifacts(run, 8) };
			if (offer.Artifacts.Count > 0)
			{
				run.Offers.Add(offer);
			}
		}
	}

	public static void Lose(RunState run)
	{
		run.Health = 0;
		run.Busy = false;
		run.End = RunEnd.Lost;
	}

	// Takes a card from the first offer, or none.
	public static void Take(RunState run, string id)
	{
		if (id != null)
		{
			if (!run.Offers[0].Cards.Contains(id))
			{
				throw new ArgumentException(id + " is not on offer");
			}
			run.Deck.Add(new RunCard(id));
		}
		else if (run.Offers[0].SkipPay > 0)
		{
			Earn(run, run.Offers[0].SkipPay);
		}
		run.Offers.RemoveAt(0);
	}

	public static bool CanSaddle(RunCard card)
	{
		return string.IsNullOrEmpty(card.Mount) && Mounts.CanRide(CardDataManager.Instance.GetCard(card.Id));
	}

	// At the Stablemaster: this creature rides the mount for the rest of the run, instead of taking the card.
	public static void Saddle(RunState run, string mount, RunCard card)
	{
		if (!run.Offers[0].Stable || !run.Offers[0].Cards.Contains(mount) || !CanSaddle(card))
		{
			throw new ArgumentException(mount + " can't be given to " + card.Id);
		}
		card.Mount = mount;
		run.Offers.RemoveAt(0);
	}

	public static int RestAmount(RunState run)
	{
		return Math.Min(run.MaxHealth - run.Health, run.MaxHealth * REST_PERCENT / 100);
	}

	public static void Rest(RunState run)
	{
		run.Health += RestAmount(run);
		run.Busy = false;
	}

	public static bool CanTrain(RunCard card)
	{
		return !card.Trained && CardDataManager.Instance.GetCard(card.Id).Type == CardType.Creature;
	}

	public static void Train(RunState run, RunCard card)
	{
		card.Trained = true;
		run.Busy = false;
	}

	// The discard pile goes back into an empty deck, but an army that marches this long goes hungry:
	// the damage grows every time in the same fight.
	public static void Restock(GameState game, PlayerType player, int times)
	{
		List<CardItem> pile = game.GetDiscardPile(player);
		Deck deck = game.GetDeck(player);
		pile.ForEach(deck.AddCard);
		pile.Clear();
		deck.Shuffle();
		if (deck.CardCount() > 0)
		{
			game.DrawCard(player);
		}
		CWBattleSequenceController.GetInstance().result = string.Empty;     // or an old crit would double it
		if (!Artifacts.StopsHunger(player))
		{
			game.DealDamage(player, HUNGER * times);
		}
	}

	// Used by CardItem.
	public static int TrainingBonus(int value)
	{
		return (int)Math.Ceiling(value * TRAINING);
	}

	// Three different cards, or four with a Lucky Claw. The dice depend only on the run and the stop, so leaving and coming back changes nothing.
	private static RunOffer CardOffer(RunState run, RunNode node)
	{
		Random random = RandomFor(run, node, 3);
		bool elite = node.Stop == RunStop.Elite;
		int rare = (elite ? ELITE_RARE : RARE) + run.RareLuck;
		int uncommon = elite ? ELITE_UNCOMMON : UNCOMMON;
		var offer = new RunOffer { Title = "Victory! Add a card to your army", SkipPay = SKIP_SILVER };
		int size = run.Artifacts.Contains(Artifact.LuckyClaw) ? CHOICES + 1 : CHOICES;
		bool sawRare = false;
		while (offer.Cards.Count < size)
		{
			int roll = random.Next(100);
			int tier = (roll < rare) ? 2 : ((roll < rare + uncommon) ? 1 : 0);
			IEnumerable<CardForm> pool = (random.Next(100) < OWN_NATION) ? Own(run.Nation) : Others();
			List<CardForm> fits = pool.Where(c => Tier(c) == tier && !offer.Cards.Contains(c.ID)).ToList();
			if (fits.Count == 0)
			{
				continue;
			}
			sawRare |= tier == 2;
			offer.Cards.Add(Pick(fits, random).ID);
		}
		run.RareLuck = sawRare ? 0 : run.RareLuck + LUCK;
		return offer;
	}

	private static RunOffer OfferOf(RunState run, string title, List<CardForm> cards, int purpose)
	{
		var offer = new RunOffer { Title = title };
		offer.Cards.AddRange(Shuffled(cards, RandomFor(run, run.Here, purpose)).Take(CHOICES).Select(card => card.ID));
		return offer;
	}

	// 0 common, 1 uncommon, 2 rare.
	private static int Tier(CardForm card)
	{
		return (card.Rarity <= 2) ? 0 : ((card.Rarity == 3) ? 1 : 2);
	}

	private static IEnumerable<CardForm> Creatures(LandscapeType nation)
	{
		return CardDataManager.Instance.GetCards(CardType.Creature).Where(c => (int)c.Faction == (int)nation && c.Quality == Quality.Standard && c.Cost > 0).OrderBy(c => c.ID, StringComparer.Ordinal);
	}

	// What a nation's soldiers find on the road: creatures, and now and then one of their own spells or a building that only stands on their land.
	private static IEnumerable<CardForm> Own(LandscapeType nation)
	{
		return Creatures(nation).Concat(CardDataManager.Instance.GetCards().Where(c => c.Type != CardType.Creature && (int)c.Faction == (int)nation).OrderBy(c => c.ID, StringComparer.Ordinal));
	}

	// Cards any nation can use: mercenaries, spells, gear and buildings.
	private static IEnumerable<CardForm> Others()
	{
		return CardDataManager.Instance.GetCards().Where(c => c.Faction == Faction.Universal && c.Quality == Quality.Standard && c.Cost > 0
			&& (c.Type == CardType.Creature || c.Type == CardType.Spell || c.Type == CardType.Building)).OrderBy(c => c.ID, StringComparer.Ordinal);
	}

	private static List<CardForm> AllMounts()
	{
		return CardDataManager.Instance.GetCards(CardType.Spell).Where(c => c.Steed != Steed.None).OrderBy(c => c.ID, StringComparer.Ordinal).ToList();
	}

	private static List<CardForm> AllGear()
	{
		return CardDataManager.Instance.GetCards(CardType.Spell).Where(c => c.Gear != Gear.None).OrderBy(c => c.ID, StringComparer.Ordinal).ToList();
	}

	private static Random RandomFor(RunState run, RunNode node, int purpose)
	{
		return new Random(run.Seed * 31 + run.Map.IndexOf(node) * 7 + purpose);
	}

	// ---- the chest a run brings home ----

	private const int ROYAL_CARDS = 4, WAR_CARDS = 3, SUPPLY_CARDS = 2;
	private const int GOLD_CHANCE = 25;         // percent, for each creature in a Royal chest

	// Won: Royal. Got as far as the camp: War. Won a fight: Supply. The Commander comes with a nation's first Royal chest.
	public static RunChest ChestFor(RunState run)
	{
		if (run.FightsWon == 0)
		{
			return null;
		}
		bool camp = run.Visited.Any(i => run.Map[i].Stop == RunStop.Camp);
		return new RunChest { Seed = run.Seed, Nation = run.Nation, Tier = (run.End == RunEnd.Won) ? RunChestTier.Royal : (camp ? RunChestTier.War : RunChestTier.Supply) };
	}

	// The first card is the best one: rare in a Royal chest, uncommon or better in a War chest. Those two also hold
	// a mount or gear. The rest is like a reward after a fight.
	public static List<string> CardsIn(RunChest chest)
	{
		var random = new Random(chest.Seed * 31 + 6);
		bool royal = chest.Tier == RunChestTier.Royal, supply = chest.Tier == RunChestTier.Supply;
		int size = royal ? ROYAL_CARDS : (supply ? SUPPLY_CARDS : WAR_CARDS);
		var ids = new List<string>();
		if (!supply)
		{
			ids.Add(Pick(Creatures(chest.Nation).Where(c => royal ? Tier(c) == 2 : Tier(c) >= 1), random).ID);
			ids.Add(Pick(royal ? AllMounts() : AllMounts().Concat(AllGear()), random).ID);
		}
		while (ids.Count < size)
		{
			IEnumerable<CardForm> pool = (random.Next(100) < OWN_NATION) ? Own(chest.Nation) : Others();
			int tier = (random.Next(100) < UNCOMMON) ? 1 : 0;
			List<CardForm> fits = pool.Where(c => Tier(c) == tier && !ids.Contains(c.ID)).ToList();
			if (fits.Count > 0)
			{
				ids.Add(Pick(fits, random).ID);
			}
		}
		return royal ? ids.ConvertAll(id => (random.Next(100) < GOLD_CHANCE) ? Golden(id) : id) : ids;
	}

	// The gold version of a card, where the port has one.
	private static string Golden(string id)
	{
		string gold = id.Replace("Creature_", "Creature_GL_");
		CardForm form = CardDataManager.Instance.GetCard(gold, false);
		return (form != null && form.Quality == Quality.Gold) ? gold : id;
	}

	public static string CommanderOf(LandscapeType nation)
	{
		return Commanders[nation];
	}

	private static T Pick<T>(IEnumerable<T> from, Random random)
	{
		List<T> list = from.ToList();
		return list[random.Next(list.Count)];
	}

	private static List<T> Shuffled<T>(List<T> list, Random random)
	{
		return list.OrderBy(item => random.Next()).ToList();
	}
}
