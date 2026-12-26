using System;
using System.Collections.Generic;
using System.Linq;

// Draws the map of a run: several paths from the first row up to the boss that join and split but never cross.
//   row 0      a battle on every path
//   rows 1-5   battles, elites and quiet stops: armory, stable, Paymaster and Forge, each at most once on a path
//   row 6      the camp, where every path meets before the boss
//   row 7      the boss
// A path has at most three quiet stops, so four to seven fights including the boss. Every map has a stable, a
// Paymaster and a Forge, and those two come after two fights, when there is Silver to spend.
public static class RunMap
{
	public const int COLUMNS = 4;
	public const int ROWS = 8;
	public const int QUIET = 3;                 // on one path at most
	private const int PATHS = 4;
	private const int CAMP_ROW = ROWS - 2;
	private const int FIRST_ELITE_ROW = 2;
	private const int FIGHTS_FOR_SILVER = 2;

	// What a stop wants to be, in percent. The rest are battles.
	private static readonly KeyValuePair<RunStop, int>[] Chances =
	{
		new KeyValuePair<RunStop, int>(RunStop.Elite, 26), new KeyValuePair<RunStop, int>(RunStop.Armory, 11), new KeyValuePair<RunStop, int>(RunStop.Stable, 13),
		new KeyValuePair<RunStop, int>(RunStop.Paymaster, 19), new KeyValuePair<RunStop, int>(RunStop.Forge, 17)
	};

	public static List<RunNode> Create(Random random, LandscapeType player)
	{
		List<RunNode> map;
		do
		{
			map = Draw(random, player);
		}
		while (new[] { RunStop.Stable, RunStop.Paymaster, RunStop.Forge }.Any(stop => map.All(node => node.Stop != stop)));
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
				RunStop wish = Roll(random);
				bool tooEarly = (wish == RunStop.Elite && node.Row < FIRST_ELITE_ROW)
					|| ((wish == RunStop.Paymaster || wish == RunStop.Forge) && node.Row - before.Max(b => Quiet(map, map.IndexOf(b))) < FIGHTS_FOR_SILVER);
				// One of each quiet stop per path keeps the number of fights up.
				bool repeated = (wish == RunStop.Elite) ? before.Any(b => b.Stop == wish)
					: (wish != RunStop.Battle && (Behind(map, i, wish) || before.Max(b => Quiet(map, map.IndexOf(b))) >= QUIET));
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
		// Two of the same quiet stop side by side would be no choice at all.
		foreach (RunNode node in map)
		{
			var same = node.Next.Select(n => map[n]).Where(next => !next.IsFight && next.Stop != RunStop.Camp).GroupBy(next => next.Stop);
			foreach (RunNode extra in same.SelectMany(kind => kind.Skip(1)).ToList())
			{
				extra.Stop = RunStop.Battle;
				List<LandscapeType> taken = map.Where(other => other.Row == extra.Row).Select(other => other.Enemy).ToList();
				LandscapeType[] free = enemies.Where(nation => !taken.Contains(nation)).ToArray();
				extra.Enemy = free[random.Next(free.Length)];
			}
		}
	}

	private static RunStop Roll(Random random)
	{
		int roll = random.Next(100);
		foreach (KeyValuePair<RunStop, int> chance in Chances)
		{
			roll -= chance.Value;
			if (roll < 0)
			{
				return chance.Key;
			}
		}
		return RunStop.Battle;
	}

	// The most quiet stops on any path up to and including this stop.
	public static int Quiet(List<RunNode> map, int index)
	{
		var before = Enumerable.Range(0, map.Count).Where(i => map[i].Next.Contains(index)).ToList();
		return (map[index].IsFight ? 0 : 1) + ((before.Count == 0) ? 0 : before.Max(i => Quiet(map, i)));
	}

	private static bool Behind(List<RunNode> map, int index, RunStop stop)
	{
		return Enumerable.Range(0, map.Count).Any(i => map[i].Next.Contains(index) && (map[i].Stop == stop || Behind(map, i, stop)));
	}
}
