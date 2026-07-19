using System;
using System.ComponentModel.DataAnnotations;

namespace Returno.Modules.Catalog.Infrastructure;

public sealed class UserEntity
{
    [Key]
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
