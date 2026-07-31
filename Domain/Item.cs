using System;

namespace Returno.Modules.Catalog.Domain;

public sealed class Item
{
    // Identyfikatory w DDD najlepiej opakowywać w obiekty wartości, 
    // na początek użyjemy silnie typowanego Guid dla prostoty.
    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public string Category { get; private set; }
    public string? SerialNumber { get; private set; }
    public ItemStatus Status { get; private set; }
    public string QrToken { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public bool HasUnreadMessages { get; private set; }

    // Konstruktor prywatny na potrzeby ORM (EF Core wymaga bezparametrowego lub dopasowanego)
    private Item() { }

    // Fabryka domenowa - jedyny sposób na stworzenie nowego przedmiotu
    public static Item Register(
        Guid ownerId,
        string name,
        string description,
        string category,
        string? serialNumber)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Nazwa przedmiotu nie może być pusta.", nameof(name));

        if (name.Length > 50)
            throw new ArgumentException("Nazwa przedmiotu nie może przekraczać 50 znaków.", nameof(name));

        return new Item
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            Name = name.Trim(),
            Description = description?.Trim() ?? string.Empty,
            Category = category.ToUpperInvariant(),
            SerialNumber = serialNumber?.Trim().Replace(" ", ""),
            Status = ItemStatus.Safe, // Nowy przedmiot jest domyślnie bezpieczny
            QrToken = Guid.NewGuid().ToString("N"), // Generujemy unikalny, losowy token do kodu QR
            CreatedAt = DateTime.UtcNow,
            HasUnreadMessages = false
        };
    }

    // Metoda biznesowa zmiany stanu na "Zagubiony"
    public void MarkAsLost()
    {
        if (Status == ItemStatus.Lost)
        {
            // Tutaj w przyszłości rzucimy dedykowany wyjątek domenowy, 
            // który zostanie obsłużony przez middleware RFC 7807
            throw new InvalidOperationException("Przedmiot jest już oznaczony jako zagubiony.");
        }

        Status = ItemStatus.Lost;

        // Tutaj w przyszłości dodamy: 
        // this.AddDomainEvent(new ItemMarkedAsLostDomainEvent(this.Id));
    }

    // Metoda biznesowa powrotu przedmiotu do właściciela
    public void MarkAsSafe()
    {
        Status = ItemStatus.Safe;
    }
    public void MarkAsHavingUnreadMessages()
    {
        if (HasUnreadMessages) return; // Idempotentność - jeśli już ma status true, nic nie rób
        HasUnreadMessages = true;
    }
    public void MarkAsRead()
    {
        if (!HasUnreadMessages) return; // Jeśli już przeczytane, pomiń zapis
        HasUnreadMessages = false;
    }
}
