using System.Diagnostics.CodeAnalysis;

namespace ColonThreePet.Core.TextUtils;

/// <summary>
/// Represents styles that may be added to text (Bold, Italic, Strikethrough, etc.)
/// </summary>
public readonly struct FontStyle {
	public static readonly FontStyle Bold = new(1);
	public static readonly FontStyle Italic = new(1 << 1);
	public static readonly FontStyle Underline = new(1 << 2);
	public static readonly FontStyle Baseline = new(1 << 3);
	public static readonly FontStyle Striketrough = new(1 << 4);
	public static readonly FontStyle Overline = new(1 << 5);

	// bit positions from right to left
	// bold, italics, underlined
	// baseline, striketrhough, overline,
	private readonly byte style;

	/// <summary>Determines whether the text that this <see cref="FontStyle"/> is applied to is bold</summary>
	public readonly bool IsBold => (this.style & 1) != 0;
	/// <summary>Determines whether the text that this <see cref="FontStyle"/> is applied to is italic</summary>
	public readonly bool IsItalic => (this.style & (1 << 1)) != 0;
	/// <summary>Determines whether the text that this <see cref="FontStyle"/> is applied to is underlined</summary>
	public readonly bool IsUnderline => (this.style & (1 << 2)) != 0;
	/// <summary>Determines whether the text that this <see cref="FontStyle"/> is applied to is baselined</summary>
	public readonly bool IsBaseline => (this.style & (1 << 3)) != 0;
	/// <summary>Determines whether the text that this <see cref="FontStyle"/> is applied to is struck through</summary>
	public readonly bool IsStriketrough => (this.style & (1 << 4)) != 0;
	/// <summary>Determines whether the text that this <see cref="FontStyle"/> is applied to is overlined</summary>
	public readonly bool IsOverline => (this.style & (1 << 5)) != 0;

	/// <summary>
	/// Returns the string representation of this <see cref="FontStyle"/>.
	/// If <paramref name="internalState"/> is <see langword="true"/>,
	/// it returns the internal bit structure of the object,
	/// otherwise the returned string is identical to that returned by <see cref="ToString()"/>
	/// </summary>
	/// <param name="internalState"></param>
	public readonly string ToString(bool internalState)
		=> internalState
		? $"0b{this.style:B}"
		: this.ToString();

	/// <summary>
	/// Returns the string representation of this <see cref="FontStyle"/>
	/// </summary>
	public readonly override string ToString() {
		var styles = new List<string>(6);
		if (this.IsBold) styles.Add("Bold");
		if (this.IsItalic) styles.Add("Italic");
		if (this.IsUnderline) styles.Add("Underline");
		if (this.IsBaseline) styles.Add("Baseline");
		if (this.IsStriketrough) styles.Add("Striketrough");
		if (this.IsOverline) styles.Add("Overline");
		
		return styles.Count == 0
			? "Font Style: [None]"
			: $"Font Style: [{string.Join(", ", styles)}]";
	}
	public readonly override bool Equals([NotNullWhen(true)] object? obj) => obj is FontStyle other && this == other;
	public readonly override int GetHashCode() => this.style.GetHashCode();

	private FontStyle(byte style) => this.style = style;

	/// <summary>Compares whether two <see cref="FontStyle"/>s are identical</summary>
	public static bool operator ==(FontStyle a, FontStyle b) => a.style == b.style;
	/// <summary>Compares whether two <see cref="FontStyle"/>s are different</summary>
	public static bool operator !=(FontStyle a, FontStyle b) => !(a == b);
	/// <summary>Adds font style flags from <paramref name="b"/> to <paramref name="a"/></summary>
	public static FontStyle operator +(FontStyle a, FontStyle b) => new((byte)(a.style | b.style));
	/// <summary>
	/// Removes font style flags from <paramref name="b"/> to <paramref name="a"/>.
	/// If <paramref name="a"/> does not have flags that <paramref name="b"/> has,
	/// those flags will stay <see langword="false"/>
	/// </summary>
	public static FontStyle operator -(FontStyle a, FontStyle b) => new((byte)(a.style & (~b.style)));
}