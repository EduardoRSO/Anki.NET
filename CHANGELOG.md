# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- **APKG Media Embedding**: Export media files inside generated `.apkg` archives
  - `AnkiCollection.AddMediaFile(sourceFilePath, ankiFileName?)` to register media assets
  - Writer now packages registered files and generates Anki `media` manifest automatically
  - Export fails fast for missing media files and duplicate media names

- **APKG Media Reading**: Read embedded media files from `.apkg` archives
  - `AnkiCollection.EmbeddedMediaFiles` exposes media name and binary content after `AnkiFileReader.ReadFromFileAsync(...)`
  - Reader now parses `media` manifest entries and loads associated archive files

- **Note Metadata Properties**: Expose previously hardcoded note metadata through public API
  - `AnkiNote.Guid`: Global unique identifier for notes (12-char alphanumeric string)
  - `AnkiNote.Tags`: Space-separated tags for note organization (e.g., " tag1 tag2 ")
  - `AnkiNote.CreatedDateTime`: Unix timestamp (ms) of note creation
  - `AnkiNote.ModifiedDateTime`: Unix timestamp (ms) of last modification
  - `AnkiNote.UpdateSequenceNumber`: Sync tracking sequence number (-1 for new notes)
  - `AnkiNote.SortField`: The field value used for sorting/searching
  - `AnkiNote.FieldChecksum`: SHA1 hash for deduplication

- **Field Properties**: Expose field formatting and behavior properties through new `AnkiField` class
  - `AnkiField.Name`: Field name
  - `AnkiField.Ordinal`: Field position (0-indexed)
  - `AnkiField.Font`: Font family (e.g., "Arial")
  - `AnkiField.FontSize`: Font size in points
  - `AnkiField.IsRightToLeft`: Whether field uses RTL script
  - `AnkiField.IsSticky`: Whether field retains last value when adding new notes
  - `AnkiField.Description`: Optional field description/notes

- **Enhanced Note Type API**:
  - `AnkiNoteType.Fields`: Array of `AnkiField` definitions with full property information
  - New constructor overload: `AnkiNoteType(string name, AnkiCardType[] cardTypes, AnkiField[] fields, string? css)`
  - Automatic field definition population from field names for backward compatibility

- **Metadata-Aware Note Creation**:
  - `AnkiCollection.CreateNoteWithMetadata()`: Create notes with full control over metadata
  - Supports setting custom Guid, Tags, and timestamps
  - Preserves user-provided values (no auto-generation)

### Changed

- `AnkiNoteType` constructor now accepts `AnkiField[]` for custom field properties
- `InternalConverter` now preserves Guid and timestamp metadata instead of auto-generating
- Field properties are populated from database JSON during collection reading

### Fixed

- Field properties are now properly read from database and available in public API
- Note metadata (Guid, tags, timestamps) is now round-trip safe during write/read cycles

## Fixed Issues

- Users can now customize and preserve note metadata within collections
- Field formatting properties are no longer hardcoded to defaults
- Sync tracking metadata is properly exposed for integration scenarios
