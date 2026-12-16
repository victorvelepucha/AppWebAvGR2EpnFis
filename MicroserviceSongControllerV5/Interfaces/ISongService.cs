using MicroserviceSongControllerV5.DTOs;

namespace MicroserviceSongControllerV5.Interfaces;

/// <summary>
/// Application service contract for song catalog operations.
/// </summary>
public interface ISongService
{
    /// <summary>Retrieves every song ordered by identifier.</summary>
    /// <param name="cancellationToken">Token used to cancel the database operation.</param>
    /// <returns>All songs as response DTOs.</returns>
    Task<IReadOnlyList<SongResponseDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Retrieves a song by its primary key.</summary>
    /// <param name="id">The ID_SONG value.</param>
    /// <param name="cancellationToken">Token used to cancel the database operation.</param>
    /// <returns>The song, or <see langword="null"/> when it does not exist.</returns>
    Task<SongResponseDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Creates a new song and lets SQL Server generate ID_SONG.</summary>
    /// <param name="dto">Validated song data.</param>
    /// <param name="cancellationToken">Token used to cancel the database operation.</param>
    /// <returns>The created song including its generated identifier.</returns>
    Task<SongResponseDto> CreateAsync(SongCreateDto dto, CancellationToken cancellationToken = default);

    /// <summary>Updates an existing song.</summary>
    /// <param name="id">The ID_SONG value.</param>
    /// <param name="dto">Validated replacement data.</param>
    /// <param name="cancellationToken">Token used to cancel the database operation.</param>
    /// <returns><see langword="true"/> when the song existed and was updated; otherwise <see langword="false"/>.</returns>
    Task<bool> UpdateAsync(int id, SongUpdateDto dto, CancellationToken cancellationToken = default);

    /// <summary>Deletes an existing song.</summary>
    /// <param name="id">The ID_SONG value.</param>
    /// <param name="cancellationToken">Token used to cancel the database operation.</param>
    /// <returns><see langword="true"/> when the song existed and was deleted; otherwise <see langword="false"/>.</returns>
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
