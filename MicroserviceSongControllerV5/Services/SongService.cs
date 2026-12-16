using MicroserviceSongControllerV5.Data;
using MicroserviceSongControllerV5.DTOs;
using MicroserviceSongControllerV5.Interfaces;
using MicroserviceSongControllerV5.Models;
using Microsoft.EntityFrameworkCore;

namespace MicroserviceSongControllerV5.Services;

/// <summary>
/// Encapsulates song business logic and EF Core data access.
/// </summary>
public sealed class SongService : ISongService
{
    private readonly SongDbContext _dbContext;

    /// <summary>Initializes a new service using the scoped database context.</summary>
    /// <param name="dbContext">EF Core context for the song catalog.</param>
    public SongService(SongDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SongResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        // Read-only query: AsNoTracking avoids change-tracker overhead and the
        // projection limits SQL to the columns exposed by the response DTO.
        var songs = await _dbContext.Songs
            .AsNoTracking()
            .OrderBy(song => song.IdSong)
            .Select(song => new SongResponseDto
            {
                IdSong = song.IdSong,
                SongName = song.SongName,
                SongPath = song.SongPath,
                Plays = song.Plays
            })
            .ToListAsync(cancellationToken);

        return songs;
    }

    /// <inheritdoc />
    public async Task<SongResponseDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        // Read-only lookup by primary key; returns null when no row matches.
        return await _dbContext.Songs
            .AsNoTracking()
            .Where(song => song.IdSong == id)
            .Select(song => new SongResponseDto
            {
                IdSong = song.IdSong,
                SongName = song.SongName,
                SongPath = song.SongPath,
                Plays = song.Plays
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<SongResponseDto> CreateAsync(SongCreateDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var song = new Song
        {
            // Non-null values are guaranteed by request validation before the action executes.
            SongName = dto.SongName!,
            SongPath = dto.SongPath!,
            Plays = dto.Plays
        };

        _dbContext.Songs.Add(song);

        // SaveChangesAsync awaits the INSERT; EF populates song.IdSong from SQL Server's IDENTITY output.
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToResponseDto(song);
    }

    /// <inheritdoc />
    public async Task<bool> UpdateAsync(int id, SongUpdateDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        // Tracked lookup because the loaded entity is modified and persisted below.
        var song = await _dbContext.Songs
            .FirstOrDefaultAsync(song => song.IdSong == id, cancellationToken);

        if (song is null)
        {
            return false;
        }

        song.SongName = dto.SongName!;
        song.SongPath = dto.SongPath!;
        song.Plays = dto.Plays;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var song = await _dbContext.Songs.FindAsync([id], cancellationToken);

        if (song is null)
        {
            return false;
        }

        _dbContext.Songs.Remove(song);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>Maps the persistence entity to the public response contract.</summary>
    private static SongResponseDto MapToResponseDto(Song song) => new()
    {
        IdSong = song.IdSong,
        SongName = song.SongName,
        SongPath = song.SongPath,
        Plays = song.Plays
    };
}
