namespace Returno.Client.Models
{
    public record RegisterItemModel(string Name, string Description, string Category, string? SerialNumber);

    public record CreatedItemDto(Guid Id, string Status, string QrToken, string QrCodeUrl);
    public class ItemDto
    {
    }
}
