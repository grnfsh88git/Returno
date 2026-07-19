using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Returno.Modules.Catalog.Infrastructure;
using System;
using System.Threading.Tasks;

namespace Returno.Hubs;

public sealed class ChatHub : Hub
{
    private readonly CatalogDbContext _dbContext;

    // Konstruktor wstrzykujący bazę danych
    public ChatHub(CatalogDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task JoinChatRoom(string itemId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, itemId);
    }

    public async Task SendMessage(string itemId, string senderLabel, string messageText)
    {
        if (string.IsNullOrWhiteSpace(messageText)) return;

        if (!Guid.TryParse(itemId, out var itemGuid)) return;

        // 1. TWARDE ZAPISANIE DO POSTGRESQL (Historia zostaje zapisana w Dockerze!)
        var chatMsg = new ChatMessageEntity
        {
            Id = Guid.NewGuid(),
            ItemId = itemGuid,
            SenderLabel = senderLabel,
            Text = messageText.Trim(),
            SentAt = DateTime.UtcNow
        };

        _dbContext.ChatMessages.Add(chatMsg);
        await _dbContext.SaveChangesAsync();

        // 2. Rozesłanie wiadomości w czasie rzeczywistym
        await Clients.Group(itemId).SendAsync("ReceiveMessage", senderLabel, messageText);
    }
}
