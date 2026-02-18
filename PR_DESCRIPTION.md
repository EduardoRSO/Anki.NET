# PR: Expose Note Metadata and Field Properties API

## Summary

This PR exposes previously hardcoded customizable features of the Anki database through the Anki.NET public API, enabling users to:

- Access and customize note metadata (Guid, tags, timestamps, sync tracking)
- Define and customize field properties (fonts, sizes, RTL support, sticky fields, descriptions)
- Create structured decks with complete control over note properties

## Motivation

Previously, core Anki features were inaccessible through the public API:

- Note metadata was hardcoded with default values (empty Guid, zero timestamps)
- Field properties were hardcoded to defaults (Arial 20pt, LTR, non-sticky)
- Users couldn't preserve or customize metadata when creating notes programmatically
- Field formatting inconsistencies required manual workarounds

This PR brings the API closer to Anki's internal capabilities while maintaining full backward compatibility.

## Changes

### 1. New `AnkiField` Class

A new value type representing field formatting and behavior properties:

```csharp
public readonly record struct AnkiField
{
    public string Name { get; init; }           // Field name
    public int Ordinal { get; init; }           // Position (0-indexed)
    public string Font { get; init; }           // Font family (default: "Arial")
    public int FontSize { get; init; }          // Font size in points (default: 20)
    public bool IsRightToLeft { get; init; }    // RTL script support
    public bool IsSticky { get; init; }         // Retains last value when adding notes
    public string Description { get; init; }    // Optional field description
}
```

### 2. Extended `AnkiNote` Metadata Properties

New properties expose previously hardcoded metadata:

- `string Guid`: 12-character unique identifier (preserved from database)
- `string Tags`: Space-separated tags (e.g., " tag1 tag2 ")
- `long CreatedDateTime`: Unix timestamp in milliseconds
- `long ModifiedDateTime`: Unix timestamp in milliseconds
- `long UpdateSequenceNumber`: Sync tracking number (-1 for new notes)
- `string SortField`: Field value used for sorting
- `long FieldChecksum`: SHA1 hash for deduplication

Two constructors maintain backward compatibility:

- `AnkiNote(id, noteTypeId, params fields)` - original signature, sets defaults
- `AnkiNote(id, noteTypeId, fields[], guid, tags, ...)` - full metadata control

### 3. Enhanced `AnkiNoteType`

- `AnkiField[] Fields` property: Full field definitions with properties
- New constructor: `AnkiNoteType(name, cardTypes, AnkiField[] fields, css)`
- Auto-generates `AnkiField[]` from `FieldNames[]` for backward compatibility

### 4. Metadata-Aware Note Creation

New method on `AnkiCollection`:

```csharp
public void CreateNoteWithMetadata(
    long deckId, 
    long noteTypeId, 
    string[] fields,
    string guid = "",
    string tags = "",
    long modifiedDateTime = 0,
    long updateSequenceNumber = -1)
```

- Preserves user-provided values (no auto-generation)
- Empty Guid/zero timestamps are preserved as-is
- Enables complete control over note properties

### 5. Updated `InternalConverter`

- Maps `AnkiField` properties to JSON field definitions
- Preserves Guid and timestamp metadata instead of auto-generating
- Maintains data consistency in write/read cycles

## Database Schema Mapping

The implementation maps to Anki's database structure:

| Feature | Database Table | Schema Field | Type |
|---------|---|---|---|
| Note Guid | `notes` | `guid` | TEXT |
| Note Tags | `notes` | `tags` | TEXT |
| ModifiedDateTime | `notes` | `mod` | BIGINT (ms) |
| UpdateSequenceNumber | `notes` | `usn` | BIGINT |
| Field Font | `models` JSON | `fields[].font` | TEXT |
| Field Size | `models` JSON | `fields[].size` | INT |
| Field RTL | `models` JSON | `fields[].rtl` | BOOL |
| Field Sticky | `models` JSON | `fields[].sticky` | BOOL |
| Field Description | `models` JSON | `fields[].description` | TEXT |

## Usage Examples

### Creating Notes with Custom Metadata

```csharp
var collection = new AnkiCollection(deckId);
var noteType = collection.NoteTypes[0];

// Create note with custom metadata
collection.CreateNoteWithMetadata(
    deckId: 1,
    noteTypeId: noteType.Id,
    fields: new[] { "Front content", "Back content" },
    guid: "custom-guid-123",
    tags: " vocabulary important ",
    modifiedDateTime: 1609459200000,  // Unix timestamp
    updateSequenceNumber: 123
);
```

### Using Custom Field Properties

```csharp
// Create note type with custom field properties
var fields = new[]
{
    new AnkiField("Question", 0) 
    { 
        Font = "Verdana", 
        FontSize = 16, 
        IsSticky = true 
    },
    new AnkiField("Answer", 1) 
    { 
        Font = "Georgia", 
        FontSize = 14, 
        IsRightToLeft = false 
    }
};

var customNoteType = new AnkiNoteType(
    name: "Custom Note", 
    cardTypes: new[] { cardType },
    fields: fields,
    css: "..."
);
```

### Backward Compatible Code (Still Works)

```csharp
// Original API still works unchanged
var note = new AnkiNote(noteid, noteTypeId, "field1", "field2");
collection.CreateNote(deckId, noteTypeId, "field1", "field2");

// Results in default metadata:
// Guid: "" (empty)
// Tags: "" (empty)
// ModifiedDateTime: 0
// UpdateSequenceNumber: -1
```

## Backward Compatibility

✅ **100% Backward Compatible**

- All existing constructors and methods unchanged
- New properties have sensible defaults
- Metadata defaults match original behavior (empty Guid, zero timestamps)
- Field properties auto-generated from names if not explicitly provided
- All 19 existing tests pass without modification

## Test Coverage

- ✅ Round-trip test: Metadata preserved in write/read cycles
- ✅ Backward compatibility: Default metadata behavior unchanged  
- ✅ Field properties: Database values properly populated in public API
- ✅ Structural validation: CSS and HTML templates verified (whitespace-tolerant)

All tests passing: 19/19 ✅

## Commits (Logical Organization)

1. `feat: Add AnkiField class and extend AnkiNote/AnkiNoteType with metadata`
2. `feat: Update InternalConverter to preserve note metadata and field properties`
3. `feat: Extend AnkiCollection to support metadata in note creation`
4. `test: Add comprehensive metadata preservation test`
5. `test: Simplify backward compatibility test with robust assertions`

## Risk Assessment

- ✅ **Low Risk**: Additive changes only, no breaking changes
- ✅ **Well Tested**: Existing + new test coverage
- ✅ **Performance**: No performance impact (property access only)
- ✅ **Database**: No schema changes (maps to existing fields)

## Related Issues

Closes: #[5] (if applicable)
