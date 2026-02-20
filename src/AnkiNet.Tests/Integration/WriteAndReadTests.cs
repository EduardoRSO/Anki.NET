using FluentAssertions;

namespace AnkiNet.Tests.Integration;

public class WriteAndReadTests
{
    [Fact]
    public async Task WhenWriteThenRead_ThenCollectionsAreIdentical()
    {
        var expectedCollection = CreateCollection();

        using var stream = new MemoryStream();
        await AnkiFileWriter.WriteToStreamAsync(stream, expectedCollection);

        var actualCollection = await AnkiFileReader.ReadFromStreamAsync(stream);

        actualCollection.Should().BeEquivalentTo(expectedCollection);
    }

    [Fact]
    public async Task WhenWriteThenRead_WithMetadata_ThenMetadataIsPreserved()
    {
        var collection = CreateCollectionWithMetadata();

        using var stream = new MemoryStream();
        await AnkiFileWriter.WriteToStreamAsync(stream, collection);

        var actualCollection = await AnkiFileReader.ReadFromStreamAsync(stream);

        // Verify note metadata is preserved
        var actualNote = actualCollection.Decks[1].Cards[0].Note;
        actualNote.Guid.Should().Be("custom-guid-1");
        actualNote.Tags.Should().Be(" tag1 tag2 ");
        actualNote.ModifiedDateTime.Should().Be(1609459200000); // 2021-01-01 00:00:00 UTC
        actualNote.UpdateSequenceNumber.Should().Be(123);
        actualNote.SortField.Should().Be("Question content");

        // Verify field properties are preserved
        var actualNoteType = actualCollection.NoteTypes[0];
        actualNoteType.Fields[0].Name.Should().Be("Question");
        actualNoteType.Fields[0].Font.Should().Be("Verdana");
        actualNoteType.Fields[0].FontSize.Should().Be(16);
        actualNoteType.Fields[0].IsRightToLeft.Should().BeFalse();
        actualNoteType.Fields[0].IsSticky.Should().BeTrue();
        actualNoteType.Fields[0].Description.Should().Be("The question to ask");

        actualNoteType.Fields[1].Name.Should().Be("Answer");
        actualNoteType.Fields[1].Font.Should().Be("Arial");
        actualNoteType.Fields[1].FontSize.Should().Be(18);
        actualNoteType.Fields[1].IsRightToLeft.Should().BeFalse();
        actualNoteType.Fields[1].IsSticky.Should().BeFalse();
        actualNoteType.Fields[1].Description.Should().Be("The answer");
    }

    [Fact]
    public async Task WhenWriteThenRead_ClozeModel_PreservesModelType_AndCardOrdinals()
    {
        var collection = CreateClozeCollection();

        using var stream = new MemoryStream();
        await AnkiFileWriter.WriteToStreamAsync(stream, collection);

        var actualCollection = await AnkiFileReader.ReadFromStreamAsync(stream);

        var noteType = actualCollection.NoteTypes.Single();
        noteType.ModelType.Should().Be(AnkiNoteTypeModelType.Cloze);

        var deck = actualCollection.Decks.Single(d => d.Name == "Cloze Test");
        deck.Cards.Select(card => card.CardOrdinal).Should().Equal(0, 1, 2);
    }

    [Fact]
    public async Task WhenWriteThenRead_StandardModel_PreservesRequiredFieldRules()
    {
        var collection = CreateRuleBasedStandardCollection();

        using var stream = new MemoryStream();
        await AnkiFileWriter.WriteToStreamAsync(stream, collection);

        var actualCollection = await AnkiFileReader.ReadFromStreamAsync(stream);

        var noteType = actualCollection.NoteTypes.Single();
        noteType.RequiredFieldRules.Should().HaveCount(2);
        noteType.RequiredFieldRules.Should().Contain(r => r.CardOrdinal == 0 && r.Condition == AnkiRequiredFieldCondition.Any && r.FieldOrdinals.SequenceEqual(new[] { 0 }));
        noteType.RequiredFieldRules.Should().Contain(r => r.CardOrdinal == 1 && r.Condition == AnkiRequiredFieldCondition.All && r.FieldOrdinals.SequenceEqual(new[] { 1, 2 }));
    }

    [Fact]
    public async Task WhenWriteThenRead_WithMediaFiles_ThenReaderStillLoadsCollection()
    {
        var collection = CreateCollection();
        var tempMediaPath = Path.Combine(Path.GetTempPath(), $"anki-net-roundtrip-media-{Guid.NewGuid():N}.png");
        var expectedMediaBytes = new byte[] { 1, 2, 3 };

        await File.WriteAllBytesAsync(tempMediaPath, expectedMediaBytes);

        try
        {
            collection.AddMediaFile(tempMediaPath, "roundtrip.png");

            using var stream = new MemoryStream();
            await AnkiFileWriter.WriteToStreamAsync(stream, collection);

            var actualCollection = await AnkiFileReader.ReadFromStreamAsync(stream);

            actualCollection.Should().BeEquivalentTo(collection, options => options.Excluding(c => c.EmbeddedMediaFiles));
            actualCollection.EmbeddedMediaFiles.Should().ContainSingle();
            actualCollection.EmbeddedMediaFiles[0].Name.Should().Be("roundtrip.png");
            actualCollection.EmbeddedMediaFiles[0].Content.Should().Equal(expectedMediaBytes);
        }
        finally
        {
            if (File.Exists(tempMediaPath))
            {
                File.Delete(tempMediaPath);
            }
        }
    }

