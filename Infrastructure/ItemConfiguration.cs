using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Returno.Modules.Catalog.Domain;

namespace Returno.Modules.Catalog.Infrastructure;

public sealed class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        // Definiujemy nazwę tabeli w bazie danych
        builder.ToTable("items");

        // Klucz główny
        builder.HasKey(x => x.Id);

        // Reguły dla kolumn tekstowych (zgodne z naszymi niezmiennikami w domenie)
        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.Category)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(x => x.SerialNumber)
            .HasMaxLength(100);

        // Mapowanie enuma na string w bazie danych (czytelniejsze podczas podglądu bazy)
        builder.Property(x => x.Status)
            .HasConversion(
                v => v.ToString(),
                v => (ItemStatus)Enum.Parse(typeof(ItemStatus), v))
            .HasMaxLength(20)
            .IsRequired();

        // Indeks unikalny na token QR
        builder.Property(x => x.QrToken)
            .IsRequired()
            .HasMaxLength(64);
        // Indeks unikalny na token QR
        builder.Property(x => x.HasUnreadMessages)
            .IsRequired()
            .HasMaxLength(1);

        builder.HasIndex(x => x.QrToken).IsUnique();
    }
}
