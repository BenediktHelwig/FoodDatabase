using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FoodDatabase.App.Models;

namespace FoodDatabase.App.Services.Interfaces
{
    /// <summary>
    /// Interface für Lagerbestand-Verwaltung (UC2).
    /// Aggregiert ProduktInstanzen für Bestandsverwaltung und Mindestbestand-Checks.
    /// </summary>
    public interface ILagerbestandService
    {
        /// <summary>Berechnet die Gesamtmenge eines Lebensmittels (Summe der nicht abgelaufenen Packungen).</summary>
        Task<decimal> GetGesamtmengeAsync(int lebensmittelKatalogId);

        /// <summary>Prüft, ob der Mindestbestand für ein Lebensmittel unterschritten ist (Gesamtmenge der nicht abgelaufenen Packungen < Mindestbestand des Lebensmittels; bei Mindestbestand 0 nie).</summary>
        Task<bool> CheckMindestbestandUnterschrittenAsync(int lebensmittelKatalogId);

        /// <summary>Ruft alle Instanzen für einen bestimmten Lagerort ab (UC9).</summary>
        Task<List<ProduktInstanz>> GetBestaendePorLagerortAsync(int lagerortId);

        /// <summary>Fügt eine neue ProduktInstanz zum Bestand hinzu (Einkauf einer neuen Packung).</summary>
        Task<ProduktInstanz> AddToBestandAsync(int lebensmittelKatalogId, decimal menge, DateTime verfallsdatum, int lagerortId);

        /// <summary>Aktualisiert die Menge einer bestehenden ProduktInstanz (z.B. nach teilweisem Verbrauch).</summary>
        Task<ProduktInstanz> UpdateMengeAsync(int id, decimal newMenge);

        /// <summary>Entfernt eine ProduktInstanz aus dem Bestand (Löschung einer leeren/verbrauchten Packung).</summary>
        Task RemoveFromBestandAsync(int id);

        /// <summary>Validiert, ob ausreichend Bestand vorhanden ist (für Rezept-Zubereitung oder ähnlich).</summary>
        Task<bool> ValidateBestandAsync(int id, decimal requiredMenge);
    }
}
