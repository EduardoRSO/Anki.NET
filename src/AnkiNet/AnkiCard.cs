namespace AnkiNet;

/// <summary>
/// Represents an Anki card, defined from an <see cref="AnkiNote"/>.
/// </summary>
public readonly record struct AnkiCard
{
	/// <summary>
	/// Id of the card.
	/// </summary>
	public long Id { get; }

	/// <summary>
	/// <see cref="AnkiNote"/> used to create this card.
	/// </summary>
	public AnkiNote Note { get; }

	/// <summary>
	/// Card ordinal value persisted to cards.ord.
	/// For standard models this is the card template ordinal.
	/// For cloze models this is the cloze index minus one.
	/// </summary>
	public long CardOrdinal { get; }

	/// <summary>
	/// Backward-compatible alias for <see cref="CardOrdinal"/>.
	/// </summary>
	[Obsolete("Use CardOrdinal instead. This value now represents cards.ord for both standard and cloze models.")]
	public long NoteCardTypeOrdinal => CardOrdinal;

	public AnkiCard(long id, AnkiNote note, long cardOrdinal)
	{
		Id = id;
		Note = note;
		CardOrdinal = cardOrdinal;
	}
}