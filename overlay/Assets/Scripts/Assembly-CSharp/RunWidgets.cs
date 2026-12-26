using System;
using System.Collections.Generic;
using UnityEngine;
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

	public static readonly Vector2 CardSize = new Vector2(200f, 290f);

	private static Font font;
	private static Sprite round, circle;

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

	// Text shrinks to fit its box.
	public static Text Label(Transform parent, string text, float x, float y, float width, float height, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
	{
		Text label = Area(parent, "Text", x, y, width, height).gameObject.AddComponent<Text>();
		label.font = Lettering;
		label.text = text;
		label.color = color;
		label.alignment = anchor;
		label.fontSize = size;
		label.resizeTextForBestFit = true;
		label.resizeTextMinSize = 8;
		label.resizeTextMaxSize = size;
		label.raycastTarget = false;
		return label;
	}

	public static Button Push(Transform parent, string name, string text, float x, float y, float width, float height, Color color, Action pressed)
	{
		Image box = Box(parent, name, x, y, width, height, color);
		Label(box.transform, text, 0f, 0f, width - 20f, height - 10f, 26, Color.white);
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
	public static void Picture(Transform parent, string atlasName, string spriteName, float x, float y, float width, float height)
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
		Color nation = NationColor(form.Faction);
		Color light = Color.Lerp(nation, Color.white, 0.6f);
		Image face = Box(parent, name, x, y, CardSize.x, CardSize.y, Ink);
		face.transform.localScale = Vector3.one * scale;
		Transform root = face.transform;
		Box(root, "Face", 0f, 0f, CardSize.x - 8f, CardSize.y - 8f, nation).raycastTarget = false;
		string type = Gears.TypeName(form, KFFLocalization.Get("!!" + form.Type.ToString().ToUpper()));
		Label(root, type, 14f, 129f, 120f, 20f, 15, Ink);
		Picture(root, form.IconAtlas, form.SpriteName, 0f, 56f, 176f, 122f);
		Box(root, "Name", 0f, -20f, 188f, 28f, light).raycastTarget = false;
		Label(root, form.Name + (card.Trained ? " +" : string.Empty), 0f, -20f, 180f, 26f, 18, Ink);
		Box(root, "Text", 0f, -73f, 188f, 76f, light).raycastTarget = false;
		string ability = (form.Type == CardType.Creature && !string.IsNullOrEmpty(form.CostDescription)) ? form.CostDescription + "\n" : string.Empty;
		Label(root, ability + card.Description, 0f, -73f, 180f, 72f, 14, Ink);
		Box(root, "Cost", -78f, 124f, 40f, 40f, new Color(0.35f, 0.2f, 0.5f), true).raycastTarget = false;
		Label(root, form.Cost.ToString(), -78f, 124f, 34f, 34f, 26, Color.white);
		if (form.Type == CardType.Creature)
		{
			Color stat = (card.Trained || card.Saddled != null) ? new Color(0.1f, 0.4f, 0.1f) : Ink;
			Label(root, "Attack " + card.ATK, -48f, -125f, 92f, 24f, 18, stat);
			Label(root, "Health " + card.DEF, 48f, -125f, 92f, 24f, 18, stat);
		}
		else
		{
			Label(root, new string('*', form.Rarity), 0f, -128f, 100f, 24f, 22, Ink);
		}
		if (pressed != null)
		{
			Clickable(face, pressed);
		}
		return face;
	}
}
