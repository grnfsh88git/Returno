using System;

namespace Returno.Client.Models;

public record ChatMessage(
    string SenderLabel, // "Właściciel" lub "Znalazca"
    string Text,
    DateTime Timestamp
);
