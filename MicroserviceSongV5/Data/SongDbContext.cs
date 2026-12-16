using MicroserviceSongV5.Models;
using Microsoft.EntityFrameworkCore;

namespace MicroserviceSongV5.Data;

/// <summary>
/// EF Core context for the existing PoliMusic song catalog.
/// </summary>
/// <remarks>
/// The database and table are created and maintained outside this application.
/// No migrations, <c>EnsureCreated</c>, or <c>EnsureDeleted</c> calls are used.
/// </remarks>
public sealed class SongDbContext(DbContextOptions<SongDbContext> options) : DbContext(options)
{
    /// <summary>Songs stored in <c>dbo.TBL_SONG</c>.</summary>
    public DbSet<Song> Songs => Set<Song>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Song>(entity =>
        {
            // Map the entity to the pre-existing table instead of a migration-generated one.
            entity.ToTable("TBL_SONG");

            entity.HasKey(song => song.IdSong)
                .HasName("PK_TBL_SONG");

            // SQL Server owns the identity value; EF reads it back after INSERT.
            entity.Property(song => song.IdSong)
                .HasColumnName("ID_SONG")
                .UseIdentityColumn(seed: 1, increment: 1);

            // The existing columns are varchar, not nvarchar, so disable Unicode mapping.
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

            entity.Property(song => song.Plays)
                .HasColumnName("PLAYS")
                .IsRequired(false);
        });
    }
}
