using FoodDatabase.App.Data;
using FoodDatabase.App.Models;
using FoodDatabase.App.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace FoodDatabase.App.Services.Classes
{
    /// <summary>
    /// Service für Lagerverwaltung (UC9).
    /// Verwaltet dynamische Lagerorte mit Validierung, Normalisierung und Auto-Complete.
    /// </summary>
    public class LagerortService : ILagerortService
    {
        private readonly FoodDatabaseContext _context;

        /// <summary>Initialisiert eine neue Instanz des LagerortService.</summary>
        /// <param name="context">Der EF Core DbContext für Datenbankzugriff.</param>
        public LagerortService(FoodDatabaseContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Ruft alle nicht archivierten Lagerorte ab.
        /// </summary>
        public async Task<IEnumerable<Lagerort>> GetAlleLagerorte()
        {
            return await _context.Lagerorte
                .Where(l => !l.IsArchived)
                .OrderBy(l => l.Name)
                .ToListAsync();
        }

        /// <summary>
        /// Sucht Lagerorte per Teilstring-Suche (Contains, Case-Insensitive inkl. Umlaute).
        /// Wird für Auto-Complete-Funktionalität verwendet.
        /// </summary>
        public async Task<IEnumerable<Lagerort>> GetLagerorteMitAutoComplete(string prefix)
        {
            if (string.IsNullOrWhiteSpace(prefix))
            {
                return await GetAlleLagerorte();
            }

            // SQLite lower() ist ASCII-only (Ö bliebe Ö), daher Filter im Speicher.
            string lowerPrefix = prefix.ToLowerInvariant();
            List<Lagerort> lagerorte = (await GetAlleLagerorte()).ToList();

            return lagerorte
                .Where(l => l.Name.ToLowerInvariant().Contains(lowerPrefix))
                .ToList();
        }

        /// <summary>
        /// Validiert einen Lagerortnamen (nur Buchstaben A-Z, a-z sowie Ä, Ö, Ü, ä, ö, ü und ß).
        /// </summary>
        public void ValidateLagerort(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentNullException(nameof(name), "Lagerortname darf nicht null oder leer sein.");
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Lagerortname darf nicht nur Whitespace sein.", nameof(name));
            }

            // Nur Buchstaben erlaubt (A-Z, a-z, Ä, Ö, Ü, ä, ö, ü, ß)
            if (!Regex.IsMatch(name, @"^[A-Za-zÄÖÜäöüß]+$"))
            {
                throw new ArgumentException("Nur Buchstaben inkl. Umlaute und ß erlaubt.", nameof(name));
            }
        }

        /// <summary>
        /// Normalisiert einen Lagerortnamen (Single-Word mit intelligenter Case-Behandlung).
        /// Erkenne Lower-to-Upper Übergänge: "lagerA" → "LagerA", "LAGER" → "Lager", "LagerB" → "LagerB".
        /// Nur für Single-Word-Input. Multi-Word wird nicht unterstützt (Validierung blockiert Leerzeichen).
        /// </summary>
        public string NormalisiereLagerort(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            // Zähle Lower-to-Upper Übergänge und Großbuchstaben
            int lowerToUpperTransitions = 0;
            int upperCaseCount = 0;

            for (int i = 1; i < input.Length; i++)
            {
                if (char.IsUpper(input[i]))
                {
                    upperCaseCount++;
                }

                if (char.IsLower(input[i - 1]) && char.IsUpper(input[i]))
                {
                    lowerToUpperTransitions++;
                }
            }

            // Wenn Input mit Großbuchstabe startet
            if (char.IsUpper(input[0]))
            {
                upperCaseCount++;
            }

            // Intelligente Regel: Behalte Pattern nur bei genau 1 Übergang und 1-2 Großbuchstaben
            if (lowerToUpperTransitions == 1 && upperCaseCount <= 2)
            {
                // Behalte Pattern: Erkenne Lower-to-Upper Übergänge
                System.Text.StringBuilder result = new();
                result.Append(char.ToUpper(input[0]));

                for (int i = 1; i < input.Length; i++)
                {
                    if (char.IsLower(input[i - 1]) && char.IsUpper(input[i]))
                    {
                        result.Append(char.ToUpper(input[i]));
                    }
                    else
                    {
                        result.Append(char.ToLower(input[i]));
                    }
                }

                return result.ToString();
            }

            // Sonst: Simple Capitalize (First Upper, Rest Lower)
            return char.ToUpper(input[0]) + input.Substring(1).ToLower();
        }

        /// <summary>
        /// Erstellt einen neuen Lagerort oder gibt den existierenden zurück (GetOrCreate-Pattern).
        /// Normalisiert den Namen vor Verarbeitung. Verhindert Duplikate durch DB UNIQUE Index.
        /// </summary>
        public async Task<Lagerort> GetOrCreateAsync(string name)
        {
            // Validierung zuerst
            ValidateLagerort(name);

            // Normalisierung
            string normalizedName = NormalisiereLagerort(name);

            // Prüfe ob bereits vorhanden (Case-Sensitive wegen DB-Index)
            var existing = await _context.Lagerorte
                .FirstOrDefaultAsync(l => l.Name == normalizedName);

            if (existing is not null)
            {
                return existing;
            }

            // Neu anlegen
            Lagerort newLagerort = new()
            {
                Name = normalizedName,
                CreatedAt = DateTime.UtcNow,
                IsArchived = false
            };

            _context.Lagerorte.Add(newLagerort);
            await _context.SaveChangesAsync();

            return newLagerort;
        }

        /// <inheritdoc />
        public async Task RenameAsync(int id, string neuerName)
        {
            ValidateLagerort(neuerName);
            string normalizedName = NormalisiereLagerort(neuerName);

            Lagerort lagerort = await FindeLagerortAsync(id);

            // Auch archivierte Lagerorte belegen ihren Namen (UNIQUE Index).
            if (await _context.Lagerorte.AnyAsync(l => l.Id != id && l.Name == normalizedName))
            {
                throw new ArgumentException($"Lagerort „{normalizedName}“ existiert bereits.", nameof(neuerName));
            }

            // Erst nach allen Prüfungen ändern: Der DbContext lebt pro Circuit, eine verworfene
            // Änderung würde sonst mit dem nächsten SaveChanges doch gespeichert.
            lagerort.Name = normalizedName;
            await _context.SaveChangesAsync();
        }

        /// <inheritdoc />
        public async Task<int> GetAnzahlPackungenAsync(int id)
        {
            return await _context.ProduktInstanzen.CountAsync(p => p.LagerortId == id);
        }

        /// <inheritdoc />
        public async Task DeleteAsync(int id, int? zielLagerortId)
        {
            Lagerort lagerort = await FindeLagerortAsync(id);

            Lagerort? ziel = null;
            if (zielLagerortId is not null)
            {
                if (zielLagerortId == id)
                {
                    throw new ArgumentException("Der neue Lagerort muss ein anderer sein.", nameof(zielLagerortId));
                }

                ziel = await SucheInDatenbankAsync(zielLagerortId.Value);
                if (ziel is null || ziel.IsArchived)
                {
                    throw new ArgumentException("Der neue Lagerort existiert nicht oder ist archiviert.", nameof(zielLagerortId));
                }
            }

            List<ProduktInstanz> packungen = await _context.ProduktInstanzen
                .Where(p => p.LagerortId == id)
                .ToListAsync();

            LoeseVeraltetePackungen(id, packungen);

            if (packungen.Count > 0)
            {
                if (ziel is null)
                {
                    throw new ArgumentException("Im Lagerort liegen noch Packungen. Bitte einen neuen Lagerort wählen.", nameof(zielLagerortId));
                }

                foreach (ProduktInstanz packung in packungen)
                {
                    packung.LagerortId = ziel.Id;
                    packung.Lagerort = ziel;

                    // Eine geladene Packung kann schon das Ziel zeigen, in der DB aber noch hier liegen. Mit dem
                    // DB-Stand als Originalwert schreibt EF das UPDATE, und zwar vor dem DELETE des Lagerorts.
                    PropertyEntry<ProduktInstanz, int> lagerortDerPackung = _context.Entry(packung).Property(p => p.LagerortId);
                    lagerortDerPackung.OriginalValue = id;
                    lagerortDerPackung.IsModified = true;
                }
            }

            _context.Lagerorte.Remove(lagerort);
            await _context.SaveChangesAsync();
        }

        // Der DbContext lebt pro Circuit: Geladene Packungen, die laut DB nicht mehr in diesem Lagerort liegen,
        // würden das Löschen sonst blockieren.
        private void LoeseVeraltetePackungen(int lagerortId, List<ProduktInstanz> aktuelle)
        {
            var veraltete = _context.ChangeTracker.Entries<ProduktInstanz>()
                .Where(e => e.Entity.LagerortId == lagerortId && !aktuelle.Contains(e.Entity))
                .ToList();

            foreach (EntityEntry<ProduktInstanz> eintrag in veraltete)
            {
                eintrag.State = EntityState.Detached;
            }
        }

        private async Task<Lagerort> FindeLagerortAsync(int id)
        {
            return await SucheInDatenbankAsync(id)
                ?? throw new KeyNotFoundException($"Lagerort mit ID {id} nicht gefunden.");
        }

        // Nicht FindAsync: Das liefert geladene Entities ohne Abfrage, auch wenn ein anderer Circuit sie gelöscht hat.
        private async Task<Lagerort?> SucheInDatenbankAsync(int id)
        {
            return await _context.Lagerorte.FirstOrDefaultAsync(l => l.Id == id);
        }
    }
}
