// Placeholder visuals for the new nations. Until a nation has its own landscape art,
// it borrows the look of an original landscape. Game rules always use the real type.
public static class NationExtensions
{
	// Every nation, in the order the deck builder's landscape picker steps through them.
	public static readonly LandscapeType[] Nations =
	{
		LandscapeType.Plains,
		LandscapeType.Emerald,
		LandscapeType.Sand,
		LandscapeType.Swamp,
		LandscapeType.Frostfang,
		LandscapeType.Sapphire,
		LandscapeType.Corn,
		LandscapeType.Cotton
	};

	// The nation's display name, from db_Faction.json and the language files.
	public static string NationName(this LandscapeType type)
	{
		FactionData data = FactionManager.Instance.GetFactionData(type);
		return KFFLocalization.Get(data.LandscapeName);
	}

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
