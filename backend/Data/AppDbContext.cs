using Microsoft.EntityFrameworkCore;
using ScorePrediction.API.Models;

namespace ScorePrediction.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<HocSinh> HocSinh => Set<HocSinh>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<HocSinh>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                  .UseIdentityColumn();

            entity.Property(e => e.MaHocSinh)
                  .HasMaxLength(10)
                  .IsRequired();

            entity.Property(e => e.HoTen)
                  .HasMaxLength(100)
                  .IsRequired();

            entity.Property(e => e.MonHoc)
                  .HasMaxLength(50)
                  .IsRequired();

            entity.Property(e => e.DiemHK1)
                  .HasColumnType("float");

            entity.Property(e => e.DiemCuoiNam)
                  .HasColumnType("float");

            entity.Property(e => e.DiemDuBao)
                  .HasColumnType("float");

            // --- Indexes per PRD ---
            entity.HasIndex(e => e.MaHocSinh)
                  .HasDatabaseName("IX_HocSinh_MaHocSinh");

            entity.HasIndex(e => e.NamHoc)
                  .HasDatabaseName("IX_HocSinh_NamHoc");

            entity.HasIndex(e => e.MonHoc)
                  .HasDatabaseName("IX_HocSinh_MonHoc");
        });
    }
}
