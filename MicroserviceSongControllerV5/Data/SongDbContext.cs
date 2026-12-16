using MicroserviceSongControllerV5.Models;
using Microsoft.EntityFrameworkCore;

namespace MicroserviceSongControllerV5.Data;

/// <summary>
/// EF Core context for the existing PoliMusic song catalog.
/// </summary>
/// <remarks>
/// The database and table already exist and are maintained outside this service.
/// No migrations, <c>EnsureCreated</c>, or <c>EnsureDeleted</c> calls are used.
/// </remarks>
public sealed class SongDbContext(DbContextOptions<SongDbContext> options) : DbContext(options)
{
    /// <summary>Rows stored in <c>dbo.TBL_SONG</c>.</summary>
    public DbSet<Song> Songs => Set<Song>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Explicit Fluent API mapping keeps the existing SQL Server schema untouched.
        modelBuilder.Entity<Song>(entity =>
        {
            entity.ToTable("TBL_SONG");

            entity.HasKey(song => song.IdSong)
                .HasName("PK_TBL_SONG");

            // ID_SONG is an IDENTITY(1,1) column; SQL Server generates its value.
            entity.Property(song => song.IdSong)
                .HasColumnName("ID_SONG")
                .UseIdentityColumn(seed: 1, increment: 1);

            // IsUnicode(false) maps string to varchar instead of EF Core's default nvarchar.
            entity.Property(song => song.SongName)
                .HasColumnName("SONG_NAME")
                .HasMaxLength(50)
                .IsUnicode(false)
                .IsRequired();

            entity.Property(song => song.SongPath)
                .HasColumnName("SONG_PATH")
                .HasMaxLength(255)
                .IsUnicode(false)
                .IsRequired();

            // PLAYS is nullable and has no server-side default.
            entity.Property(song => song.Plays)
                .HasColumnName("PLAYS")
                .IsRequired(false);
        });
    }
}
