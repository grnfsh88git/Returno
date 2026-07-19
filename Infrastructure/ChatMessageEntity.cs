using System;

namespace Returno.Modules.Catalog.Infrastructure;

public sealed class ChatMessageEntity
{
    public Guid Id { get; set; }
    public Guid ItemId { get; set; } // Do którego przedmiotu należy czat
    public string SenderLabel { get; set; } = string.Empty; // "Właściciel" lub "Znalazca"
    public string Text { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
}