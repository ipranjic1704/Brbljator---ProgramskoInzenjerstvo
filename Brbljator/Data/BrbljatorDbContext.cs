using Brbljator.Models;
using Microsoft.EntityFrameworkCore;

namespace Brbljator.Data;

public class BrbljatorDbContext(DbContextOptions<BrbljatorDbContext> options) : DbContext(options)
{
    public DbSet<Korisnik> Korisnici => Set<Korisnik>();
    public DbSet<Jezik> Jezici => Set<Jezik>();
    public DbSet<Fraza> Fraze => Set<Fraza>();
    public DbSet<Kviz> Kvizovi => Set<Kviz>();
    public DbSet<KvizFraza> KvizFraze => Set<KvizFraza>();
    public DbSet<Statistika> Statistike => Set<Statistika>();
    public DbSet<NizUcenja> NizoviUcenja => Set<NizUcenja>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Nazivi tablica kao u Jiri (inače bi EF koristio imena DbSet-ova: Korisnici, Jezici, Fraze)
        modelBuilder.Entity<Korisnik>().ToTable("Korisnik");
        modelBuilder.Entity<Jezik>().ToTable("Jezik");
        modelBuilder.Entity<Fraza>().ToTable("Fraza");

        // Korisničko ime i e-mail moraju biti jedinstveni
        modelBuilder.Entity<Korisnik>().HasIndex(k => k.KorisnickoIme).IsUnique();
        modelBuilder.Entity<Korisnik>().HasIndex(k => k.Email).IsUnique();
        modelBuilder.Entity<Jezik>().HasIndex(j => j.Kod).IsUnique();

        // SCRUM-57: Fraza.UserID -> Korisnik.IDUser (brisanjem korisnika brišu se i njegove fraze)
        modelBuilder.Entity<Fraza>()
            .HasOne(f => f.Korisnik)
            .WithMany(k => k.Fraze)
            .HasForeignKey(f => f.UserID)
            .OnDelete(DeleteBehavior.Cascade);

        // SCRUM-57: Fraza.JezikID -> Jezik.JezikID (jezik se ne može obrisati dok ima fraza)
        modelBuilder.Entity<Fraza>()
            .HasOne(f => f.Jezik)
            .WithMany(j => j.Fraze)
            .HasForeignKey(f => f.JezikID)
            .OnDelete(DeleteBehavior.Restrict);

        // Tablice za kviz
        modelBuilder.Entity<Kviz>().ToTable("Kviz");
        modelBuilder.Entity<KvizFraza>().ToTable("KvizFraza");

        // Tip se u bazi sprema kao tekst (npr. "Abcd"), ne kao broj
        modelBuilder.Entity<Kviz>().Property(k => k.Tip).HasConversion<string>();

        modelBuilder.Entity<Kviz>()
            .HasOne(k => k.Korisnik)
            .WithMany()
            .HasForeignKey(k => k.UserID)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Kviz>()
            .HasOne(k => k.Jezik)
            .WithMany()
            .HasForeignKey(k => k.JezikID)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<KvizFraza>().HasKey(kf => new { kf.KvizID, kf.FrazaID });

        modelBuilder.Entity<KvizFraza>()
            .HasOne(kf => kf.Kviz)
            .WithMany(k => k.Pitanja)
            .HasForeignKey(kf => kf.KvizID)
            .OnDelete(DeleteBehavior.Cascade);

        // Cascade je potreban za brisanje korisnika (briše i njegove fraze)
        modelBuilder.Entity<KvizFraza>()
            .HasOne(kf => kf.Fraza)
            .WithMany()
            .HasForeignKey(kf => kf.FrazaID)
            .OnDelete(DeleteBehavior.Cascade);

        // SCRUM-30: tablica Statistika
        modelBuilder.Entity<Statistika>().ToTable("Statistika");
        modelBuilder.Entity<Statistika>().HasKey(s => new { s.UserID, s.JezikID });

        modelBuilder.Entity<Statistika>()
            .HasOne(s => s.Korisnik)
            .WithMany()
            .HasForeignKey(s => s.UserID)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Statistika>()
            .HasOne(s => s.Jezik)
            .WithMany()
            .HasForeignKey(s => s.JezikID)
            .OnDelete(DeleteBehavior.Restrict);

        // Niz uzastopnih dana učenja – jedan redak po korisniku
        modelBuilder.Entity<NizUcenja>().ToTable("NizUcenja");
        modelBuilder.Entity<NizUcenja>().HasKey(n => n.UserID);

        modelBuilder.Entity<NizUcenja>()
            .HasOne(n => n.Korisnik)
            .WithMany()
            .HasForeignKey(n => n.UserID)
            .OnDelete(DeleteBehavior.Cascade);

        // SCRUM-58: početni jezici
        modelBuilder.Entity<Jezik>().HasData(
            new Jezik { JezikID = 1, Naziv = "Engleski", Kod = "en" },
            new Jezik { JezikID = 2, Naziv = "Njemački", Kod = "de" },
            new Jezik { JezikID = 3, Naziv = "Talijanski", Kod = "it" },
            new Jezik { JezikID = 4, Naziv = "Španjolski", Kod = "es" },
            new Jezik { JezikID = 5, Naziv = "Francuski", Kod = "fr" });
    }
}
