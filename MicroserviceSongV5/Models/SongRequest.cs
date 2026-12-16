using System.ComponentModel.DataAnnotations;

namespace MicroserviceSongV5.Models;

/// <summary>
/// Payload accepted by the create and update song endpoints.
/// </summary>
/// <remarks>
/// A dedicated request contract keeps API input separate from the EF Core entity.
/// It also lets validation rules live next to the properties they protect.
/// </remarks>
public sealed class SongRequest
{
    /// <summary>Song title. Required, maximum 50 characters.</summary>
    [Required(ErrorMessage = "SongName is required.")]
    [StringLength(50, ErrorMessage = "SongName cannot exceed 50 characters.")]
    public string? SongName { get; init; }

    /// <summary>Path to the song file. Required, maximum 255 characters.</summary>
    [Required(ErrorMessage = "SongPath is required.")]
    [StringLength(255, ErrorMessage = "SongPath cannot exceed 255 characters.")]
    public string? SongPath { get; init; }

    /// <summary>Number of plays. Optional; when supplied it must be zero or greater.</summary>
    [Range(0, int.MaxValue, ErrorMessage = "Plays cannot be negative.")]
    public int? Plays { get; init; }
}
