using FluentAssertions;

namespace AnkiNet.Tests.Integration;

public class AnkiFileReaderTests
{
    private readonly string _path = "db_files/Japanese.apkg";

    public AnkiFileReaderTests()
    {
    }

    [Fact]
    public async Task WhenRead_ThenNoExceptionIsThrown()
    {
        var collection = await AnkiFileReader.ReadFromFileAsync(_path);

        // Verify decks exist with correct structure
        collection.Decks.Should().HaveCount(6);
        collection.Decks[0].Name.Should().Be("Default");
        collection.Decks[1].Name.Should().Be("Japanese::YouTube::1. Premiers mots en kanji");

        // Verify note types exist and have basic structure
        collection.NoteTypes.Should().HaveCount(3);
        collection.NoteTypes[0].Name.Should().Be("Basic");
        collection.NoteTypes[0].FieldNames.Should().Equal("Front", "Back");
        collection.NoteTypes[0].CardTypes.Should().HaveCount(1);
        collection.NoteTypes[0].CardTypes[0].Name.Should().Be("Card 1");

        collection.NoteTypes[1].Name.Should().BeOneOf("Basic-6d0e1", "Basic-64627");
        collection.NoteTypes[1].CardTypes.Should().HaveCount(1);
        collection.NoteTypes[1].CardTypes[0].Name.Should().Be("Forward");

        collection.NoteTypes[2].Name.Should().BeOneOf("Basic-6d0e1", "Basic-64627");
        collection.NoteTypes[2].CardTypes.Should().HaveCount(1);
        collection.NoteTypes[2].CardTypes[0].Name.Should().Be("Forward");

        // Verify Japanese deck has cards with correct content
        var japaneseYoutubeDeck = collection.Decks[1];
        japaneseYoutubeDeck.Cards.Should().NotBeEmpty();
        japaneseYoutubeDeck.Cards[0].Note.Fields[0].Should().Be("人【ひと】");
        japaneseYoutubeDeck.Cards[0].Note.Fields[1].Should().Be("person; someone; somebody");
        japaneseYoutubeDeck.Cards[1].Note.Fields[0].Should().Be("男【おとこ】");
        japaneseYoutubeDeck.Cards[1].Note.Fields[1].Should().Be("man; male");

        // Verify CSS and HTML templates exist and have expected structure
        var normalizeWhitespace = (string s) => string.Join("\n", 
            s.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None)
                .Select(line => line.TrimEnd())).Trim();
        
        // Find the Basic note type specifically
        var basicNoteType = collection.NoteTypes.First(nt => nt.Name == "Basic");
        basicNoteType.Css.Should().NotBeNullOrEmpty("CSS should be defined");
        normalizeWhitespace(basicNoteType.Css).Should().Contain("font-family: arial", 
            "CSS should contain font-family");
        normalizeWhitespace(basicNoteType.Css).Should().Contain("font-size: 20px", 
            "CSS should contain font-size");
        
        // Verify card templates contain expected HTML structure
        var cardTemplate = basicNoteType.CardTypes[0];
        normalizeWhitespace(cardTemplate.QuestionFormat).Should().Contain("{{Front}}", 
            "QuestionFormat should reference Front field");
        normalizeWhitespace(cardTemplate.AnswerFormat).Should().Contain("{{FrontSide}}", 
            "AnswerFormat should reference FrontSide");
        normalizeWhitespace(cardTemplate.AnswerFormat).Should().Contain("<hr", 
            "AnswerFormat should contain separator HTML");
    }

    [Fact]
    public async Task ReadCollection21_NoError()
    {
        var collection = await AnkiFileReader.ReadFromFileAsync("db_files/collection21.apkg");

        collection.Decks.Should().HaveCount(3);
        collection.Decks.First().Id.Should().Be(1);
        collection.Decks.First().Cards.Should().BeEmpty();

        collection.Decks[1].Id.Should().Be(1691848838057L);
        collection.Decks[1].Cards.Should().HaveCount(16);
        var card = collection.Decks[1].Cards.First();

        card.Note.Fields.Should().Equal("Bunga", "Flower");
    }

    [Fact]
    public async Task ReadCollection21b_NotImplementedException()
    {
        var action = async () => _ = await AnkiFileReader.ReadFromFileAsync("db_files/collection21b.apkg");
        await action.Should().ThrowExactlyAsync<NotImplementedException>();

        /*
         * If no exception is thrown, a deck with single card like below will be read in collection21 database file.
         * 
        var collection = await AnkiFileReader.ReadFromFileAsync("db_files/collection21b.apkg");

        collection.Id.Should().Be(1);

        collection.Decks.Should().HaveCount(1);
        collection.Decks.First().Id.Should().Be(1);
        collection.Decks.First().Cards.Should().HaveCount(1);

        var card = collection.Decks.Single().Cards.Single();
        card.Note.Fields.Should().Equal("Please update to the latest Anki version, then import the .colpkg/.apkg file again.", "");
        */
    }

    [Fact]
    public async Task WhenReadApkgWithEmbeddedImage_ThenMediaIsAvailableWithBytes()
    {
        var collection = new AnkiCollection();
        var noteType = new AnkiNoteType(
            "Basic",
            new[] { new AnkiCardType("Card 1", 0, "{{Front}}", "{{Back}}") },
            new[] { "Front", "Back" });

        var noteTypeId = collection.CreateNoteType(noteType);
        var deckId = collection.CreateDeck("Media Reader Test");
        collection.CreateNote(deckId, noteTypeId, "<img src=\"logo.png\"/>", "answer");

        var tempImagePath = Path.Combine(Path.GetTempPath(), $"anki-net-reader-{Guid.NewGuid():N}.png");
        var expectedContent = new byte[] { 137, 80, 78, 71, 1, 2, 3, 4 };
        await File.WriteAllBytesAsync(tempImagePath, expectedContent);

        try
        {
            collection.AddMediaFile(tempImagePath, "logo.png");

            using var stream = new MemoryStream();
            await AnkiFileWriter.WriteToStreamAsync(stream, collection);

            var readCollection = await AnkiFileReader.ReadFromStreamAsync(stream);

            readCollection.EmbeddedMediaFiles.Should().ContainSingle();
            readCollection.EmbeddedMediaFiles[0].Name.Should().Be("logo.png");
            readCollection.EmbeddedMediaFiles[0].Content.Should().Equal(expectedContent);
        }
        finally
        {
            if (File.Exists(tempImagePath))
            {
                File.Delete(tempImagePath);
            }
        }
    }
}