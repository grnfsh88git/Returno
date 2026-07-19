using System;
using System.ComponentModel.DataAnnotations;

namespace Returno.Modules.Catalog.Infrastructure;

public sealed class UserStatsEntity
{
    [Key]
    public Guid UserId { get; set; } // Powiązane z użytkownikiem
    public int ExperiencePoints { get; set; } // Punkty XP
    public int CurrentLevel { get; set; } // Obecny poziom
    public int ItemsReturnedCount { get; set; } // Liczba oddanych przedmiotów
}
