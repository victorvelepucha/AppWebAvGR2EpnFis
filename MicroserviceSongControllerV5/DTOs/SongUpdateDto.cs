using System.ComponentModel.DataAnnotations;

namespace MicroserviceSongControllerV5.DTOs;

/// <summary>
/// Payload accepted when updating a song with PUT (full replacement).
/// </summary>
/// <remarks>
/// The identifier comes from the route only; ID_SONG is never accepted from the client
/// as a modifiable or creatable value.
/// </remarks>
public sealed class SongUpdateDto
{
    /// <summary>Song title. Required; maximum 50 characters.</summary>
    [Required(ErrorMessage = "SongName is required.")]
    [StringLength(50, ErrorMessage = "SongName cannot exceed 50 characters.")]
    public string? SongName { get; init; }

    /// <summary>Path to the song file. Required; maximum 255 characters.</summary>
    [Required(ErrorMessage = "SongPath is required.")]
    [StringLength(255, ErrorMessage = "SongPath cannot exceed 255 characters.")]
    public string? SongPath { get; init; }

    /// <summary>Number of plays. Optional; when supplied it must be zero or greater.</summary>
    [Range(0, int.MaxValue, ErrorMessage = "Plays cannot be negative.")]
    public int? Plays { get; init; }
}
