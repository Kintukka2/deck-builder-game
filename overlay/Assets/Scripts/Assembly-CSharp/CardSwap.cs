using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// Original cards that our own cards have replaced. The game no longer knows the old ones: they are not loaded, and
// CardDataManager.GetCard answers with the new card wherever an old name is still written (enemy decks, quests,
// chests, recipes, saves). The next save then holds the new name. Five sets: Iron, then Pale, Ivory, Skybound and
// Jade together, then the mercenaries, then the buildings, then the spells. Emerald, Frostfang and Sapphire never had original cards.
public static class CardSwap
{
	private const string PREFIX = "Creature_";
	private const string GOLD = "Creature_GL_";

	// New card: the old ones it replaces, of the same cost. Their gold versions become its gold version.
	private static readonly Dictionary<string, string> Iron = new Dictionary<string, string>
	{
		{ "NC3_ShieldSquire", "AngelEye CoolDog" },
		{ "NC3_WallCrossbowman", "GrapeSlimey ManowarElf" },
		{ "NC3_Quartermaster", "Poultrygeist" },
		{ "NC3_IronPikeman", "Axey" },
		{ "NC3_FieldSurgeon", "AncientScholar" },
		{ "NC3_WallCaptain", "DragonClaw" },
		{ "NC3_TriceratopsBreacher", "CowGhost WizardElf" },
		{ "NC3_DrillSergeant", "Ghost PunkCat" },
		{ "NC3_BannerKnight", "ElfMarauder StruzanJinn" },
		{ "NC3_RoyalGuard", "DragonFoot GhostHag" },
		{ "NC3_TyrannosaurKnight", "ElfChief" },
		{ "NC3_MarshaloftheWall", "DiamondDan EmbarrassingBard KnightOfObesity" }
	};

	// Old holiday, vampire and Obsidian editions become gold cards.
	private static readonly Dictionary<string, string> IronSpecials = new Dictionary<string, string>
	{
		{ "NC3_FieldSurgeon", "XMAS_BlueSlimey" },
		{ "NC3_WallCaptain", "XMAS_SnowPlain" },
		{ "NC3_BannerKnight", "HW_DjiniGhost GL_DjiniGhost" },
		{ "NC3_TyrannosaurKnight", "HW_MadameSeota VampGhost BL_TimmyMagicEyes BL_CameraDude" },
		{ "NC3_MarshaloftheWall", "BL_InfiniteFigure" }
	};

