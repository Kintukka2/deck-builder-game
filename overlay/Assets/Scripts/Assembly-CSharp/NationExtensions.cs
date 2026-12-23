// Placeholder visuals for the new nations. Until a nation has its own landscape art,
// it borrows the look of an original landscape. Game rules always use the real type.
public static class NationExtensions
{
	public static LandscapeType VisualBase(this LandscapeType type)
	{
		switch (type)
		{
		case LandscapeType.Emerald:
			return LandscapeType.Corn;
		case LandscapeType.Frostfang:
			return LandscapeType.Cotton;
		case LandscapeType.Sapphire:
			return LandscapeType.Plains;
		default:
			return type;
		}
	}

	// Faction and LandscapeType share the same numbers for every nation.
	public static Faction VisualBase(this Faction faction)
	{
		return (faction == Faction.Universal) ? faction : (Faction)((LandscapeType)faction).VisualBase();
	}
}
