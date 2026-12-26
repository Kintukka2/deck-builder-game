using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Building blocks for the run's screens, made in code with Unity's own UI. Positions are in a 1280x720
// picture, measured from the parent's centre.
public static class RunWidgets
{
	public static readonly Color Ink = new Color(0.17f, 0.12f, 0.09f);
	public static readonly Color Parchment = new Color(0.94f, 0.88f, 0.74f);
	public static readonly Color Leather = new Color(0.33f, 0.22f, 0.15f);
	public static readonly Color Gold = new Color(0.96f, 0.76f, 0.28f);
	public static readonly Color Faded = new Color(0.62f, 0.55f, 0.46f);
	public static readonly Color Blood = new Color(0.72f, 0.2f, 0.16f);
	public static readonly Color Moss = new Color(0.33f, 0.55f, 0.25f);

	public static readonly Color Slate = new Color(0.19f, 0.31f, 0.37f);

	public static readonly Vector2 CardSize = new Vector2(200f, 290f);

	// The nearest thing to a mount among the game's own pictures.
	public const string DINO = "Creature_CottonsaurusRex";

	private static Font font;
	private static Sprite round, circle;

	// The game's own button for each of our colours.
	private static readonly Dictionary<Color, string> ButtonArt = new Dictionary<Color, string>
	{
		{ Blood, "uiButtonRed" }, { Moss, "uiButtonGreen" }, { Gold, "uiButtonGold" }, { Faded, "uiButtonBlue" }
	};

	private static readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();
	private static UIAtlas[] atlases;

