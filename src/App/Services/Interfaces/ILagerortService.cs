using FoodDatabase.App.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FoodDatabase.App.Services.Interfaces
{
    /// <summary>
    /// Service-Interface für Lagerverwaltung (UC9).
    /// Verwaltet dynamische Lagerorte mit Validierung, Normalisierung und Auto-Complete.
    /// </summary>
    public interface ILagerortService
    {
        /// <summary>
        /// Ruft alle nicht archivierten Lagerorte ab.
        /// </summary>
        /// <returns>Enumerable aller aktiven Lagerorte.</returns>
        Task<IEnumerable<Lagerort>> GetAlleLagerorte();

        /// <summary>
        /// Sucht Lagerorte per Teilstring-Suche (Contains, Case-Insensitive inkl. Umlaute).
        /// Wird für Auto-Complete-Funktionalität verwendet.
        /// </summary>
        /// <param name="prefix">Suchprefix (z.B. "lag" findet "Lager", "LagerA").</param>
        /// <returns>Lagerorte, die dem Prefix entsprechen.</returns>
        Task<IEnumerable<Lagerort>> GetLagerorteMitAutoComplete(string prefix);

        /// <summary>
        /// Validiert einen Lagerortnamen (nur Buchstaben A-Z, a-z sowie Ä, Ö, Ü, ä, ö, ü und ß).
        /// </summary>
        /// <param name="name">Der zu validierende Name.</param>
        /// <exception cref="ArgumentNullException">Wenn Name null oder leer ist.</exception>
        /// <exception cref="ArgumentException">Wenn Name ungültige Zeichen enthält (nicht nur Buchstaben).</exception>
        void ValidateLagerort(string name);

        /// <summary>
        /// Normalisiert einen Lagerortnamen (Single-Word → Capitalize: "lagerA" → "LagerA", "LAGER" → "Lager").
        /// </summary>
        /// <param name="input">Der zu normalisierende Input.</param>
        /// <returns>Der normalisierte Name: erster Buchstabe groß; genau ein Lower→Upper-Übergang
        /// (höchstens zwei Großbuchstaben) bleibt erhalten, sonst Rest klein.</returns>
        string NormalisiereLagerort(string input);

        /// <summary>
        /// Erstellt einen neuen Lagerort oder gibt den existierenden zurück (GetOrCreate-Pattern).
        /// Normalisiert den Namen vor Verarbeitung. Verhindert Duplikate durch DB UNIQUE Index.
        /// </summary>
        /// <param name="name">Der Name des Lagerorts (wird normalisiert).</param>
        /// <returns>Der neu erstellte oder bestehende Lagerort.</returns>
        /// <exception cref="ArgumentException">Wenn der Name ungültig ist (nicht nur Buchstaben).</exception>
        Task<Lagerort> GetOrCreateAsync(string name);

        /// <summary>
        /// Benennt einen Lagerort um. Validierung und Normalisierung wie bei <see cref="GetOrCreateAsync"/>.
        /// </summary>
        /// <param name="id">ID des Lagerorts.</param>
        /// <param name="neuerName">Neuer Name (wird normalisiert); der unveränderte Name ist erlaubt.</param>
        /// <exception cref="ArgumentException">Wenn der Name ungültig oder bereits vergeben ist (auch von einem archivierten Lagerort).</exception>
        /// <exception cref="KeyNotFoundException">Wenn kein Lagerort mit dieser ID existiert.</exception>
        Task RenameAsync(int id, string neuerName);

        /// <summary>
        /// Zählt alle Packungen an einem Lagerort, auch abgelaufene.
        /// </summary>
        /// <param name="id">ID des Lagerorts.</param>
        Task<int> GetAnzahlPackungenAsync(int id);

        /// <summary>
        /// Löscht einen Lagerort endgültig. Liegen Packungen darin, ziehen sie vorher an den Ziel-Lagerort um.
        /// Umzug und Löschen werden in einem Schritt gespeichert.
        /// </summary>
        /// <param name="id">ID des zu löschenden Lagerorts.</param>
        /// <param name="zielLagerortId">Neuer Lagerort der Packungen; bei leerem Lagerort nicht nötig.</param>
        /// <exception cref="ArgumentException">Wenn der Lagerort belegt ist und das Ziel fehlt, oder das Ziel
        /// gleich der Quelle, unbekannt oder archiviert ist.</exception>
        /// <exception cref="KeyNotFoundException">Wenn kein Lagerort mit dieser ID existiert.</exception>
        Task DeleteAsync(int id, int? zielLagerortId);
    }
}