	private static readonly Dictionary<string, string> Nations = new Dictionary<string, string>
	{
		// Pale Covenant
		{ "NC4_BonePicker", "GrayEyeBat OrangeSlimey" },
		{ "NC4_RestlessSquire", "SpikedMaceStump WanderingBaldMan" },
		{ "NC4_CandleBearer", "BanshePrincess TeethLeaf" },
		{ "NC4_GraveKnight", "BogBum SnappyDresser" },
		{ "NC4_Mourner", "GreenMerman" },
		{ "NC4_BoneRaptor", "Herculeye HotEyeBat" },
		{ "NC4_CorpseStitcher", "BansheQueen FlySwatter GreenMermaid ManWitch REAL_FlySwatter" },
		{ "NC4_SkeletalTriceratops", "RecordThug RedEyeling TreeEvil" },
		{ "NC4_LichAbbot", "BogbansheAngel BogfrogBomb ChestBurster" },
		{ "NC4_SkeletalStegosaurus", "DarkAngel ExtraordinarySpider SteakChop" },
		{ "NC4_BoneTyrant", "MaizeWalker PirateBear RainbowBarfer" },
		{ "NC4_ThePaleKing", "DrDeath Unicyclops" },
		// Ivory Sultanate
		{ "NC4_WaterCarrier", "AngelOfSand MsMummy" },
		{ "NC4_DuneScout", "SandEyeBat SkeletalHand" },
		{ "NC4_TentGuard", "CactusBall" },
		{ "NC4_OasisHealer", "AngelOfVanilla LimeSlimey" },
		{ "NC4_TollCollector", "BeachMum" },
		{ "NC4_SandstormCaller", "SandSnake" },
		{ "NC4_HowdahArchers", "MudAngel SandFoot" },
		{ "NC4_CaravanMaster", "SandJackal WallOfSand" },
		{ "NC4_CarnotaurLancer", "SandKnight Sandwitch" },
		{ "NC4_WalkingTower", "Fummy LadyScarab" },
		{ "NC4_BrachiosaurFortress", "CactusThug SandShark" },
		{ "NC4_TheGoldenSultan", "LostGolem Pieclops" },
		// Skybound Order
		{ "NC4_BombApprentice", "Flufflapillar SoftEyeling" },
		{ "NC4_CloudMedic", "AngelHeart BlueberryDjini" },
		{ "NC4_KiteScout", "FairyShepard" },
		{ "NC4_WingGunner", "CottonEyeBat PapercutTiger REAL_PapercutTiger SnakeMint" },
		{ "NC4_SmokeFlier", "FatGoat" },
		{ "NC4_RopeRescuer", "MusicMallard SnuggleTree" },
		{ "NC4_DiveBomber", "BadRose DogBoy FuriousHen WellDressedWolf" },
		{ "NC4_PowderMaster", "Cow Pentacutie" },
		{ "NC4_StormGlider", "Fluffantry HateBird SackOfPain SgtMushroom" },
		{ "NC4_AirshipGunner", "DrStuffenstein FarmerTom REAL_DrStuffenstein TravelinWizard" },
		{ "NC4_ThunderPteranodon", "Cottonpult FuriousRooster NiceBird" },
		{ "NC4_WingCommander", "CottonsaurusRex KingFluff MotherFluffBucket" },
		// Jade Dynasty
		{ "NC4_RiceFieldGuard", "BurningBush Cornball" },
		{ "NC4_TeaMaster", "CornWorm" },
		{ "NC4_SwiftCourier", "CareCrow" },
		{ "NC4_RoninDuelist", "ArcherDan HuskerKnight" },
		{ "NC4_SwordStudent", "CornDog" },
		{ "NC4_CalmMonk", "CornWall" },
		{ "NC4_DojoMaster", "CornEyeBat Sludger" },
		{ "NC4_GallimimusArcher", "CornRonin PatchyThePumpkin" },
		{ "NC4_BladeDancer", "FieldReaper GhostStalker" },
		{ "NC4_GlaiveRider", "Cornataur MermaidYellow" },
		{ "NC4_Grandmaster", "CornLord HuskerGiant" },
		{ "NC4_JadeShogun", "CaptainTaco LegionOfEarlings" }
	};

	private static readonly Dictionary<string, string> NationsSpecials = new Dictionary<string, string>
	{
		{ "NC4_GraveKnight", "XMAS_SnowSwamp" },
		{ "NC4_CorpseStitcher", "VampBaldMan XMAS_PeaSoupBarfer" },
		{ "NC4_SkeletalTriceratops", "WeakVampBaldMan" },
		{ "NC4_LichAbbot", "HW_GhostlyTree GL_GhostlyTree" },
		{ "NC4_BoneTyrant", "BL_EyeGuy BL_HeadphoneJerk" },
		{ "NC4_ThePaleKing", "BL_UselessThrone HW_WizardOfPoo" },
		{ "NC4_OasisHealer", "XMAS_SnowSand" },
		{ "NC4_CaravanMaster", "XMAS_WallOfChocolate" },
		{ "NC4_WalkingTower", "HW_GiantMummyHand GL_GiantMummyHand" },
		{ "NC4_BrachiosaurFortress", "BL_SandasaurusRex HW_BlackCat" },
		{ "NC4_TheGoldenSultan", "BL_GreenPartyOgre VampCactus" },
		{ "NC4_WingGunner", "XMAS_SnowBall" },
		{ "NC4_SmokeFlier", "XMAS_SnowCotton" },
		{ "NC4_DiveBomber", "WeakVampMarshmallow" },
		{ "NC4_PowderMaster", "VampMarshmallow" },
		{ "NC4_AirshipGunner", "HW_LtMushroom GL_LtMushroom" },
		{ "NC4_ThunderPteranodon", "BL_Fatapillar HW_GhostBull" },
		{ "NC4_WingCommander", "BL_AppleBully BL_NicelandsCutie" },
		{ "NC4_CalmMonk", "XMAS_SnowCorn" },
		{ "NC4_DojoMaster", "VampCorn XMAS_CowPurple" },
		{ "NC4_GallimimusArcher", "WeakVampCorn" },
		{ "NC4_BladeDancer", "HW_GhostSludger GL_GhostSludger" },
		{ "NC4_Grandmaster", "BL_PointyYellowGnome HW_TreeOfUgliness" },
		{ "NC4_JadeShogun", "BL_LogKnight BL_SunKing" }
	};

