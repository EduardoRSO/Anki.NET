# Anki.NET

[![NuGet](https://img.shields.io/nuget/v/Anki.NET.svg)](https://www.nuget.org/packages/Anki.NET)
[![NuGet](https://img.shields.io/nuget/dt/Anki.NET.svg)](https://www.nuget.org/packages/Anki.NET)

Create and export Anki collections, decks, notes and cards from your C# applications.

## Current API at a Glance

- Create one or more note types (`AnkiNoteType`) and choose model type (`Standard` or `Cloze`).
- Add notes with `CreateNote()` (simple) or `CreateNoteWithMetadata()` (full metadata control).
- For standard models, card ordinals come from template ordinals.
- For cloze models, card ordinals come from cloze indices in content (`{{c1::...}}` => `CardOrdinal = 0`).

```csharp
var noteType = new AnkiNoteType(
    name: "Basic",
    cardTypes: new[] {
        new AnkiCardType(
            Name: "Card 1",
            Ordinal: 0,
            QuestionFormat: "{{Front}}",
            AnswerFormat: "{{Front}}<hr id=\"answer\">{{Back}}"
        )
    },
    fieldNames: new[] { "Front", "Back" }
);

var collection = new AnkiCollection();

var noteTypeId = collection.CreateNoteType(noteType);
var deckId = collection.CreateDeck("My Anki Deck");

collection.CreateNote(deckId, noteTypeId, "Hello", "Bonjour");

await AnkiFileWriter.WriteToFileAsync("MyCollection.apkg", collection);
```

## Acknowledgement

Anki.NET is a fork form the the archived [AnkiSharp](https://github.com/AnkiTools/AnkiSharp) project from [Clement-Jean](https://github.com/Clement-Jean). Thanks a lot for the hard work!

## Usage

### AnkiCollection

Start by creating an `AnkiCollection`. To add notes to the collection, you need a notes model (`AnkiNoteType`), you can pass in the constructor, like this.
A note can correspond to one or several cards, if their model has several card tempates ('AnkiCardType').

``` csharp
var cardTypes = new[]
{
    new AnkiCardType(
        "Forwards",
        0,
        "{{Front}}<br/>{{hint:Help}}",
        "{{Front}}<hr id=\"answer\">{{Back}}"
    ),
    new AnkiCardType(
        "Backwards",
        1,
        "{{Back}}<br/>{{hint:Help}}",
        "{{Back}}<hr id=\"answer\">{{Front}}"
    )
};

var noteType = new AnkiNoteType(
    "Basic (With hints)",
    cardTypes,
    new[] { "Front", "Back", "Help" }
);
        
var collection = new AnkiCollection();
var noteTypeId = collection.CreateNoteType(noteType);
```

### Model Types

The library supports both model types:

- `AnkiNoteTypeModelType.Standard` (default): cards are generated from `AnkiCardType` templates.
- `AnkiNoteTypeModelType.Cloze`: cards are generated from distinct cloze indexes found in note fields.

```csharp
var standardNoteType = new AnkiNoteType(
    name: "Basic",
    cardTypes: new[]
    {
        new AnkiCardType("Forward", 0, "{{Front}}", "{{Front}}<hr id=\"answer\">{{Back}}"),
        new AnkiCardType("Backward", 1, "{{Back}}", "{{Back}}<hr id=\"answer\">{{Front}}")
    },
    fieldNames: new[] { "Front", "Back" },
    modelType: AnkiNoteTypeModelType.Standard
);

var clozeNoteType = new AnkiNoteType(
    name: "Cloze",
    cardTypes: new[]
    {
        new AnkiCardType("Cloze", 0, "{{cloze:Text}}", "{{cloze:Text}}<br>{{Back Extra}}")
    },
    fieldNames: new[] { "Text", "Back Extra" },
    modelType: AnkiNoteTypeModelType.Cloze
);
```

### AnkiDeck

``` csharp
var collection = new AnkiCollection();

var deckId = collection.CreateDeck("French vocabulary");

bool deckExists = collection.TryGetDeckById(deckId, out var deck);
```

### AnkiNote

With the above `AnkiNoteType` (which has two card types), each added note will generate 2 different cards.

```csharp
collection.CreateNote(deckId, notetypeId, "Hello", "Bonjour", "");
collection.CreateNote(deckId, noteTypeId, "House", "Maison", "Starts with \"M\"");
```

#### Creating Cloze Notes

```csharp
var clozeTypeId = collection.CreateNoteType(clozeNoteType);
var deckId = collection.CreateDeck("Geography");

collection.CreateNote(
    deckId,
    clozeTypeId,
    "{{c1::Paris}} is in {{c2::France}} and {{c3::Europe}}",
    "Optional back-extra text"
);

// Generates 3 cards with CardOrdinal values: 0, 1, 2
```

#### Card Ordinal Semantics

- Use `AnkiCard.CardOrdinal` as the source of truth for persisted `cards.ord`.
- `NoteCardTypeOrdinal` is kept as a backward-compatible alias.
- Standard model: `CardOrdinal == template ordinal`.
- Cloze model: `CardOrdinal == cloze index - 1`.

#### Creating Notes with Metadata

You can now create notes with full control over metadata (Guid, tags, timestamps):

```csharp
collection.CreateNoteWithMetadata(
    deckId: deckId,
    noteTypeId: noteTypeId,
    fields: new[] { "Hello", "Bonjour" },
    guid: "custom-guid-123",
    tags: " vocabulary french ",
    modifiedDateTime: DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
    updateSequenceNumber: 1
);
```

#### Optional Template Metadata

`AnkiCardType` can also carry optional metadata used by Anki model JSON:

```csharp
var cardType = new AnkiCardType(
    Name: "Forward",
    Ordinal: 0,
    QuestionFormat: "{{Front}}",
    AnswerFormat: "{{Back}}",
    DeckOverrideId: null,
    BrowserQuestionFormat: "",
    BrowserAnswerFormat: "",
    BrowserFont: "Arial",
    BrowserSize: 12
);
```

#### Custom Field Properties

Define field formatting and behavior properties:

```csharp
var fields = new[]
{
    new AnkiField("Front", 0) 
    { 
        Font = "Verdana", 
        FontSize = 16,
        IsSticky = true,
        Description = "The question to ask"
    },
    new AnkiField("Back", 1) 
    { 
        Font = "Georgia", 
        FontSize = 14,
        IsRightToLeft = false
    }
};

var noteType = new AnkiNoteType(
    name: "Custom Basic",
    cardTypes: cardTypes,
    fields: fields,
    css: "..."
);
```

### Set CSS

``` csharp
var noteType = new AnkiNoteType(
    name: "Basic",
    cardTypes: cardTypes,
    fieldNames: names,
    css: @".card{
        color: red;
    }",
);
```

### Add Media Files to `.apkg`

Register media files on the collection before export. Use the same file name in your card HTML/CSS (for example in `<img src="logo.png" />` or CSS `background-image: url("watermark.png")`).

```csharp
var collection = new AnkiCollection();

collection.AddMediaFile(@"C:\assets\logo.png");
collection.AddMediaFile(@"C:\assets\company-watermark.png", "watermark.png");

await AnkiFileWriter.WriteToFileAsync("MyCollection.apkg", collection);
```

Notes:

- Missing media files cause export to fail.
- Media names inside the package must be unique (case-insensitive).
- File names are referenced exactly as used in your note/card content.

### Read `AnkiCollection` from `.apkg` file

``` csharp
AnkiCollection collection = await AnkiFileReader.ReadFromFileAsync("collection.apkg");
```

Quick media access after reading:

```csharp
AnkiCollection collection = await AnkiFileReader.ReadFromFileAsync("collection.apkg");

foreach (var media in collection.EmbeddedMediaFiles)
{
    Console.WriteLine($"{media.Name} ({media.Content.Length} bytes)");
}
```

### Write `AnkiCollection` to `.apkg` file

```csharp
var collection = new AnkiCollection();
await AnkiFileWriter.WriteToFileAsync("MyCollection.apkg", collection);
```

## Resources

- [Database Structure](https://github.com/ankidroid/Anki-Android/wiki/Database-Structure)
- [Anki Scripting](https://www.juliensobczak.com/write/2016/12/26/anki-scripting.html)
