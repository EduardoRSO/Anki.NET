using System.IO.Compression;
using System.Text.Json;
using AnkiNet.CollectionFile.Database;
using AnkiNet.CollectionFile.Mapper;
using ZstdSharp;

namespace AnkiNet.CollectionFile;

internal sealed class CollectionFileHandler
{
    private readonly InternalConverter _converter;
    private readonly DatabaseMapper _dbMapper;
    private readonly DatabaseReader _dbReader;

    public CollectionFileHandler()
    {
        _converter = new InternalConverter();
        _dbMapper = new DatabaseMapper();
        _dbReader = new DatabaseReader();
    }

    public async Task<AnkiCollection> ReadCollectionFile(Stream stream)
    {
        using var zipArchive = new ZipArchive(stream, ZipArchiveMode.Read, true);
        var dbFile = GetDbFile(zipArchive);
        var db = await _dbReader.ReadDbAsync(dbFile);
        var collection = _dbMapper.ConvertDbToModels(db);
        var ankiCollection = _converter.ConvertCollectionToAnkiCollection(collection);
        await ReadMediaFiles(zipArchive, ankiCollection);
        return ankiCollection;
    }

    private static string GetDbFile(ZipArchive zipArchive)
    {
        var entryNames = zipArchive.Entries.Select(e => e.Name);
        if (entryNames.Contains("collection.anki21b"))
        {
            throw new NotImplementedException("Anki.NET cannot yet open 2.1b files. Please export from Anki App using the 'Support older Anki versions' option.");
            var entry = zipArchive.GetEntry("collection.anki21b")!;

            var tempFileCompressed = Path.GetTempFileName();
            entry.ExtractToFile(tempFileCompressed, true);

            var tempFileDecompressed = "db_files/new.db"; // TODO Revert - Path.GetTempFileName();

            using var input = File.OpenRead(tempFileCompressed);
            using var output = File.OpenWrite(tempFileDecompressed);
            using var decompressionStream = new DecompressionStream(input);
            decompressionStream.CopyTo(output);

            File.Delete(tempFileCompressed);
            return tempFileDecompressed;
        }
        var databaseEntry = zipArchive.GetEntry("collection.anki21");
        if (databaseEntry == null)
        {
            databaseEntry = zipArchive.GetEntry("collection.anki2");
        }
        if (databaseEntry == null)
        {
            throw new InvalidOperationException("No collection SQLite file found in this Anki archive");
        }

        // Open DB file, as we cannot go from Stream to SqliteConnection
        var tempFile = Path.GetTempFileName();
        databaseEntry.ExtractToFile(tempFile, true);
        return tempFile;
    }

    private static async Task ReadMediaFiles(ZipArchive zipArchive, AnkiCollection collection)
    {
        var mediaEntry = zipArchive.GetEntry("media");
        if (mediaEntry == null)
        {
            return;
        }

        string mediaJson;
        using (var stream = mediaEntry.Open())
        using (var reader = new StreamReader(stream))
        {
            mediaJson = await reader.ReadToEndAsync();
        }

        if (string.IsNullOrWhiteSpace(mediaJson))
        {
            return;
        }

        var mediaMap = JsonSerializer.Deserialize<Dictionary<string, string>>(mediaJson);
        if (mediaMap == null)
        {
            return;
        }

        foreach (var mediaItem in mediaMap)
        {
            var archiveEntry = zipArchive.GetEntry(mediaItem.Key);
            if (archiveEntry == null)
            {
                continue;
            }

            using var entryStream = archiveEntry.Open();
            using var output = new MemoryStream();
            await entryStream.CopyToAsync(output);

            collection.AddEmbeddedMediaFile(mediaItem.Value, output.ToArray());
        }
    }

    public async Task<string> WriteCollectionFile(string dbFile, AnkiCollection collection)
    {
        var modelCollection = _converter.ConvertAnkiCollectionToCollection(collection);
        var dbExtract = _dbMapper.ConvertModelsToDb(modelCollection);
        await _dbReader.CreateAndPopulateDatabaseTables(dbFile, dbExtract);
        return dbFile;
    }
}