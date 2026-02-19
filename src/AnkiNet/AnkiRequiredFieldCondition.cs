namespace AnkiNet;

/// <summary>
/// Requirement condition for deciding whether a card template should generate a card.
/// </summary>
public enum AnkiRequiredFieldCondition
{
    /// <summary>
    /// Never generate a card for this template.
    /// </summary>
    None,

    /// <summary>
    /// Generate a card only if all configured fields have values.
    /// </summary>
    All,

    /// <summary>
    /// Generate a card if any configured field has a value.
    /// </summary>
    Any
}