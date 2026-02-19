namespace AnkiNet;

/// <summary>
/// Defines an Anki note (or model) used as a template to create one or several cards.
/// </summary>
/// <remarks>This is called "model" in the Anki database.</remarks>
public record struct AnkiNoteType
{
    /// <summary>
    /// Id of the note type.
    /// </summary>
    public long Id { get; internal set; }

    /// <summary>
    /// Name of the note type.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Card types (templates) of the note type.
    /// </summary>
    public AnkiCardType[] CardTypes { get; }

    /// <summary>
    /// Field names of the note type, used in the <see cref="AnkiCardType"/> templates.
    /// </summary>
    public string[] FieldNames { get; }

    /// <summary>
    /// CSS to apply on the <see cref="AnkiCardType"/> templates.
    /// </summary>
    public string? Css { get; }

    /// <summary>
    /// Model type (standard or cloze).
    /// </summary>
    public AnkiNoteTypeModelType ModelType { get; }

    /// <summary>
    /// Field ordinal used for browser sorting.
    /// </summary>
    public int BrowserSortField { get; }

    /// <summary>
    /// Field definitions including name, ordinal, font, size, and other properties.
    /// </summary>
    public AnkiField[] Fields { get; }

    /// <summary>
    /// Optional required-field rules for standard card generation.
    /// </summary>
    public AnkiRequiredFieldRule[] RequiredFieldRules { get; }

    /// <summary>
    /// Create a new note type, with undefined Id, to pass to <see cref="AnkiCollection.CreateNoteType(AnkiNoteType)"/>.
    /// </summary>
    /// <param name="name">Name of the note type.</param>
    /// <param name="cardTypes">Card types (templates) of the note type.</param>
    /// <param name="fieldNames">Field names of the note type, used in the <see cref="AnkiCardType"/> templates.</param>
    /// <param name="css">CSS to apply on the <see cref="AnkiCardType"/> templates</param>
    public AnkiNoteType(
        string name,
        AnkiCardType[] cardTypes,
        string[] fieldNames,
        string? css = null,
        AnkiNoteTypeModelType modelType = AnkiNoteTypeModelType.Standard,
        int browserSortField = 0,
        AnkiRequiredFieldRule[]? requiredFieldRules = null)
        : this(-1, name, cardTypes, fieldNames, css, modelType, browserSortField, requiredFieldRules)
    {
    }

    /// <summary>
    /// Create a new note type with custom field definitions, with undefined Id.
    /// </summary>
    /// <param name="name">Name of the note type.</param>
    /// <param name="cardTypes">Card types (templates) of the note type.</param>
    /// <param name="fields">Field definitions including properties.</param>
    /// <param name="css">CSS to apply on the <see cref="AnkiCardType"/> templates</param>
    public AnkiNoteType(
        string name,
        AnkiCardType[] cardTypes,
        AnkiField[] fields,
        string? css = null,
        AnkiNoteTypeModelType modelType = AnkiNoteTypeModelType.Standard,
        int browserSortField = 0,
        AnkiRequiredFieldRule[]? requiredFieldRules = null)
        : this(-1, name, cardTypes, fields, css, modelType, browserSortField, requiredFieldRules)
    {
    }

    internal AnkiNoteType(
        long id,
        string name,
        AnkiCardType[] cardTypes,
        string[] fieldNames,
        string? css,
        AnkiNoteTypeModelType modelType = AnkiNoteTypeModelType.Standard,
        int browserSortField = 0,
        AnkiRequiredFieldRule[]? requiredFieldRules = null)
    {
        if (cardTypes.Length < 1)
        {
            throw new ArgumentException("AnkiNoteType needs at least one AnkiCardType");
        }

        Id = id;
        Name = name;
        CardTypes = cardTypes;
        FieldNames = fieldNames;
        Css = css;
        ModelType = modelType;
        BrowserSortField = browserSortField;
        RequiredFieldRules = requiredFieldRules ?? Array.Empty<AnkiRequiredFieldRule>();
        
        // Create default AnkiField array from field names
        Fields = fieldNames.Select((name, index) => new AnkiField(name, index)).ToArray();
    }

    internal AnkiNoteType(
        long id,
        string name,
        AnkiCardType[] cardTypes,
        AnkiField[] fields,
        string? css,
        AnkiNoteTypeModelType modelType = AnkiNoteTypeModelType.Standard,
        int browserSortField = 0,
        AnkiRequiredFieldRule[]? requiredFieldRules = null)
    {
        if (cardTypes.Length < 1)
        {
            throw new ArgumentException("AnkiNoteType needs at least one AnkiCardType");
        }

        Id = id;
        Name = name;
        CardTypes = cardTypes;
        FieldNames = fields.Select(f => f.Name).ToArray();
        Fields = fields;
        Css = css;
        ModelType = modelType;
        BrowserSortField = browserSortField;
        RequiredFieldRules = requiredFieldRules ?? Array.Empty<AnkiRequiredFieldRule>();
    }
}