    private static AnkiCollection CreateCollection()
    {
        var cardTypes = new[]
            {
                new AnkiCardType
                (
                    "Forward",
                    0,
                    "{{Front}}<br/>{{hint:Help}}",
                    "{{Front}}<hr id=\"answer\">{{Back}}"
                ),
                new AnkiCardType
                (
                    "Backward",
                    1,
                    "{{Back}}<br/>{{hint:Help}}",
                    "{{Back}}<hr id=\"answer\">{{Front}}"
                )
            };

        var css = @".card {
    font-family: arial;
    font-size: 20px;
    text-align: center;
    color: red;
    background-color: blue;
}";
        var newNoteType = new AnkiNoteType(
            "Basic (With hints)", cardTypes, new[] { "Front", "Back", "Help" }, css
         );

        // Create with a custom note type
        var collection = new AnkiCollection();
        var noteTypeId = collection.CreateNoteType(newNoteType);

        //
        // 1. Create everything through the AnkiCollection
        //
        var deckId = collection.CreateDeck("C# Test");
        collection.CreateNote(deckId, noteTypeId, "Bonjour", "Hello", "B... H...");
        collection.CreateNote(deckId, noteTypeId, "Salut", "Hi", "S... Hi...");

        return collection;
    }

    private static AnkiCollection CreateCollectionWithMetadata()
    {
        // Create fields with custom properties
        var fields = new[]
        {
            new AnkiField("Question", 0, "Verdana", 16, isRightToLeft: false, isSticky: true, "The question to ask"),
            new AnkiField("Answer", 1, "Arial", 18, isRightToLeft: false, isSticky: false, "The answer")
        };

        var cardTypes = new[]
        {
            new AnkiCardType("Card", 0, "{{Question}}", "{{Answer}}")
        };

        var css = @".card { font-family: arial; }";
        var noteType = new AnkiNoteType("Custom Type", cardTypes, fields, css);

        var collection = new AnkiCollection();
        var noteTypeId = collection.CreateNoteType(noteType);

        var deckId = collection.CreateDeck("Metadata Test");

        // Create a note with full metadata
        collection.CreateNoteWithMetadata(
            deckId: deckId,
            noteTypeId: noteTypeId,
            fields: new[] { "Question content", "Answer content" },
            guid: "custom-guid-1",
            tags: " tag1 tag2 ",
            modifiedDateTime: 1609459200000, // 2021-01-01 00:00:00 UTC
            updateSequenceNumber: 123
        );

        return collection;
    }

    private static AnkiCollection CreateClozeCollection()
    {
        var cardTypes = new[]
        {
            new AnkiCardType("Cloze", 0, "{{cloze:Text}}", "{{cloze:Text}}<br>{{Back Extra}}")
        };

        var fields = new[]
        {
            new AnkiField("Text", 0),
            new AnkiField("Back Extra", 1)
        };

        var noteType = new AnkiNoteType(
            "Cloze",
            cardTypes,
            fields,
            modelType: AnkiNoteTypeModelType.Cloze
        );

        var collection = new AnkiCollection();
        var noteTypeId = collection.CreateNoteType(noteType);
        var deckId = collection.CreateDeck("Cloze Test");

        collection.CreateNote(
            deckId,
            noteTypeId,
            "{{c1::Paris}} is in {{c2::France}} and {{c3::Europe}}",
            "Extra info"
        );

        return collection;
    }

    private static AnkiCollection CreateRuleBasedStandardCollection()
    {
        var cardTypes = new[]
        {
            new AnkiCardType("Card A", 0, "{{Front}}", "{{Back}}"),
            new AnkiCardType("Card B", 1, "{{Hint}}", "{{Hint}}")
        };

        var rules = new[]
        {
            new AnkiRequiredFieldRule(0, AnkiRequiredFieldCondition.Any, new[] { 0 }),
            new AnkiRequiredFieldRule(1, AnkiRequiredFieldCondition.All, new[] { 1, 2 })
        };

        var noteType = new AnkiNoteType(
            "Rule-Based",
            cardTypes,
            new[] { "Front", "Back", "Hint" },
            modelType: AnkiNoteTypeModelType.Standard,
            requiredFieldRules: rules
        );

        var collection = new AnkiCollection();
        var noteTypeId = collection.CreateNoteType(noteType);
        var deckId = collection.CreateDeck("Rule Test");

        collection.CreateNote(deckId, noteTypeId, "front", "back", "hint");

        return collection;
    }
}