// Iron Pikeman: whoever attacks it in the next battle takes damage.
public class BraceSelf : Stance
{
	protected override bool Taken
	{
		get { return base.Braced > 0; }
		set { base.Braced = value ? base.Data.Val1 : 0; }
	}

	protected override string Label
	{
		get { return "Braced"; }
	}
}
