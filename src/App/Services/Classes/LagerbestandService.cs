using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FoodDatabase.App.Models;
using FoodDatabase.App.Services.Interfaces;

namespace FoodDatabase.App.Services.Classes
{
    /// <summary>
    /// Service für Verwaltung des Lagerbestands (UC2).
    /// Aggregiert ProduktInstanzen und bietet Funktionen zur Bestandsverwaltung
    /// und Mindestbestand-Checks.
    /// </summary>
    public class LagerbestandService : ILagerbestandService
    {
        private readonly IRepository<ProduktInstanz> _repository;
        private readonly IRepository<LebensmittelKatalog> _katalogRepository;
        private readonly TimeProvider _timeProvider;

        /// <summary>
        /// Initialisiert eine neue Instanz des LagerbestandService.
        /// </summary>
        /// <param name="repository">Repository für ProduktInstanz-Persistierung.</param>
        /// <param name="katalogRepository">Repository für den Lebensmittel-Katalog.</param>
        /// <param name="timeProvider">Zeitquelle für „heute“.</param>
        public LagerbestandService(IRepository<ProduktInstanz> repository, IRepository<LebensmittelKatalog> katalogRepository, TimeProvider timeProvider)
        {
            _repository = repository;
            _katalogRepository = katalogRepository;
            _timeProvider = timeProvider;
        }

        /// <summary>
        /// Berechnet die Gesamtmenge eines Lebensmittels über alle ProduktInstanzen hinweg.
        /// Summiert die Menge-Felder aller nicht abgelaufenen Packungen dieses Lebensmittels.
        /// </summary>
        /// <param name="lebensmittelKatalogId">ID des Lebensmittels aus dem Katalog.</param>
        /// <returns>Summe der brauchbaren Mengen für dieses Lebensmittel (0 wenn keine Instanzen existieren).</returns>
        public async Task<decimal> GetGesamtmengeAsync(int lebensmittelKatalogId)
        {
            IEnumerable<ProduktInstanz> allInstanzen = await _repository.GetAllAsync();
            if (allInstanzen is null)
                throw new NullReferenceException(nameof(allInstanzen));

            return SummiereBrauchbareMenge(allInstanzen, lebensmittelKatalogId);
        }

        private decimal SummiereBrauchbareMenge(IEnumerable<ProduktInstanz> instanzen, int lebensmittelKatalogId)
        {
            DateTime heute = _timeProvider.GetLocalNow().Date;

            return instanzen
                .Where(x => x.LebensmittelKatalogId == lebensmittelKatalogId && !x.IstAbgelaufen(heute))
                .Sum(x => x.Menge);
        }

        /// <summary>
        /// Prüft, ob der Mindestbestand für ein Lebensmittel unterschritten ist
        /// (Gesamtmenge aller nicht abgelaufenen Packungen &lt; Mindestbestand aus dem Katalog).
        /// </summary>
        /// <param name="lebensmittelKatalogId">ID des zu prüfenden Lebensmittels.</param>
        /// <returns>
        /// true, wenn die Gesamtmenge (ohne Packung: 0) unter dem Mindestbestand liegt.
        /// false sonst, auch bei Mindestbestand 0 („nicht überwacht“) oder unbekannter ID.
        /// </returns>
        public async Task<bool> CheckMindestbestandUnterschrittenAsync(int lebensmittelKatalogId)
        {
            LebensmittelKatalog lebensmittel = await _katalogRepository.GetByIdAsync(lebensmittelKatalogId);
            if (lebensmittel is null || lebensmittel.MindestbestandMenge <= 0)
                return false;

            IEnumerable<ProduktInstanz> allInstanzen = await _repository.GetAllAsync() ?? Enumerable.Empty<ProduktInstanz>();
            decimal gesamtmenge = SummiereBrauchbareMenge(allInstanzen, lebensmittelKatalogId);

            return gesamtmenge < lebensmittel.MindestbestandMenge;
        }

        /// <summary>
        /// Ruft alle ProduktInstanzen für einen bestimmten Lagerort ab.
        /// Nützlich zur Anzeige des Lagerbestands nach Lagerort sortiert.
        /// </summary>
        /// <param name="lagerortId">ID des Lagerorts (UC9). Muss größer als 0 sein.</param>
        /// <returns>Liste aller Instanzen an diesem Lagerort (kann leer sein).</returns>
        /// <exception cref="ArgumentException">Wenn lagerortId <= 0 ist.</exception>
        public async Task<List<ProduktInstanz>> GetBestaendePorLagerortAsync(int lagerortId)
        {
            if (lagerortId <= 0)
                throw new ArgumentException("LagerortId muss größer als 0 sein.", nameof(lagerortId));

            IEnumerable<ProduktInstanz> allInstanzen = await _repository.GetAllAsync();
            if (allInstanzen is null)
                return new List<ProduktInstanz>();

            // Filter: Alle Instanzen am gewünschten Lagerort
            return allInstanzen
                .Where(x => x.LagerortId == lagerortId)
                .ToList();
        }

