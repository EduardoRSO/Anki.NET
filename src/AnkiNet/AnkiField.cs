namespace AnkiNet;

/// <summary>
/// Represents the properties of a field in an Anki note type.
/// </summary>
public readonly record struct AnkiField
{
    /// <summary>
    /// Name of the field.
    /// </summary>
    public string Name { get; init; }

    /// <summary>
    /// Ordinal position of the field (0-indexed).
    /// </summary>
    public int Ordinal { get; init; }

    /// <summary>
    /// Font name for this field (e.g., "Arial").
    /// </summary>
    public string Font { get; init; }

    /// <summary>
    /// Font size in points for this field.
    /// </summary>
    public int FontSize { get; init; }

    /// <summary>
    /// Whether this field uses right-to-left script.
    /// </summary>
    public bool IsRightToLeft { get; init; }

    /// <summary>
    /// Whether this field is sticky (retains last value when adding new notes).
    /// </summary>
    public bool IsSticky { get; init; }

    /// <summary>
    /// Optional description or notes for this field.
    /// </summary>
    public string Description { get; init; }

    /// <summary>
    /// Create a new field definition with minimal properties.
    /// </summary>
    /// <param name="name">Name of the field.</param>
    /// <param name="ordinal">Ordinal position of the field.</param>
    public AnkiField(string name, int ordinal)
    {
        Name = name;
        Ordinal = ordinal;
        Font = "Arial";
        FontSize = 20;
        IsRightToLeft = false;
        IsSticky = false;
        Description = string.Empty;
    }

    /// <summary>
    /// Create a new field definition with all properties.
    /// </summary>
    /// <param name="name">Name of the field.</param>
    /// <param name="ordinal">Ordinal position of the field.</param>
    /// <param name="font">Font name for this field.</param>
    /// <param name="fontSize">Font size in points.</param>
    /// <param name="isRightToLeft">Whether to use right-to-left script.</param>
    /// <param name="isSticky">Whether to make this field sticky.</param>
    /// <param name="description">Optional description for this field.</param>
    public AnkiField(string name, int ordinal, string font, int fontSize, bool isRightToLeft, bool isSticky, string? description = null)
    {
        Name = name;
        Ordinal = ordinal;
        Font = font;
        FontSize = fontSize;
        IsRightToLeft = isRightToLeft;
        IsSticky = isSticky;
        Description = description ?? string.Empty;;
    }
}
