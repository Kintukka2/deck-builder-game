using UnityEngine;

// Keeps a card's name on one line. A long one, such as a creature from the Forge, is written smaller instead of
// running into the text below. Remembers the size the label had, because the game uses each label for many cards.
public class CardName : MonoBehaviour
{
	private Vector3 scale;
	private int width;

	public static void Write(UILabel label, string name)
	{
		CardName keeper = label.GetComponent<CardName>();
		if (keeper == null)
		{
			keeper = label.gameObject.AddComponent<CardName>();
			keeper.scale = label.transform.localScale;
			keeper.width = label.lineWidth;
		}
		label.text = name;
		if (keeper.width <= 0 || label.font == null || label.shrinkToFit)
		{
			return;
		}
		label.lineWidth = 0;
		float needed = label.font.CalculatePrintedSize(name, false, UIFont.SymbolStyle.None).x * keeper.scale.x;
		float part = Mathf.Min(1f, keeper.width / Mathf.Max(1f, needed));
		label.transform.localScale = new Vector3(keeper.scale.x * part, keeper.scale.y * part, keeper.scale.z);
	}
}
