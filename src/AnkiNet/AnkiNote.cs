namespace AnkiNet;

/// <summary>
/// Represents an Anki note, which can be mapped to one or more <see cref="AnkiCard"/>s.
/// </summary>
public readonly record struct AnkiNote
{
    /// <summary>
    /// Id of the note.
    /// </summary>
    public long Id { get; init; }

    /// <summary>
    /// Id of the <see cref="AnkiNoteType"/> used as a template for this note.
    /// </summary>
    public long NoteTypeId { get; init; }

    /// <summary>
    /// Values of the fields of this note, matching (or having less fields than) <see cref="AnkiNoteType.FieldNames"/>.
    /// </summary>
    public string[] Fields { get; init; }

    /// <summary>
    /// Global unique identifier for this note (format: 12-character alphanumeric string).
    /// </summary>
    public string Guid { get; init; }

    /// <summary>
    /// Space-separated tags for this note (e.g., " tag1 tag2 ").
    /// </summary>
    public string Tags { get; init; }

    /// <summary>
    /// DateTime when this note was created (Unix timestamp in milliseconds).
    /// </summary>
    public long CreatedDateTime { get; init; }

    /// <summary>
    /// DateTime when this note was last modified (Unix timestamp in milliseconds).
    /// </summary>
    public long ModifiedDateTime { get; init; }

    /// <summary>
    /// Update sequence number for synchronization tracking.
    /// </summary>
    public long UpdateSequenceNumber { get; init; }

    /// <summary>
    /// Value of the sort field for this note (typically the first field).
    /// </summary>
    public string SortField { get; init; }

    /// <summary>
    /// First 8 digits of SHA1 hash of the first field, as an integer (for deduplication).
    /// </summary>
    public long FieldChecksum { get; init; }

    /// <summary>
    /// Create a new note with basic properties (for backward compatibility and typical use).
    /// </summary>
    /// <param name="id">Id of the note.</param>
    /// <param name="noteTypeId">Id of the <see cref="AnkiNoteType"/> used as a template for this note.</param>
    /// <param name="fields">Values of the fields of this note.</param>
    public AnkiNote(long id, long noteTypeId, params string[] fields)
    {
        Id = id;
        NoteTypeId = noteTypeId;
        Fields = fields;
        Guid = string.Empty;
        Tags = string.Empty;
        CreatedDateTime = 0;
        ModifiedDateTime = 0;
        UpdateSequenceNumber = -1;
        SortField = fields.Length > 0 ? fields[0] : string.Empty;
        FieldChecksum = 0;
    }

    /// <summary>
    /// Create a new note with full metadata.
    /// </summary>
    public AnkiNote(long id, long noteTypeId, string[] fields, string guid, string tags, 
        long createdDateTime, long modifiedDateTime, long updateSequenceNumber, 
        string sortField, long fieldChecksum)
    {
        Id = id;
        NoteTypeId = noteTypeId;
        Fields = fields;
        Guid = guid;
        Tags = tags;
        CreatedDateTime = createdDateTime;
        ModifiedDateTime = modifiedDateTime;
        UpdateSequenceNumber = updateSequenceNumber;
        SortField = sortField;
        FieldChecksum = fieldChecksum;
    }
}