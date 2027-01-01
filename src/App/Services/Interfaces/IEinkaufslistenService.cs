using FoodDatabase.App.Services.Dtos;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FoodDatabase.App.Services.Interfaces
{
    /// <summary>
    /// UC8: Service für Einkaufslistengeneration basierend auf Mindestbestand.
    /// Generiert eine flache Liste mit einem Eintrag pro Lebensmittel.
    /// Trigger: Gesamtmenge <= MindestbestandMenge (on-demand berechnet, nicht persistiert).
    /// </summary>
    public interface IEinkaufslistenService
    {
        /// <summary>
        /// Generiert eine Einkaufsliste für Lebensmittel mit Mindestbestand > 0, deren Gesamtbestand
        /// den Mindestbestand erreicht oder unterschreitet (<=).
        /// Aggregiert die nicht abgelaufenen ProduktInstanzen pro Lebensmittel; ohne solche ist der Bestand 0.
        /// </summary>
        /// <returns>
        /// Liste von EinkaufslistenEintragDto, eine pro unterschrittenem Lebensmittel,
        /// sortiert nach LebensmittelName. Leere Liste, wenn nichts nachzukaufen ist.
        /// </returns>
        Task<List<EinkaufslistenEintragDto>> GetEinkaufslisteAsync();
    }
}
