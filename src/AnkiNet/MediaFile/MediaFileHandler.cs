using System.Text.Json;

namespace AnkiNet.MediaFile;

internal sealed record MediaArchiveEntry(string ArchiveName, string SourceFilePath, string AnkiFileName);

internal static class MediaFileHandler
{
    /// <summary>
    /// Writes the Anki media mapping file and returns media archive entries to include in the package.
    /// </summary>
    /// <param name="mediaFilePath">File to write media to.</param>
    /// <param name="collection"><see cref="AnkiCollection"/> to read media from.</param>
    /// <returns>A <see cref="Task"/> returning media entries that should be embedded in the package zip.</returns>
    public static async Task<IReadOnlyList<MediaArchiveEntry>> WriteMediaFile(string mediaFilePath, AnkiCollection collection)
    {
        var mediaByName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var mediaFile in collection.MediaFiles)
        {
            if (!File.Exists(mediaFile.SourceFilePath))
            {
                throw new FileNotFoundException($"Could not find media file '{mediaFile.SourceFilePath}'");
            }

            var normalizedMediaFileName = mediaFile.AnkiFileName.Replace('\\', '/');

            if (normalizedMediaFileName.StartsWith('/') || normalizedMediaFileName.Contains("../", StringComparison.Ordinal))
            {
                throw new ArgumentException($"Invalid media file name '{mediaFile.AnkiFileName}'. Relative traversal or rooted names are not allowed.");
            }

            if (!mediaByName.TryAdd(normalizedMediaFileName, mediaFile.SourceFilePath))
            {
                throw new ArgumentException($"The media file name '{normalizedMediaFileName}' is duplicated. Use unique media file names.");
            }
        }

        var sortedMedia = mediaByName
            .OrderBy(media => media.Key, StringComparer.Ordinal)
            .ToArray();

        var mediaMap = new Dictionary<string, string>(sortedMedia.Length);
        var archiveEntries = new List<MediaArchiveEntry>(sortedMedia.Length);

        for (var index = 0; index < sortedMedia.Length; index++)
        {
            var archiveName = index.ToString();
            var ankiFileName = sortedMedia[index].Key;
            var sourceFilePath = sortedMedia[index].Value;

            mediaMap.Add(archiveName, ankiFileName);
            archiveEntries.Add(new MediaArchiveEntry(archiveName, sourceFilePath, ankiFileName));
        }

        await File.WriteAllTextAsync(mediaFilePath, JsonSerializer.Serialize(mediaMap));
        return archiveEntries;
    }
}