using System.IO.Compression;
using System.Text.Json;
using FluentAssertions;

namespace AnkiNet.Tests.Integration;

public class AnkiFileWriterTests
{
    private readonly string _folder = "db_files";
    private readonly string _fileName = "Output.apkg";

    [Fact]
    public async Task WhenWrite_ThenNoExceptionIsThrown()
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

        //
        // 2. Write to file
        //
        await AnkiFileWriter.WriteToFileAsync(_folder, _fileName, collection);
    }

    [Fact]
    public async Task WhenWriteWithMedia_ThenMediaIsEmbeddedInArchive()
    {
        var collection = CreateMinimalCollection();
        var tempMediaPath = Path.Combine(Path.GetTempPath(), $"anki-net-logo-{Guid.NewGuid():N}.png");
        var expectedBytes = new byte[] { 1, 2, 3, 4, 5 };

        await File.WriteAllBytesAsync(tempMediaPath, expectedBytes);

        try
        {
            collection.AddMediaFile(tempMediaPath, "logo.png");

            using var stream = new MemoryStream();
            await AnkiFileWriter.WriteToStreamAsync(stream, collection);

            stream.Position = 0;
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, true);

            archive.GetEntry("collection.anki21").Should().NotBeNull();
            archive.GetEntry("media").Should().NotBeNull();
            archive.GetEntry("0").Should().NotBeNull();

            string mediaManifest;
            using (var mediaStream = archive.GetEntry("media")!.Open())
            using (var reader = new StreamReader(mediaStream))
            {
                mediaManifest = await reader.ReadToEndAsync();
            }

            using var mediaJson = JsonDocument.Parse(mediaManifest);
            mediaJson.RootElement.GetProperty("0").GetString().Should().Be("logo.png");

            byte[] archivedBytes;
            using (var mediaEntryStream = archive.GetEntry("0")!.Open())
            using (var output = new MemoryStream())
            {
                await mediaEntryStream.CopyToAsync(output);
                archivedBytes = output.ToArray();
            }

            archivedBytes.Should().Equal(expectedBytes);
        }
        finally
        {
            if (File.Exists(tempMediaPath))
            {
                File.Delete(tempMediaPath);
            }
        }
    }

    [Fact]
    public async Task WhenWriteWithMissingMediaFile_ThenThrowsFileNotFoundException()
    {
        var collection = CreateMinimalCollection();
        var missingFilePath = Path.Combine(Path.GetTempPath(), $"anki-net-missing-{Guid.NewGuid():N}.png");
        collection.AddMediaFile(missingFilePath, "missing.png");

        var stream = new MemoryStream();
        Func<Task> act = () => AnkiFileWriter.WriteToStreamAsync(stream, collection);

        await act.Should().ThrowAsync<FileNotFoundException>();
    }

    [Fact]
    public async Task WhenWriteWithDuplicateMediaFileNames_ThenThrowsArgumentException()
    {
        var collection = CreateMinimalCollection();
        var tempMediaPath1 = Path.Combine(Path.GetTempPath(), $"anki-net-logo-a-{Guid.NewGuid():N}.png");
        var tempMediaPath2 = Path.Combine(Path.GetTempPath(), $"anki-net-logo-b-{Guid.NewGuid():N}.png");

        await File.WriteAllBytesAsync(tempMediaPath1, new byte[] { 1 });
        await File.WriteAllBytesAsync(tempMediaPath2, new byte[] { 2 });

        try
        {
            collection.AddMediaFile(tempMediaPath1, "logo.png");
            collection.AddMediaFile(tempMediaPath2, "logo.png");

            var stream = new MemoryStream();
            Func<Task> act = () => AnkiFileWriter.WriteToStreamAsync(stream, collection);

            await act.Should().ThrowAsync<ArgumentException>()
                .WithMessage("*duplicated*");
        }
        finally
        {
            if (File.Exists(tempMediaPath1))
            {
                File.Delete(tempMediaPath1);
            }

            if (File.Exists(tempMediaPath2))
            {
                File.Delete(tempMediaPath2);
            }
        }
    }

    private static AnkiCollection CreateMinimalCollection()
    {
        var cardTypes = new[]
        {
            new AnkiCardType("Forward", 0, "{{Front}}", "{{Back}}")
        };

        var noteType = new AnkiNoteType("Basic", cardTypes, new[] { "Front", "Back" });
        var collection = new AnkiCollection();

        var noteTypeId = collection.CreateNoteType(noteType);
        var deckId = collection.CreateDeck("Media test");
        collection.CreateNote(deckId, noteTypeId, "What is this? <img src=\"logo.png\" />", "A logo");

        return collection;
    }
}