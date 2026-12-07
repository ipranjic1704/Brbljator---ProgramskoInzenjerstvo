using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace Brbljator.Data;

// EnsureCreated stvara bazu samo ako ne postoji. Ako baza već postoji, ne dodaje
// tablice koje su u model došle kasnije (npr. Statistika, NizUcenja), pa aplikacija
// pada s "no such table" tek kad ih prvi put zatreba (na kraju kviza, na statistici).
// Ovdje se dodaju samo tablice koje nedostaju, a postojeći podaci ostaju.
public static partial class NadopunaBaze
{
    public static void Pripremi(BrbljatorDbContext db, ILogger logger)
    {
        // Nova baza: EnsureCreated stvori sve tablice i nema se što nadopunjavati
        if (db.Database.EnsureCreated())
            return;

        var postojece = db.Database
            .SqlQueryRaw<string>("SELECT name AS Value FROM sqlite_master WHERE type = 'table'")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var nedostaju = db.Model.GetEntityTypes()
            .Select(e => e.GetTableName())
            .OfType<string>()
            .Where(t => !postojece.Contains(t))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (nedostaju.Count == 0)
            return;

        // EF zna napisati CREATE skriptu za cijeli model; izvode se samo naredbe
        // (CREATE TABLE, CREATE INDEX, INSERT početnih podataka) za tablice koje nedostaju
        var naredbe = RazdvajanjeNaredbi().Split(db.Database.GenerateCreateScript())
            .Where(n => CiljnaTablica().Match(n) is { Success: true } m && nedostaju.Contains(m.Groups[1].Value));

        using var transakcija = db.Database.BeginTransaction();
        foreach (var naredba in naredbe)
            db.Database.ExecuteSqlRaw(naredba);
        transakcija.Commit();

        logger.LogWarning("Baza je bila starija od modela, dodane su tablice: {Tablice}", string.Join(", ", nedostaju));
    }

    // Naredbe u skripti završavaju s ";" na kraju retka
    [GeneratedRegex(@";\s*(?:\r?\n|$)")]
    private static partial Regex RazdvajanjeNaredbi();

    // Tablica na koju se naredba odnosi: CREATE TABLE "X", CREATE [UNIQUE] INDEX "..." ON "X", INSERT INTO "X"
    [GeneratedRegex(@"^\s*(?:CREATE TABLE|CREATE (?:UNIQUE )?INDEX ""[^""]+"" ON|INSERT INTO) ""([^""]+)""")]
    private static partial Regex CiljnaTablica();
}
