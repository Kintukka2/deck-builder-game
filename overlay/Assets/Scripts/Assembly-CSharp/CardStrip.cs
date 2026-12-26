using UnityEngine;

// The light strip behind "Creature", at the top of a card. Spells and buildings have it painted into their frame,
// reaching up to the edge; for the other frames it is a separate, shorter piece that left a line of the picture above it.
// This gives it the painted one's place. It lies behind the frame, so its top can hide under the edge.
public static class CardStrip
{
	// Measured on Frame_Colorless, as parts of the frame's height, from its top.
	public const float Top = 0.02f;
	public const float Bottom = 0.1085f;

	public static void Fit(UISprite strip)
	{
		Transform frame = strip.transform.parent.Find("Card_Frame");
		if (frame == null)
		{
			return;
		}
		Vector3 place = strip.transform.localPosition;
		Vector3 size = strip.transform.localScale;
		float height = frame.localScale.y;
		place.y = frame.localPosition.y + height * (0.5f - (Top + Bottom) / 2f);
		size.y = height * (Bottom - Top);
		strip.transform.localPosition = place;
		strip.transform.localScale = size;
	}
}
