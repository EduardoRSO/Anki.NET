namespace AnkiNet;

/// <summary>
/// Represents an embedded media file in an Anki package.
/// </summary>
public sealed class AnkiMediaFile
{
    /// <summary>
    /// Creates a media file with its file name and binary content.
    /// </summary>
    /// <param name="name">Media file name referenced by cards/templates.</param>
    /// <param name="content">Media file binary content.</param>
    public AnkiMediaFile(string name, byte[] content)
    {
        Name = name;
        Content = content;
    }

    /// <summary>
    /// Media file name referenced in card content (for example logo.png).
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Binary content of the media file.
    /// </summary>
    public byte[] Content { get; }
}
