using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using System.Runtime.CompilerServices;

[assembly:InternalsVisibleTo("AnkiNet.Tests")]

namespace AnkiNet;

/// <summary>
/// Represents a collection of Anki templates, decks, notes and cards.
/// </summary>
public class AnkiCollection
{
    private const long DefaultDeckId = 1L;
    private const string DefaultDeckName = "Default";

    private readonly Dictionary<long, AnkiNoteType> _noteTypes;
    private readonly Dictionary<long, AnkiDeck> _decks;
    private readonly Dictionary<long, AnkiNote> _notes;
    private readonly Dictionary<long, AnkiCard> _cards;
    private readonly List<(string SourceFilePath, string AnkiFileName)> _mediaFiles;
    private readonly List<AnkiMediaFile> _embeddedMediaFiles;
    private static readonly Regex ClozeIndexRegex = new("{{\\s*c(?<index>\\d+)::", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>
    /// Create a new Anki collection.
    /// </summary>
    public AnkiCollection()
    {
        _noteTypes = new Dictionary<long, AnkiNoteType>();
        _decks = new Dictionary<long, AnkiDeck>
        {
            {DefaultDeckId, new(DefaultDeckId, DefaultDeckName)}
        };
        _notes = new Dictionary<long, AnkiNote>();
        _cards = new Dictionary<long, AnkiCard>();
        _mediaFiles = new List<(string SourceFilePath, string AnkiFileName)>();
        _embeddedMediaFiles = new List<AnkiMediaFile>();
    }

    /// <summary>
    /// Lists all decks of the collection.
    /// </summary>
    public AnkiDeck[] Decks => _decks.Values.ToArray();

    /// <summary>
    /// Returns a deep copy of all the <see cref="AnkiNoteType"/> of the collection.
    /// </summary>
    public AnkiNoteType[] NoteTypes => _noteTypes.Values.ToArray();

    /// <summary>
    /// Get the default deck (with id 1) of the collection.
    /// </summary>
    public AnkiDeck DefaultDeck => _decks[DefaultDeckId];

    /// <summary>
    /// Adds a media file to include in the exported .apkg package.
    /// </summary>
    /// <param name="sourceFilePath">Path to the media file to embed.</param>
    /// <param name="ankiFileName">Optional target file name used by Anki references. If null or empty, the source file name is used.</param>
    public void AddMediaFile(string sourceFilePath, string? ankiFileName = null)
    {
        if (string.IsNullOrWhiteSpace(sourceFilePath))
        {
            throw new ArgumentException("Media source file path cannot be null or empty", nameof(sourceFilePath));
        }

        var resolvedAnkiFileName = string.IsNullOrWhiteSpace(ankiFileName)
            ? Path.GetFileName(sourceFilePath)
            : ankiFileName;

        if (string.IsNullOrWhiteSpace(resolvedAnkiFileName))
        {
            throw new ArgumentException("Media file name cannot be null or empty", nameof(ankiFileName));
        }

        _mediaFiles.Add((sourceFilePath, resolvedAnkiFileName));
    }

    internal IReadOnlyList<(string SourceFilePath, string AnkiFileName)> MediaFiles => _mediaFiles;

    /// <summary>
    /// Embedded media files read from a .apkg file.
    /// </summary>
    public AnkiMediaFile[] EmbeddedMediaFiles => _embeddedMediaFiles.ToArray();

    internal void AddEmbeddedMediaFile(string name, byte[] content)
    {
        _embeddedMediaFiles.Add(new AnkiMediaFile(name, content));
    }

    /// <summary>
    /// Gets the deck associated to the given deck id.
    /// </summary>
    /// <param name="deckId">The id of the deck to get.</param>
    /// <param name="deck">The deck associated with the given id if it exists.</param>
    /// <returns>True if the given deck id exists in the collection.</returns>
    public bool TryGetDeckById(long deckId, [MaybeNullWhen(false)] out AnkiDeck deck)
    {
        return _decks.TryGetValue(deckId, out deck);
    }

    /// <summary>
    /// Gets the deck associated to the given deck name.
    /// </summary>
    /// <param name="deckName">The name of the deck to get.</param>
    /// <param name="deck">The deck associated with the given name if it exists.</param>
    /// <returns>True if the given deck name exists in the collection.</returns>
    public bool TryGetDeckByName(string deckName, [MaybeNullWhen(false)] out AnkiDeck deck)
    {
        deck = _decks.Values.SingleOrDefault(d => d.Name == deckName);
        return deck != null;
    }

    /// <summary>
    /// Gets the note type associated to the given note type id.
    /// </summary>
    /// <param name="noteTypeId">The id of the note type to get.</param>
    /// <param name="noteType">The note type associated with the given id if it exists.</param>
    /// <returns>True if the given note type id exists in the collection.</returns>
    public bool TryGetNoteTypeById(long noteTypeId, [MaybeNullWhen(false)] out AnkiNoteType noteType)
    {
        return _noteTypes.TryGetValue(noteTypeId, out noteType);
    }

    /// <summary>
    /// Gets the note type associated to the given note type name.
    /// </summary>
    /// <param name="noteTypeName">The name of the note type to get.</param>
    /// <param name="noteType">The note type associated with the given name if it exists.</param>
    /// <returns>True if the given note type name exists in the collection.</returns>
    public bool TryGetNoteTypeByName(string noteTypeName, [MaybeNullWhen(false)] out AnkiNoteType noteType)
    {
        noteType = _noteTypes.Values.SingleOrDefault(d => d.Name == noteTypeName);
        return noteType != null;
    }

    /// <summary>
    /// Create and add a new <see cref="AnkiNoteType"/> to this collection, given the input note type.
    /// </summary>
    /// <param name="noteType">Note type to add to the collection.</param>
    /// <returns>The id of the added note type.</returns>
    public long CreateNoteType(AnkiNoteType noteType)
    {
        var newId = IdFactory.Create();
        while (_noteTypes.ContainsKey(newId))
        {
            newId++;
        }

        noteType.Id = newId;
        AddNoteType(noteType);

        return newId;
    }

    /// <summary>
    /// Create and add a new <see cref="AnkiDeck"/> to the collection.
    /// Throws an exception if a deck with the same name already exists.
    /// </summary>
    /// <param name="name">Name of the deck to create.</param>
    /// <returns>The id of the created deck.</returns>
    public long CreateDeck(string name)
    {
        var newId = IdFactory.Create();
        while (_decks.ContainsKey(newId))
        {
            newId++;
        }

        AddDeck(newId, name);
        return newId;
    }

    /// <summary>
    /// Create and add a new note and associated cards to the collection.
    /// </summary>
    /// <param name="deckId">Id of the deck to insert the note and cards to.</param>
    /// <param name="noteTypeId">Id of the note type (template) to use to create the nnote and cards.</param>
    /// <param name="fields">Fields of the note to create.</param>
    /// <exception cref="ArgumentException">If the deckId, noteTypeId do not exist, or if the fields count is more than the lengtho of the <see cref="AnkiNoteType.FieldNames"/></exception>
    public void CreateNote(long deckId, long noteTypeId, params string[] fields)
    {
        if (!_decks.ContainsKey(deckId))
        {
            throw new ArgumentException($"Unknown deck id '{deckId} in this collection");
        }

        if (!_noteTypes.TryGetValue(noteTypeId, out var existingNoteType))
        {
            throw new ArgumentException($"Unknown note type '{noteTypeId}' in this collection");
        }

        if (fields.Length > existingNoteType.FieldNames.Length)
        {
            throw new ArgumentException($"Cannot create a note with more fields ({fields.Length}) than the note type ({existingNoteType.FieldNames.Length})");
        }

        var newNoteId = IdFactory.Create();
        while (_notes.ContainsKey(newNoteId))
        {
            newNoteId++;
        }

        // Create the single note
        var note = new AnkiNote(newNoteId, existingNoteType.Id, fields);
        _notes.Add(newNoteId, note);

        foreach (var cardOrdinal in GetCardOrdinals(existingNoteType, fields))
        {
            var newCardId = IdFactory.Create();
            while (_cards.ContainsKey(newCardId))
            {
                newCardId++;
            }

            var newCard = new AnkiCard(newCardId, note, cardOrdinal);
            _cards.Add(newCardId, newCard);
            _decks[deckId].AddCard(newCard);
        }
    }

    /// <summary>
    /// Create and add a new note with metadata and associated cards to the collection.
    /// </summary>
    /// <param name="deckId">Id of the deck to insert the note and cards to.</param>
    /// <param name="noteTypeId">Id of the note type (template) to use to create the note and cards.</param>
    /// <param name="fields">Fields of the note to create.</param>
    /// <param name="guid">Global unique identifier for this note (use empty string to auto-generate).</param>
    /// <param name="tags">Space-separated tags for this note.</param>
    /// <param name="modifiedDateTime">Modification timestamp in milliseconds (use 0 for current time).</param>
    /// <param name="updateSequenceNumber">Update sequence number for sync tracking (use -1 for default).</param>
    /// <exception cref="ArgumentException">If the deckId, noteTypeId do not exist, or if the fields count exceeds the note type's field count.</exception>
    public void CreateNoteWithMetadata(
        long deckId, 
        long noteTypeId, 
        string[] fields,
        string guid = "",
        string tags = "",
        long modifiedDateTime = 0,
        long updateSequenceNumber = -1)
    {
        if (!_decks.ContainsKey(deckId))
        {
            throw new ArgumentException($"Unknown deck id '{deckId} in this collection");
        }

        if (!_noteTypes.TryGetValue(noteTypeId, out var existingNoteType))
        {
            throw new ArgumentException($"Unknown note type '{noteTypeId}' in this collection");
        }

        if (fields.Length > existingNoteType.FieldNames.Length)
        {
            throw new ArgumentException($"Cannot create a note with more fields ({fields.Length}) than the note type ({existingNoteType.FieldNames.Length})");
        }

        var newNoteId = IdFactory.Create();
        while (_notes.ContainsKey(newNoteId))
        {
            newNoteId++;
        }

        // Preserve what the user provided - don't auto-generate
        var sortField = fields.Length > 0 ? fields[0] : string.Empty;

        // Create the note with metadata
        var note = new AnkiNote(
            newNoteId, 
            existingNoteType.Id, 
            fields, 
            guid,
            tags,
            0, // CreatedDateTime - set by InternalConverter when writing
            modifiedDateTime,
            updateSequenceNumber,
            sortField,
            0 // FieldChecksum - can be calculated later
        );
        _notes.Add(newNoteId, note);

        foreach (var cardOrdinal in GetCardOrdinals(existingNoteType, fields))
        {
            var newCardId = IdFactory.Create();
            while (_cards.ContainsKey(newCardId))
            {
                newCardId++;
            }

            var newCard = new AnkiCard(newCardId, note, cardOrdinal);
            _cards.Add(newCardId, newCard);
            _decks[deckId].AddCard(newCard);
        }
    }

    internal void AddNoteType(AnkiNoteType noteType)
    {
        if (_noteTypes.ContainsKey(noteType.Id))
        {
            throw new ArgumentException($"The collection already has a note type with id {noteType.Id}");
        }

        _noteTypes.Add(noteType.Id, noteType);
    }

    internal void AddDeck(long id, string name)
    {
        if (_decks.ContainsKey(id))
        {
            throw new ArgumentException($"The collection already has a deck with id {id}");
        }

        if (_decks.Values.Any(d => d.Name == name))
        {
            throw new ArgumentException($"The collection already has a deck with the name {name}");
        }

        var deck = new AnkiDeck(id, name);
        _decks.Add(id, deck);
    }

    internal void AddNoteWithCards(long noteId, long deckId, long noteTypeId, string[] fields, (long Ordinal, long Id)[] cardIds)
    {
        var note = new AnkiNote(noteId, noteTypeId, fields);
        _notes.Add(noteId, note);

        foreach (var (ordinal, id) in cardIds)
        {
            var newCard = new AnkiCard(id, note, ordinal);
            _cards.Add(id, newCard);
            _decks[deckId].AddCard(newCard);
        }
    }

    internal void AddNoteWithCards(
        long noteId, 
        long deckId, 
        long noteTypeId, 
        string[] fields, 
        (long Ordinal, long Id)[] cardIds,
        string guid,
        string tags,
        long modifiedDateTime,
        long updateSequenceNumber,
        string sortField,
        long fieldChecksum)
    {
        var note = new AnkiNote(noteId, noteTypeId, fields, guid, tags, 0, modifiedDateTime, updateSequenceNumber, sortField, fieldChecksum);
        _notes.Add(noteId, note);

        foreach (var (ordinal, id) in cardIds)
        {
            var newCard = new AnkiCard(id, note, ordinal);
            _cards.Add(id, newCard);
            _decks[deckId].AddCard(newCard);
        }
    }

    private static IEnumerable<long> GetCardOrdinals(AnkiNoteType noteType, string[] fields)
    {
        if (noteType.ModelType == AnkiNoteTypeModelType.Cloze)
        {
            return ExtractClozeCardOrdinals(fields);
        }

        return GetStandardCardOrdinals(noteType, fields);
    }

    private static IEnumerable<long> GetStandardCardOrdinals(AnkiNoteType noteType, string[] fields)
    {
        if (noteType.RequiredFieldRules.Length == 0)
        {
            return noteType.CardTypes.Select(cardType => cardType.Ordinal);
        }

        var rulesByCardOrdinal = noteType.RequiredFieldRules.ToDictionary(rule => rule.CardOrdinal, rule => rule);

        return noteType.CardTypes
            .Select(cardType => cardType.Ordinal)
            .Where(cardOrdinal => ShouldGenerateFromRule(rulesByCardOrdinal, cardOrdinal, fields));
    }

    private static bool ShouldGenerateFromRule(IReadOnlyDictionary<long, AnkiRequiredFieldRule> rulesByCardOrdinal, long cardOrdinal, string[] fields)
    {
        if (!rulesByCardOrdinal.TryGetValue(cardOrdinal, out var rule))
        {
            return true;
        }

        return rule.Condition switch
        {
            AnkiRequiredFieldCondition.None => false,
            AnkiRequiredFieldCondition.All => rule.FieldOrdinals.All(fieldOrdinal => IsFieldFilled(fields, fieldOrdinal)),
            _ => rule.FieldOrdinals.Any(fieldOrdinal => IsFieldFilled(fields, fieldOrdinal))
        };
    }

    private static bool IsFieldFilled(string[] fields, int fieldOrdinal)
    {
        if (fieldOrdinal < 0 || fieldOrdinal >= fields.Length)
        {
            return false;
        }

        return !string.IsNullOrWhiteSpace(fields[fieldOrdinal]);
    }

    private static IEnumerable<long> ExtractClozeCardOrdinals(string[] fields)
    {
        return fields
            .SelectMany(ExtractClozeIndices)
            .Distinct()
            .OrderBy(index => index)
            .Select(index => index - 1L);
    }

    private static IEnumerable<int> ExtractClozeIndices(string fieldValue)
    {
        if (string.IsNullOrWhiteSpace(fieldValue))
        {
            yield break;
        }

        foreach (Match match in ClozeIndexRegex.Matches(fieldValue))
        {
            if (int.TryParse(match.Groups["index"].Value, out var clozeIndex) && clozeIndex > 0)
            {
                yield return clozeIndex;
            }
        }
    }
}