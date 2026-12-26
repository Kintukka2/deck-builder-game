using System;
using System.Collections.Generic;
using System.Linq;

// The rules of a run: starting decks, enemies, rewards and the camp. Numbers are first guesses; balance is parked.
public static class RunRules
{
	public const int START_HEALTH = 45;
	public const int WIN_HEAL = 6;
	public const int REST_PERCENT = 30;
	private const float TRAINING = 0.3f;        // more attack and health for a trained creature
	private const int CHOICES = 3;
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

	public static int EnemyHealth(RunNode node)
	{
		switch (node.Stop)
		{
		case RunStop.Boss:
			return 32;
		case RunStop.Elite:
			return 14 + 3 * node.Row;
		default:
			return 10 + 2 * node.Row;
		}
	}

	// Later fights bring dearer creatures. Elites are a step ahead and wear gear, the boss even more.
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
		return deck;
	}

	// The player goes to a stop. Fights and camps stay unfinished until they are won or used.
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
			run.Offers.Add(GearOffer(run, "The armory: take one"));
		}
		else
		{
			run.Busy = true;
		}
	}

	public static void Win(RunState run, int healthLeft)
	{
		RunNode node = run.Here;
		run.Health = Math.Max(1, Math.Min(healthLeft + WIN_HEAL, run.MaxHealth));
		run.Busy = false;
		run.FightsWon++;
		if (node.Stop == RunStop.Boss)
		{
			run.End = RunEnd.Won;
			return;
		}
		run.Offers.Add(CardOffer(run, node));
		if (node.Stop == RunStop.Elite)
		{
			run.Offers.Add(GearOffer(run, "Spoils of an elite: take one"));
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
		game.DealDamage(player, HUNGER * times);
	}

	// Used by CardItem.
	public static int TrainingBonus(int value)
	{
		return (int)Math.Ceiling(value * TRAINING);
	}

	// Three different cards. The dice depend only on the run and the stop, so leaving and coming back changes nothing.
	private static RunOffer CardOffer(RunState run, RunNode node)
	{
		Random random = RandomFor(run, node, 3);
		bool elite = node.Stop == RunStop.Elite;
		int rare = (elite ? ELITE_RARE : RARE) + run.RareLuck;
		int uncommon = elite ? ELITE_UNCOMMON : UNCOMMON;
		var offer = new RunOffer { Title = "Victory! Add a card to your army" };
		bool sawRare = false;
		while (offer.Cards.Count < CHOICES)
		{
			int roll = random.Next(100);
			int tier = (roll < rare) ? 2 : ((roll < rare + uncommon) ? 1 : 0);
			IEnumerable<CardForm> pool = (random.Next(100) < OWN_NATION) ? Creatures(run.Nation) : Others();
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

	private static RunOffer GearOffer(RunState run, string title)
	{
		var offer = new RunOffer { Title = title };
		offer.Cards.AddRange(Shuffled(AllGear(), RandomFor(run, run.Here, 4)).Take(CHOICES).Select(gear => gear.ID));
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

	// Cards any nation can use: mercenaries, spells, gear and buildings.
	private static IEnumerable<CardForm> Others()
	{
		return CardDataManager.Instance.GetCards().Where(c => c.Faction == Faction.Universal && c.Quality == Quality.Standard && c.Cost > 0
			&& (c.Type == CardType.Creature || c.Type == CardType.Spell || c.Type == CardType.Building)).OrderBy(c => c.ID, StringComparer.Ordinal);
	}

	private static List<CardForm> AllGear()
	{
		return CardDataManager.Instance.GetCards(CardType.Spell).Where(c => c.Gear != Gear.None).OrderBy(c => c.ID, StringComparer.Ordinal).ToList();
	}

	private static Random RandomFor(RunState run, RunNode node, int purpose)
	{
		return new Random(run.Seed * 31 + run.Map.IndexOf(node) * 7 + purpose);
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
