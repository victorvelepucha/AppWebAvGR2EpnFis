using System.ComponentModel.DataAnnotations;
using MicroserviceSongV5.Data;
using MicroserviceSongV5.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace MicroserviceSongV5.Endpoints;

/// <summary>
/// Maps the CRUD endpoints for the song catalog.
/// </summary>
public static class SongEndpoints
{
    /// <summary>
    /// Registers all <c>/api/songs</c> endpoints.
    /// </summary>
    public static IEndpointRouteBuilder MapSongEndpoints(this IEndpointRouteBuilder app)
    {
        var songs = app.MapGroup("/api/songs")
            .WithTags("Songs")
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        songs.MapGet("", GetAllSongsAsync)
            .WithName("GetAllSongs")
            .WithSummary("Get all songs")
            .WithDescription("Returns every song stored in TBL_SONG, ordered by ID_SONG.")
            .Produces<IReadOnlyList<Song>>(StatusCodes.Status200OK);

        songs.MapGet("/{id:int}", GetSongByIdAsync)
            .WithName("GetSongById")
            .WithSummary("Get a song by ID")
            .WithDescription("Returns the song with the specified ID_SONG, or 404 when it does not exist.")
            .Produces<Song>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        songs.MapPost("", CreateSongAsync)
            .WithName("CreateSong")
            .WithSummary("Create a song")
            .WithDescription("Creates a song. ID_SONG is generated automatically by SQL Server (IDENTITY).")
            .Accepts<SongRequest>("application/json")
            .Produces<Song>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        songs.MapPut("/{id:int}", UpdateSongAsync)
            .WithName("UpdateSong")
            .WithSummary("Update a song")
            .WithDescription("Updates an existing song, or returns 404 when ID_SONG does not exist.")
            .Accepts<SongRequest>("application/json")
            .Produces<Song>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        songs.MapDelete("/{id:int}", DeleteSongAsync)
            .WithName("DeleteSong")
            .WithSummary("Delete a song")
            .WithDescription("Deletes an existing song, or returns 404 when ID_SONG does not exist.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Ok<IReadOnlyList<Song>>> GetAllSongsAsync(
        SongDbContext dbContext,
        CancellationToken cancellationToken)
    {
        // Read-only query: AsNoTracking avoids unnecessary change-tracking overhead.
        var songs = await dbContext.Songs
            .AsNoTracking()
            .OrderBy(song => song.IdSong)
            .ToListAsync(cancellationToken);

        return TypedResults.Ok<IReadOnlyList<Song>>(songs);
    }

    private static async Task<Results<Ok<Song>, ProblemHttpResult>> GetSongByIdAsync(
        int id,
        SongDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var song = await dbContext.Songs
            .AsNoTracking()
            .FirstOrDefaultAsync(song => song.IdSong == id, cancellationToken);

        return song is null
            ? SongNotFound(id)
            : TypedResults.Ok(song);
    }

    private static async Task<Results<Created<Song>, ValidationProblem>> CreateSongAsync(
        SongRequest request,
        SongDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var validationErrors = Validate(request);
        if (validationErrors is not null)
        {
            return TypedResults.ValidationProblem(validationErrors);
        }

        var song = new Song
        {
            // The request was validated, so these values are guaranteed to be non-null.
            SongName = request.SongName!,
            SongPath = request.SongPath!,
            Plays = request.Plays
        };

        dbContext.Songs.Add(song);
        await dbContext.SaveChangesAsync(cancellationToken);

        // The identity value is populated by EF after the INSERT completes.
        return TypedResults.Created($"/api/songs/{song.IdSong}", song);
    }

    private static async Task<Results<Ok<Song>, ValidationProblem, ProblemHttpResult>> UpdateSongAsync(
        int id,
        SongRequest request,
        SongDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var validationErrors = Validate(request);
        if (validationErrors is not null)
        {
            return TypedResults.ValidationProblem(validationErrors);
        }

        var song = await dbContext.Songs
            .FirstOrDefaultAsync(song => song.IdSong == id, cancellationToken);

        if (song is null)
        {
            return SongNotFound(id);
        }

        song.SongName = request.SongName!;
        song.SongPath = request.SongPath!;
        song.Plays = request.Plays;

        await dbContext.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(song);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteSongAsync(
        int id,
        SongDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var song = await dbContext.Songs.FindAsync([id], cancellationToken);

        if (song is null)
        {
            return SongNotFound(id);
        }

        dbContext.Songs.Remove(song);
        await dbContext.SaveChangesAsync(cancellationToken);

        return TypedResults.NoContent();
    }

    /// <summary>
    /// Runs Data Annotation validation and returns errors keyed by property name,
    /// or <see langword="null"/> when the request is valid.
    /// </summary>
    private static Dictionary<string, string[]>? Validate(SongRequest request)
    {
        var validationResults = new List<ValidationResult>();

        if (Validator.TryValidateObject(
                request,
                new ValidationContext(request),
                validationResults,
                validateAllProperties: true))
        {
            return null;
        }

        return validationResults
            .SelectMany(
                result => result.MemberNames.DefaultIfEmpty(string.Empty),
                (result, memberName) => new
                {
                    MemberName = memberName,
                    Message = result.ErrorMessage ?? "The value is invalid."
                })
            .GroupBy(error => error.MemberName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.Message).ToArray());
    }

    /// <summary>
    /// Builds a consistent, non-sensitive 404 response.
    /// </summary>
    private static ProblemHttpResult SongNotFound(int id) =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Song not found",
            detail: $"No song with ID {id} was found.");
}