	private static readonly Dictionary<string, string> Mercenaries = new Dictionary<string, string>
	{
		{ "NC5_HiredBlade", "Ninja TravelinSkeleton" },
		{ "NC5_CampCook", "Pig SugarImp" },
		{ "NC5_SmoothTalker", "IceIceBaby Mouthball" },
		{ "NC5_OldCampaigner", "FreezyJ GreenSnakey" },
		{ "NC5_BountyHunter", "DevilEye WhiteNinja" },
		{ "NC5_FieldBarber", "PeachDjini" },
		{ "NC5_EggSmuggler", "Earl FutureScholar IceKnight" },
		{ "NC5_RaptorOutrider", "FuriousChick GhostNinja GiantFoot" },
		{ "NC5_Turncoat", "Phyllis Quadurai" },
		{ "NC5_SiegeCrew", "Pickler Rocktopus" },
		{ "NC5_FreeCompanyCaptain", "PorcelainGuardian TheMariachi" },
		{ "NC5_UnpaidTyrannosaur", "TheDrooler" }
	};

	private static readonly Dictionary<string, string> MercenariesSpecials = new Dictionary<string, string>
	{
		{ "NC5_HiredBlade", "XMAS_SnowMan" },
		{ "NC5_OldCampaigner", "XMAS_ChadBear" },
		{ "NC5_Turncoat", "HW_PolterClops GL_PolterClops" },
		{ "NC5_SiegeCrew", "XMAS_RainbowGnome" },
		{ "NC5_FreeCompanyCaptain", "HW_UniKnight GL_FisherFish" },
		{ "NC5_UnpaidTyrannosaur", "XMAS_Paladim GL_BrainGooey" }
	};

	// All of them become buildings any army can use, so every deck stays playable.
	private static readonly Dictionary<string, string> Houses = new Dictionary<string, string>
	{
		{ "NC6_Palisade", "BlueCastle ElfTeePee Pyramidia Sphinx XMAS_FruitCake" },
		{ "NC6_Smithy", "RedDome RedCastle RedParthenon SiloOfTruth" },
		{ "NC6_Barracks", "SandCastle GhostCastle CaveOfSolitude XMAS_CandyIgloo" },
		{ "NC6_FieldHospital", "NicelandsTower ComfyCave SandPyramid" },
		{ "NC6_BallistaTower", "PalaceOfBone SpiritTower" },
		{ "NC6_CastleMoat", "ShadowPyramid" },
		{ "NC6_TrainingYard", "Stonehenge SchoolHouse HauntedWindmill" },
		{ "NC6_RansomOffice", "Mausoleum PuffyCastle" },
		{ "NC2_RaptorRoost", "SunPyramid" },
		{ "NC2_BoneCairn", "Obelisx Autoplucker" }
	};

	// All of them become spells any army can use, too.
	private static readonly Dictionary<string, string> Spells = new Dictionary<string, string>
	{
		{ "NC7_ForcedMarch", "DarkPortal WitchWay BananaButt" },
		{ "NC7_Retreat", "Teleport PortalToNowhere UFOabduction" },
		{ "NC7_SellTheSilver", "Migraine HotDogRain ZazosMagicSeeds" },
		{ "NC7_EarlyRetirement", "ThroneOfDoom ThroneOfGloom FieldOfNightmares" },
		{ "NC7_BoilingOil", "PsychicTempest GrapeButt ScrollOfBadBreath ScrollOfFreshBreath" },
		{ "NC7_ArrowStorm", "ClairvoyantDaggerStorm FallingStar" },
		{ "NC7_KingsSurgeon", "FountainOfForgiveness SuperHug BloodTransfusion" },
		{ "NC7_SackOfBees", "PumaClaw BoneWand SnakeEyeRing" },
		{ "NC7_BorrowedArmor", "CoughSyrup" },
		{ "NC7_ChangeOfPlans", "CrystalBall" },
		{ "NC7_DiggingParty", "IncredibleEgg UnemptyCoffin" },
		{ "NC7_BatteringRam", "CornScepter TomeOfAnkhs" },
		{ "NC7_WarDrums", "BriefPower ElfBlood StrawberryButt WizardRawk LonelyHearts" },
		{ "NC7_SmallMeteor", "CerebralBloodstorm PieStorm Volcano SkullJuice" },
		{ "NC7_CutTheBridge", "SpiritTorch DoorOfStrength UltimateMagicHands" },
		{ "NC7_DoubleRations", "TaxReduction BlackholePendant" },
		{ "NC7_KingsAssassin", "BubblegumButt KungFuPower SubliminalStrength XMAS_MagicHotDogPie" }
	};