	// One of the game's own interface pictures, with its stretchable borders. Null if there is none.
	public static Sprite Art(string name)
	{
		Sprite found;
		if (art.TryGetValue(name, out found) && found != null)
		{
			return found;
		}
		if (atlases == null)
		{
			// Copied from the port's own by patches/012-expedition.sh.
			atlases = new[] { "ExpeditionArt2", "ExpeditionArt1", "ExpeditionArt3" }.Select(file => Resources.Load<UIAtlas>(file)).Where(atlas => atlas != null).ToArray();
		}
		foreach (UIAtlas atlas in atlases)
		{
			UIAtlas.Sprite piece = atlas.GetSprite(name);
			Texture2D texture = atlas.texture as Texture2D;
			if (piece == null || texture == null)
			{
				continue;
			}
			Rect outer = InPixels(atlas, piece.outer, texture), inner = InPixels(atlas, piece.inner, texture);
			var border = new Vector4(inner.xMin - outer.xMin, inner.yMin - outer.yMin, outer.xMax - inner.xMax, outer.yMax - inner.yMax);
			return art[name] = Sprite.Create(texture, outer, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
		}
		return null;
	}

	// Measured from the bottom left, as Unity's sprites are.
	private static Rect InPixels(UIAtlas atlas, Rect area, Texture2D texture)
	{
		if (atlas.coordinates == UIAtlas.Coordinates.Pixels)
		{
			return new Rect(area.x, texture.height - area.y - area.height, area.width, area.height);
		}
		return new Rect(Mathf.Round(area.x * texture.width), Mathf.Round(area.y * texture.height), Mathf.Round(area.width * texture.width), Mathf.Round(area.height * texture.height));
	}

	private static Font Lettering
	{
		get
		{
			if (font == null)
			{
				// Copied from the port's own fonts by patches/012-expedition.sh.
				font = Resources.Load<Font>("ExpeditionFont") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			}
			return font;
		}
	}

	private static Sprite Round
	{
		get { return round = round ?? Shape(32, 9f); }
	}

	private static Sprite Circle
	{
		get { return circle = circle ?? Shape(128, 64f); }
	}

	// A white square with rounded corners that can be stretched.
	private static Sprite Shape(int size, float radius)
	{
		var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
		for (int x = 0; x < size; x++)
		{
			for (int y = 0; y < size; y++)
			{
				float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
				float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
				texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f)));
			}
		}
		texture.Apply();
		return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * radius);
	}

	public static RectTransform Area(Transform parent, string name, float x, float y, float width, float height)
	{
		var area = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
		area.SetParent(parent, false);
		area.sizeDelta = new Vector2(width, height);
		area.anchoredPosition = new Vector2(x, y);
		return area;
	}

	public static Image Box(Transform parent, string name, float x, float y, float width, float height, Color color, bool asCircle = false)
	{
		Image image = Area(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
		image.sprite = asCircle ? Circle : Round;
		image.type = asCircle ? Image.Type.Simple : Image.Type.Sliced;
		image.color = color;
		return image;
	}

	// A stretched piece of the game's art, or a plain box if it is missing. Its border gets thinner as "fine" grows.
	public static Image Panel(Transform parent, string name, string artName, float x, float y, float width, float height, Color plain, float fine = 1.6f)
	{
		Image image = Box(parent, name, x, y, width, height, plain);
		Sprite sprite = Art(artName);
		if (sprite != null)
		{
			image.sprite = sprite;
			image.color = Color.white;
			image.pixelsPerUnitMultiplier = Mathf.Max(fine, (sprite.border.x + sprite.border.z) / width, (sprite.border.y + sprite.border.w) / height);
		}
		return image;
	}

	// The dark box in a bolted frame that the menus write their messages in.
	public static Image Window(Transform parent, string name, float x, float y, float width, float height)
	{
		Image box = Panel(parent, name, "PopUpSprite_2", x, y, width - 16f, height - 16f, Slate);
		if (Art("QuestInfo_BG2_Small") != null)
		{
			Panel(box.transform, "Frame", "QuestInfo_BG2_Small", 0f, 0f, width, height, Slate).raycastTarget = false;
		}
		return box;
	}

	// A small picture that keeps its shape.
	public static void Icon(Transform parent, string artName, float x, float y, float size)
	{
		Sprite sprite = Art(artName);
		if (sprite != null)
		{
			Image image = Area(parent, "Icon", x, y, size, size).gameObject.AddComponent<Image>();
			image.sprite = sprite;
			image.preserveAspect = true;
			image.raycastTarget = false;
		}
	}

	// Part of a card's picture in a round frame.
	public static void Portrait(Transform parent, string atlasName, string spriteName, float x, float y, float size)
	{
		Box(parent, "Edge", x, y, size + 6f, size + 6f, Ink, true).raycastTarget = false;
		Image disc = Box(parent, "Portrait", x, y, size, size, Color.white, true);
		disc.raycastTarget = false;
		disc.gameObject.AddComponent<Mask>();
		Picture(disc.transform, atlasName, spriteName, 0f, 0f, size * 1.2f, size * 1.2f);
	}

	// The game's lettering on buttons and dark boxes: light with a dark edge.
	public static Text Sign(Transform parent, string text, float x, float y, float width, float height, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
	{
		Text label = Label(parent, text, x, y, width, height, size, color, anchor);
		Outline edge = label.gameObject.AddComponent<Outline>();
		edge.effectColor = new Color(0.04f, 0.06f, 0.08f, 0.9f);
		edge.effectDistance = Vector2.one * Mathf.Clamp(size / 8f, 2f, 4f);
		return label;
	}

	// Text shrinks to fit its box. Drawn at twice the size and scaled down, so it stays sharp on enlarged cards.
	public static Text Label(Transform parent, string text, float x, float y, float width, float height, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
	{
		Text label = Area(parent, "Text", x, y, width * 2f, height * 2f).gameObject.AddComponent<Text>();
		label.transform.localScale = Vector3.one * 0.5f;
		label.font = Lettering;
		label.text = text;
		label.color = color;
		label.alignment = anchor;
		label.fontSize = size * 2;
		label.resizeTextForBestFit = true;
		label.resizeTextMinSize = 14;
		label.resizeTextMaxSize = size * 2;
		label.raycastTarget = false;
		return label;
	}

	public static Button Push(Transform parent, string name, string text, float x, float y, float width, float height, Color color, Action pressed)
	{
		string look;
		Image box = Panel(parent, name, ButtonArt.TryGetValue(color, out look) ? look : string.Empty, x, y, width, height, color, 1.9f);
		Sign(box.transform, text, 0f, 2f, width - 36f, height - 18f, 26, Color.white);
		return Clickable(box, pressed);
	}

	// The main menu's BATTLE! button with our own words.
	public static Button BigPush(Transform parent, string name, string text, float x, float y, float width, Action pressed)
	{
		Sprite sprite = Art("uiBattle");
		if (sprite == null)
		{
			return Push(parent, name, text, x, y, width, width * 0.3f, Blood, pressed);
		}
		float scale = width / sprite.rect.width;
		Image box = Area(parent, name, x, y, width, sprite.rect.height * scale).gameObject.AddComponent<Image>();
		box.sprite = sprite;
		// The word is painted on: cover it with the red around it.
		Image cover = Box(box.transform, "Cover", 2f * scale, 5f * scale, 222f * scale, 62f * scale, new Color32(200, 21, 21, 255));
		cover.pixelsPerUnitMultiplier = 1.5f;
		cover.raycastTarget = false;
		Sign(box.transform, text, 0f, 4f * scale, 236f * scale, 64f * scale, Mathf.RoundToInt(48f * scale), Color.white);
		return Clickable(box, pressed);
	}

	// A big choice: a picture, a title and what it does, all of it clickable.
	public static Button Choice(Transform parent, string name, string icon, string title, string text, float x, float y, float width, float height, Action pressed)
	{
		Image box = Window(parent, name, x, y, width, height);
		if (icon == DINO)
		{
			Portrait(box.transform, "CardArtAtlas", DINO, 0f, height / 2f - 76f, 98f);
		}
		else
		{
			Icon(box.transform, icon, 0f, height / 2f - 78f, 92f);
		}
		Sign(box.transform, title, 0f, height / 2f - 150f, width - 70f, 44f, 32, Gold);
		Sign(box.transform, text, 0f, -height / 2f + (height - 180f) / 2f + 22f, width - 80f, height - 210f, 23, Color.white);
		return Clickable(box, pressed);
	}

	public static Button Clickable(Image box, Action pressed)
	{
		Button button = box.gameObject.AddComponent<Button>();
		ColorBlock colors = button.colors;
		colors.highlightedColor = new Color(0.86f, 0.86f, 0.86f);
		colors.selectedColor = Color.white;
		button.colors = colors;
		button.navigation = new Navigation { mode = Navigation.Mode.None };
		button.onClick.AddListener(() => pressed());
		box.gameObject.AddComponent<RunHover>();
		return button;
	}

	public static void Line(Transform parent, Vector2 from, Vector2 to, float width, Color color)
	{
		Vector2 way = to - from;
		Image line = Box(parent, "Path", (from.x + to.x) / 2f, (from.y + to.y) / 2f, way.magnitude, width, color);
		line.sprite = null;
		line.raycastTarget = false;
		line.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
	}

	public static Color NationColor(LandscapeType nation)
	{
		return FactionManager.Instance.GetFactionData(nation).FactionColor;
	}

	public static Color NationColor(Faction nation)
	{
		return (nation == Faction.Universal) ? new Color(0.72f, 0.7f, 0.66f) : FactionManager.Instance.GetFactionData(nation).FactionColor;
	}

	// A picture out of one of the game's atlases.
	private static void Picture(Transform parent, string atlasName, string spriteName, float x, float y, float width, float height)
	{
		GameObject holder = SLOTGameSingleton<SLOTResourceManager>.GetInstance().LoadResource(atlasName) as GameObject;
		UIAtlas atlas = (holder == null) ? null : holder.GetComponent<UIAtlas>();
		UIAtlas.Sprite sprite = (atlas == null) ? null : atlas.GetSprite(spriteName);
		if (sprite == null)
		{
			return;
		}
		RawImage image = Area(parent, "Picture", x, y, width, height).gameObject.AddComponent<RawImage>();
		image.texture = atlas.texture;
		image.uvRect = (atlas.coordinates == UIAtlas.Coordinates.Pixels) ? NGUIMath.ConvertToTexCoords(sprite.outer, atlas.texture.width, atlas.texture.height) : sprite.outer;
		image.raycastTarget = false;
	}

	// A card face, drawn from the card's own data: works for every card, art or no art.
	public static Image Card(Transform parent, string name, CardItem card, float x, float y, float scale, Action pressed)
	{
		CardForm form = card.Form;
		FactionData nation = FactionManager.Instance.GetFactionData(form.Faction);
		Color color = (form.Faction == Faction.Universal) ? new Color(0.9f, 0.84f, 1f) : NationColor(form.Faction);
		Color light = Color.Lerp(color, Color.white, 0.6f);
		Image face = Box(parent, name, x, y, CardSize.x - 4f, CardSize.y - 4f, Ink);
		face.transform.localScale = Vector3.one * scale;
		Transform root = face.transform;
		Picture(root, form.IconAtlas, form.SpriteName, 0f, 51f, 184f, 142f);
		Box(root, "Type", 0f, 126f, 184f, 24f, light).raycastTarget = false;
		Panel(root, "Cost", "Frame_Cost", -68f, 113f, 42f, 42f, new Color(0.35f, 0.2f, 0.5f)).raycastTarget = false;
		// The frame has the nation's colour painted under the text.
		Image frame = Panel(root, "Frame", nation.CardFrameSprite, 0f, 0f, CardSize.x, CardSize.y, Color.clear);
		frame.color = (frame.color == Color.clear) ? Color.clear : nation.CardFrameColor;
		frame.raycastTarget = false;
		Box(root, "Name", 0f, -26f, 182f, 26f, light).raycastTarget = false;
		Box(root, "Text", 0f, -89f, 182f, 96f, light).raycastTarget = false;
		string type = Gears.TypeName(form, KFFLocalization.Get("!!" + form.Type.ToString().ToUpper()));
		Label(root, type, 6f, 126f, 104f, 20f, 15, Ink);
		if (!string.IsNullOrEmpty(nation.LandscapeIcon))
		{
			Icon(root, nation.LandscapeIcon, 80f, 125f, 20f);
		}
		Label(root, form.Name + (card.Trained ? " +" : string.Empty), 0f, -26f, 176f, 25f, 18, Ink);
		string ability = (form.Type == CardType.Creature && !string.IsNullOrEmpty(form.CostDescription)) ? form.CostDescription + "\n" : string.Empty;
		Label(root, ability + card.Description, 0f, -76f, 178f, 72f, 14, Ink);
		Sign(root, form.Cost.ToString(), -68f, 113f, 34f, 34f, 27, Color.white);
		if (form.Type == CardType.Creature)
		{
			Color stat = (card.Trained || card.Saddled != null) ? new Color(0.1f, 0.4f, 0.1f) : Ink;
			Icon(root, "Combat_Icon_ATK", -72f, -125f, 24f);
			Label(root, card.ATK.ToString(), -38f, -125f, 44f, 24f, 21, stat);
			Icon(root, "Combat_Icon_DEF", 28f, -125f, 24f);
			Label(root, card.DEF.ToString(), 62f, -125f, 44f, 24f, 21, stat);
		}
		else
		{
			for (int i = 0; i < form.Rarity; i++)
			{
				Icon(root, "UI_Star_Full", (i - (form.Rarity - 1) / 2f) * 22f, -125f, 22f);
			}
		}
		if (pressed != null)
		{
			Clickable(face, pressed);
		}
		return face;
	}
}

// Buttons grow a little under the pointer.
public class RunHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
	private Vector3 size;

	private void Start()
	{
		size = transform.localScale;
	}

	public void OnPointerEnter(PointerEventData pointer)
	{
		transform.localScale = size * 1.04f;
	}

	public void OnPointerExit(PointerEventData pointer)
	{
		transform.localScale = size;
	}
}