        /// <summary>
        /// Fügt eine neue ProduktInstanz (Packung) zum Bestand hinzu.
        /// Erstellt eine neue Instanz mit allen erforderlichen Feldern.
        /// </summary>
        /// <param name="lebensmittelKatalogId">ID des Lebensmittels aus dem Katalog.</param>
        /// <param name="menge">Menge der neuen Packung (muss > 0 sein).</param>
        /// <param name="verfallsdatum">Verfallsdatum der Packung (darf nicht in Vergangenheit liegen).</param>
        /// <param name="lagerortId">ID des Lagerorts der Packung (UC9). Muss größer als 0 sein.</param>
        /// <returns>Die neu erstellte ProduktInstanz mit ID und Timestamps.</returns>
        /// <exception cref="ArgumentException">Wenn Menge <= 0, Verfallsdatum in der Vergangenheit oder lagerortId <= 0.</exception>
        public async Task<ProduktInstanz> AddToBestandAsync(int lebensmittelKatalogId, decimal menge, DateTime verfallsdatum, int lagerortId)
        {
            if (menge <= 0)
                throw new ArgumentException("Menge muss größer als 0 sein.", nameof(menge));

            if (verfallsdatum < DateTime.Today)
                throw new ArgumentException("Verfallsdatum darf nicht in der Vergangenheit liegen.", nameof(verfallsdatum));

            if (lagerortId <= 0)
                throw new ArgumentException("LagerortId muss größer als 0 sein.", nameof(lagerortId));

            ProduktInstanz newInstanz = new()
            {
                LebensmittelKatalogId = lebensmittelKatalogId,
                Menge = menge,
                Verfallsdatum = verfallsdatum,
                Einkaufsdatum = DateTime.Today,
                LagerortId = lagerortId,
                ErstelltAm = DateTime.UtcNow
            };

            return await _repository.AddAsync(newInstanz);
        }

        /// <summary>
        /// Aktualisiert die Menge einer bestehenden ProduktInstanz.
        /// </summary>
        /// <param name="id">ID der zu aktualisierenden ProduktInstanz. Muss > 0 sein.</param>
        /// <param name="newMenge">Neue Menge (muss > 0 sein).</param>
        /// <returns>Die aktualisierte ProduktInstanz.</returns>
        /// <exception cref="ArgumentException">Wenn newMenge <= 0.</exception>
        /// <exception cref="KeyNotFoundException">Wenn ProduktInstanz mit dieser ID nicht existiert.</exception>
        public async Task<ProduktInstanz> UpdateMengeAsync(int id, decimal newMenge)
        {
            if (newMenge <= 0)
                throw new ArgumentException("Menge muss größer als 0 sein.", nameof(newMenge));

            ProduktInstanz instanz = await _repository.GetByIdAsync(id);
            if (instanz is null)
                throw new KeyNotFoundException($"ProduktInstanz mit ID {id} nicht gefunden.");

            instanz.Menge = newMenge;
            return await _repository.UpdateAsync(instanz);
        }

        /// <summary>
        /// Entfernt eine ProduktInstanz aus dem Bestand (Löschung).
        /// </summary>
        /// <param name="id">ID der zu löschenden ProduktInstanz.</param>
        /// <exception cref="KeyNotFoundException">Wenn ProduktInstanz mit dieser ID nicht existiert.</exception>
        public async Task RemoveFromBestandAsync(int id)
        {
            ProduktInstanz instanz = await _repository.GetByIdAsync(id);
            if (instanz is null)
                throw new KeyNotFoundException($"ProduktInstanz mit ID {id} nicht gefunden.");

            await _repository.DeleteAsync(id);
        }

        /// <summary>
        /// Validiert, ob ausreichend Bestand für eine benötigte Menge vorhanden ist.
        /// Wird vor Verbrauch/Rezept-Zubereitung verwendet.
        /// </summary>
        /// <param name="id">ID der zu prüfenden ProduktInstanz.</param>
        /// <param name="requiredMenge">Benötigte Menge (z.B. für Rezept).</param>
        /// <returns>true, wenn Menge >= requiredMenge; false sonst.</returns>
        /// <exception cref="KeyNotFoundException">Wenn ProduktInstanz mit dieser ID nicht existiert.</exception>
        public async Task<bool> ValidateBestandAsync(int id, decimal requiredMenge)
        {
            ProduktInstanz instanz = await _repository.GetByIdAsync(id);
            if (instanz is null)
                throw new KeyNotFoundException($"ProduktInstanz mit ID {id} nicht gefunden.");

            return instanz.Menge >= requiredMenge;
        }
    }
}