	private static readonly Dictionary<string, string> OldIron = Build(Iron, IronSpecials);
	private static readonly Dictionary<string, string> OldNations = Build(Nations, NationsSpecials);
	private static readonly Dictionary<string, string> OldMercenaries = Build(Mercenaries, MercenariesSpecials);
	private static readonly Dictionary<string, string> OldBuildings = Plain(Houses, "Building_");
	private static readonly Dictionary<string, string> OldSpells = Plain(Spells, "Spell_");
	private static readonly Dictionary<string, string> Replaced = OldIron.Concat(OldNations).Concat(OldMercenaries).Concat(OldBuildings).Concat(OldSpells).ToDictionary(row => row.Key, row => row.Value);

	private static Dictionary<string, string> Plain(Dictionary<string, string> cards, string prefix)
	{
		return cards.SelectMany(row => row.Value.Split(' ').Select(old => new[] { prefix + old, prefix + row.Key })).ToDictionary(pair => pair[0], pair => pair[1]);
	}

	private static Dictionary<string, string> Build(Dictionary<string, string> cards, Dictionary<string, string> specials)
	{
		var all = new Dictionary<string, string>();
		foreach (KeyValuePair<string, string> row in cards)
		{
			foreach (string old in row.Value.Split(' '))
			{
				all.Add(PREFIX + old, PREFIX + row.Key);
				all.Add(GOLD + old, GOLD + row.Key);
			}
		}
		foreach (KeyValuePair<string, string> row in specials)
		{
			foreach (string old in row.Value.Split(' '))
			{
				all.Add(PREFIX + old, GOLD + row.Key);
			}
		}
		return all;
	}

	public static bool IsReplaced(string id)
	{
		return Replaced.ContainsKey(id);
	}

	public static string Current(string id)
	{
		string now;
		return (id != null && Replaced.TryGetValue(id, out now)) ? now : id;
	}

	// Two old cards can have become the same new one, which may put too many copies in a deck. The extra ones become
	// another new card of the same kind, nation and quality, as close in cost as possible.
	public static void Settle(IEnumerable<Deck> decks)
	{
		int most = ParametersManager.Instance.Max_Duplicates_In_Deck;
		List<CardForm> fresh = null;
		foreach (Deck deck in decks)
		{
			foreach (IGrouping<CardForm, CardItem> copies in deck.GetCards().GroupBy(card => card.Form).ToList())
			{
				if (copies.Count() <= most || !Replaced.ContainsValue(copies.Key.ID))
				{
					continue;
				}
				fresh = fresh ?? Replaced.Values.Distinct().Select(id => CardDataManager.Instance.GetCard(id, false)).Where(form => form != null).ToList();
				foreach (CardItem extra in copies.Skip(most).ToList())
				{
					CardForm other = fresh.Where(form => form.Type == copies.Key.Type && form.Faction == copies.Key.Faction && form.Quality == copies.Key.Quality && deck.GetCards().Count(card => card.Form == form) < most)
						.OrderBy(form => Math.Abs(form.Cost - copies.Key.Cost)).ThenBy(form => form.ID, StringComparer.Ordinal).FirstOrDefault();
					if (other != null)
					{
						extra.Form = other;
					}
				}
			}
		}
	}

	// The game's own backup is renewed at every start. These are made once each, before any old card of that set in a
	// save is replaced, and never touched again.
	public static void KeepOldSave(string path, string contents)
	{
		KeepOldSave(path, contents, OldIron, "game.before-new-cards.json");
		KeepOldSave(path, contents, OldNations, "game.before-nations.json");
		KeepOldSave(path, contents, OldMercenaries, "game.before-mercenaries.json");
		KeepOldSave(path, contents, OldBuildings, "game.before-buildings.json");
		KeepOldSave(path, contents, OldSpells, "game.before-spells.json");
	}

	private static void KeepOldSave(string path, string contents, Dictionary<string, string> old, string name)
	{
		string copy = Path.Combine(Path.GetDirectoryName(path), name);
		if (!string.IsNullOrEmpty(contents) && !File.Exists(copy) && File.Exists(path) && old.Keys.Any(id => contents.Contains("\"" + id + "\"")))
		{
			File.Copy(path, copy);
		}
	}
}
