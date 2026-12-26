using System;
using System.Collections.Generic;
using System.Linq;

// Draws the map of a run: several paths from the first row up to the boss that join and split but never cross.
//   row 0      a battle on every path
//   rows 1-4   battles, elites, and at most one armory and one stable per path; at least one stable in all
//   row 5      the camp, where every path meets before the boss
//   row 6      the boss
// Every path has four to six fights including the boss.
public static class RunMap
{
	public const int COLUMNS = 4;
	public const int ROWS = 7;
	private const int PATHS = 4;
	private const int CAMP_ROW = ROWS - 2;
	private const int FIRST_ELITE_ROW = 2;
	private const int ELITE_CHANCE = 30;       // percent
	private const int ARMORY_CHANCE = 20;
	private const int STABLE_CHANCE = 20;

	public static List<RunNode> Create(Random random, LandscapeType player)
	{
		List<RunNode> map;
		do
		{
			map = Draw(random, player);
		}
		while (!map.Any(node => node.Stop == RunStop.Stable));
		return map;
	}

	private static List<RunNode> Draw(Random random, LandscapeType player)
	{
		var grid = new RunNode[ROWS, COLUMNS];
		var links = new HashSet<Link>();
		int firstStart = -1;
		for (int path = 0; path < PATHS; path++)
		{
			int column = random.Next(COLUMNS);
			if (path == 0)
			{
				firstStart = column;
			}
			while (path == 1 && column == firstStart)
			{
				column = random.Next(COLUMNS);
			}
			Touch(grid, 0, column);
			for (int row = 0; row < CAMP_ROW - 1; row++)
			{
				var steps = Enumerable.Range(column - 1, 3).Where(to => to >= 0 && to < COLUMNS && !Crosses(links, row, column, to)).ToList();
				int next = steps[random.Next(steps.Count)];
				links.Add(new Link { Row = row, From = column, To = next });
				Touch(grid, row + 1, next);
				column = next;
			}
		}

		// Number the stops row by row, then the camp and the boss.
		var map = new List<RunNode>();
		foreach (RunNode node in grid)
		{
			if (node != null)
			{
				map.Add(node);
			}
		}
		foreach (Link link in links.OrderBy(l => l.Row).ThenBy(l => l.From).ThenBy(l => l.To))
		{
			grid[link.Row, link.From].Next.Add(map.IndexOf(grid[link.Row + 1, link.To]));
		}
		foreach (RunNode last in map.Where(node => node.Row == CAMP_ROW - 1))
		{
			last.Next.Add(map.Count);
		}
		map.Add(new RunNode { Row = CAMP_ROW, Next = { map.Count + 1 } });
		map.Add(new RunNode { Row = ROWS - 1 });
		Fill(map, random, player);
		return map;
	}

	private struct Link
	{
		public int Row, From, To;
	}

	private static bool Crosses(HashSet<Link> links, int row, int from, int to)
	{
		return links.Any(l => l.Row == row && (l.From - from) * (l.To - to) < 0);
	}

	private static void Touch(RunNode[,] grid, int row, int column)
	{
		if (grid[row, column] == null)
		{
			grid[row, column] = new RunNode { Row = row, Column = column };
		}
	}

	// Decides what is at each stop. Never two elites in a row on a path, and stops you
	// choose between are never the same: another kind of stop, or another nation to fight.
	private static void Fill(List<RunNode> map, Random random, LandscapeType player)
	{
		LandscapeType[] enemies = NationExtensions.Nations.Where(nation => nation != player).ToArray();
		for (int i = 0; i < map.Count; i++)
		{
			RunNode node = map[i];
			List<RunNode> before = map.Where(other => other.Next.Contains(i)).ToList();
			if (node.Row == ROWS - 1)
			{
				node.Stop = RunStop.Boss;
			}
			else if (node.Row == CAMP_ROW)
			{
				node.Stop = RunStop.Camp;
			}
			else if (node.Row > 0)
			{
				int roll = random.Next(100);
				RunStop wish = (roll < ELITE_CHANCE) ? RunStop.Elite : ((roll < ELITE_CHANCE + ARMORY_CHANCE) ? RunStop.Armory
					: ((roll < ELITE_CHANCE + ARMORY_CHANCE + STABLE_CHANCE) ? RunStop.Stable : RunStop.Battle));
				bool tooEarly = wish == RunStop.Elite && node.Row < FIRST_ELITE_ROW;
				// One armory and one stable per path keeps the number of fights up.
				bool repeated = (wish == RunStop.Elite) ? before.Any(b => b.Stop == wish) : (wish != RunStop.Battle && Behind(map, i, wish));
				node.Stop = (tooEarly || repeated) ? RunStop.Battle : wish;
			}
			if (node.IsFight)
			{
				// The nations fought just before and next door are taken.
				var taken = before.SelectMany(b => b.Next).Select(n => map[n]).Concat(before).Concat(map.Where(other => node.Row == 0 && other.Row == 0))
					.Where(other => other != node).Select(other => other.Enemy).ToList();
				LandscapeType[] free = enemies.Where(nation => !taken.Contains(nation)).ToArray();
				free = (free.Length > 0) ? free : enemies;
				node.Enemy = free[random.Next(free.Length)];
			}
		}
		// Two armories or two stables side by side would be no choice at all.
		foreach (RunNode node in map)
		{
			var same = node.Next.Select(n => map[n]).Where(next => next.Stop == RunStop.Armory || next.Stop == RunStop.Stable).GroupBy(next => next.Stop);
			foreach (RunNode extra in same.SelectMany(kind => kind.Skip(1)).ToList())
			{
				extra.Stop = RunStop.Battle;
				List<LandscapeType> taken = map.Where(other => other.Row == extra.Row).Select(other => other.Enemy).ToList();
				LandscapeType[] free = enemies.Where(nation => !taken.Contains(nation)).ToArray();
				extra.Enemy = free[random.Next(free.Length)];
			}
		}
	}

	private static bool Behind(List<RunNode> map, int index, RunStop stop)
	{
		return Enumerable.Range(0, map.Count).Any(i => map[i].Next.Contains(index) && (map[i].Stop == stop || Behind(map, i, stop)));
	}
}
