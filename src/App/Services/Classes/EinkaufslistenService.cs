using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FoodDatabase.App.Models;
using FoodDatabase.App.Services.Dtos;
using FoodDatabase.App.Services.Interfaces;

namespace FoodDatabase.App.Services.Classes
{
    /// <summary>
    /// UC8: Service für Einkaufslistengeneration.
    /// Generiert eine flache Liste (ein Eintrag pro Lebensmittel) mit überwachten Lebensmitteln,
    /// deren Gesamtbestand den Mindestbestand erreicht/unterschreitet.
    /// Abgelaufene Packungen zählen nicht zum Bestand.
    /// </summary>
    public class EinkaufslistenService : IEinkaufslistenService
    {
        private readonly IRepository<ProduktInstanz> _repository;
        private readonly IRepository<LebensmittelKatalog> _katalogRepository;
        private readonly TimeProvider _timeProvider;

        /// <summary>
        /// Initialisiert eine neue Instanz des EinkaufslistenService.
        /// </summary>
        /// <param name="repository">Repository für ProduktInstanz-Persistierung.</param>
        /// <param name="katalogRepository">Repository für den Lebensmittel-Katalog.</param>
        /// <param name="timeProvider">Zeitquelle für „heute“.</param>
        public EinkaufslistenService(IRepository<ProduktInstanz> repository, IRepository<LebensmittelKatalog> katalogRepository, TimeProvider timeProvider)
        {
            _repository = repository;
            _katalogRepository = katalogRepository;
            _timeProvider = timeProvider;
        }

        /// <summary>
        /// Generiert eine Einkaufsliste aller Lebensmittel mit Mindestbestand > 0, deren Gesamtbestand (ohne Abgelaufenes)
        /// den Mindestbestand erreicht oder unterschreitet (<= Trigger).
        /// Ausgangspunkt ist der Katalog, damit auch komplett verbrauchte Lebensmittel erscheinen.
        /// </summary>
        /// <returns>
        /// Liste von EinkaufslistenEintragDto, eine pro betroffenem Lebensmittel,
        /// sortiert nach LebensmittelName. Leere Liste, wenn nichts nachzukaufen ist.
        /// </returns>
        public async Task<List<EinkaufslistenEintragDto>> GetEinkaufslisteAsync()
        {
            IEnumerable<LebensmittelKatalog> katalog = await _katalogRepository.GetAllAsync();
            if (katalog is null)
                return new List<EinkaufslistenEintragDto>();

            // Nacheinander abfragen: Beide Repositories teilen sich denselben DbContext.
            IEnumerable<ProduktInstanz> instanzen = await _repository.GetAllAsync() ?? Enumerable.Empty<ProduktInstanz>();
            DateTime heute = _timeProvider.GetLocalNow().Date;
            var gesamtmengen = instanzen
                .Where(x => !x.IstAbgelaufen(heute))
                .GroupBy(x => x.LebensmittelKatalogId)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Menge));

            return katalog
                .Where(l => l.MindestbestandMenge > 0)
                .Select(l => new { Lebensmittel = l, Gesamtmenge = gesamtmengen.GetValueOrDefault(l.Id) })
                .Where(x => x.Gesamtmenge <= x.Lebensmittel.MindestbestandMenge)
                .Select(x => new EinkaufslistenEintragDto
                {
                    LebensmittelKatalogId = x.Lebensmittel.Id,
                    LebensmittelName = x.Lebensmittel.Name,
                    AktuelleGesamtmenge = x.Gesamtmenge,
                    MindestbestandMenge = x.Lebensmittel.MindestbestandMenge,
                    Fehlmenge = x.Lebensmittel.MindestbestandMenge - x.Gesamtmenge,
                    Einheit = x.Lebensmittel.Einheit
                })
                .OrderBy(x => x.LebensmittelName)
                .ToList();
        }
    }
}
