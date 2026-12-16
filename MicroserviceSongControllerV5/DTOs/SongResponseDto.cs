namespace MicroserviceSongControllerV5.DTOs;

/// <summary>
/// Representation of a song returned by the API.
/// </summary>
public sealed class SongResponseDto
{
    /// <summary>SQL Server identity value (ID_SONG).</summary>
    public int IdSong { get; init; }

    /// <summary>Song title (SONG_NAME).</summary>
    public string SongName { get; init; } = string.Empty;

    /// <summary>Path to the song file (SONG_PATH).</summary>
    public string SongPath { get; init; } = string.Empty;

    /// <summary>Number of plays (PLAYS); may be null.</summary>
    public int? Plays { get; init; }
}
