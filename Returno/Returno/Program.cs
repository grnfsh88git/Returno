using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MudBlazor.Services;
using Returno.Client.Pages;
using Returno.Components;
using Returno.Modules.Catalog.Infrastructure;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;


// WAŻNE: Upewnij się, że dodałeś referencję do projektu Infrastructure (Krok 1 z poprzedniej wiadomości)
// Jeśli nazwa namespace w pliku CatalogDbContext.cs to "Infrastructure", odkomentuj poniższą linię:
// using Infrastructure; 

// Twardy, tajny klucz do podpisywania tokenów (Lokalnie w domu, potem przeniesiemy do appsettings.json)
var jwtKey = "ReturnoSuperSecretSecurityKey2026!!!_MustBeLong";
var issuer = "https://localhost:7001";


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = issuer,
        ValidAudience = issuer,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
});

builder.Services.AddAuthorization();


// Rejestracja silnika SignalR do komunikacji w czasie rzeczywistym
builder.Services.AddSignalR();



// Rejestracja HttpClient dla renderowania po stronie serwera (Naprawa błędu 500)
builder.Services.AddScoped(sp => new HttpClient
{
    // Podaj port, na którym domyślnie uruchamia się Twój backend w Visual Studio (np. https://localhost:7001)
    BaseAddress = new Uri("https://localhost:7113/")
});


// 1. Rejestracja bazy danych PostgreSQL (Dodane przez nas)
var connectionString = "Host=localhost;Port=5432;Database=returno_dev_db;Username=returno_admin;Password=SecretLocalPassword123!";
builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseNpgsql(connectionString));

// 2. Włączenie standardu RFC 7807 dla eleganckich błędów API (Dodane przez nas)
builder.Services.AddProblemDetails();

// Oryginalne usługi MudBlazor i Blazor
builder.Services.AddMudServices();


// Rejestracja nazwanego HttpClient dedykowanego do rozmów z naszym API
builder.Services.AddHttpClient("ReturnoApi", client =>
{
    // Automatycznie pobiera adres, na którym aktualnie uruchomił się Twój serwer
    client.BaseAddress = new Uri("https://localhost:7113/");
});

builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();

var app = builder.Build();


// 3. Globalna obsługa błędów API dla standardu RFC 7807 (Dodane przez nas)
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    // Ta linia obsłuży błędy stron Blazera
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseHttpsRedirection();
app.UseAntiforgery();
app.UseAuthentication(); // Kto to jest?
app.UseAuthorization();  // Czy ma prawo tu wejść?


app.MapStaticAssets();

// 4. Pierwszy testowy endpoint API (Dodane przez nas)
// Dostępny lokalnie pod adresem: http://localhost:<port>/api/v1/health
app.MapGet("/api/v1/health", () => Results.Ok(new { Status = "Healthy", Engine = ".NET 9/10" }));

// Oryginalne mapowanie komponentów Blazera
app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(Returno.Client._Imports).Assembly);

// 5. AUTOMATYCZNE TWORZENIE BAZY W DOCKERZE (Dodane przez nas)
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
    // Serwer sam stworzy bazę i tabele w PostgreSQL przy starcie
    await dbContext.Database.EnsureCreatedAsync();
}

// Rekord wejściowy dla API (DTO)




// Mapowanie endpointu POST (Zgodnie ze specyfikacją z Etapu 8)
app.MapPost("/api/v1/catalog/items", async (RegisterItemRequest request, CatalogDbContext dbContext, ClaimsPrincipal userPrincipal) =>
{
    // Pobieramy ID użytkownika z tokenu JWT (System robi to w 100% bezpiecznie w locie!)
    var userIdClaim = userPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    if (userIdClaim is null) return Results.Unauthorized();
    var ownerId = Guid.Parse(userIdClaim);

    try
    {
        var item = Returno.Modules.Catalog.Domain.Item.Register(ownerId, request.Name, request.Description, request.Category, request.SerialNumber);
        dbContext.Items.Add(item);
        await dbContext.SaveChangesAsync();

        // ... (reszta kodu generowania kodu QR bez zmian)
        return Results.Created($"/api/v1/catalog/items/{item.Id}", new { /* ... */ });
    }
    catch (ArgumentException ex) { return Results.Problem(detail: ex.Message, statusCode: 400); }
}).RequireAuthorization(); // TA LINIA BLOKUJE DOSTĘP DLA NIEZALOGOWANYCH!


// Rekord wyjściowy dla listy przedmiotów (DTO)


// Endpoint GET pobierający wszystkie przedmioty (Zgodny z architekturą z Etapu 8)
app.MapGet("/api/v1/catalog/items", async (CatalogDbContext dbContext, ClaimsPrincipal userPrincipal) =>
{
    var userIdClaim = userPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    if (userIdClaim is null) return Results.Unauthorized();
    var ownerId = Guid.Parse(userIdClaim);

    var items = await dbContext.Items
        .Where(x => x.OwnerId == ownerId) // Pobieramy przedmioty należące WYŁĄCZNIE do zalogowanego użytkownika!
        .OrderByDescending(x => x.CreatedAt)
        .Select(item => new ItemResponseDto(item.Id, item.Name, item.Description, item.Category, item.SerialNumber, item.Status.ToString(), item.QrToken))
        .ToListAsync();

    return Results.Ok(items);
}).RequireAuthorization(); // Blokada bezpieczeństwa


// Endpoint oznaczania przedmiotu jako ZAGUBIONY
app.MapPut("/api/v1/catalog/items/{id:guid}/lost", async (Guid id, CatalogDbContext dbContext) =>
{
    var item = await dbContext.Items.FindAsync(id);
    if (item is null)
        return Results.NotFound(new { Message = "Nie znaleziono przedmiotu o podanym ID." });

    try
    {
        // Wywołujemy czystą metodę domenową (DDD), która pilnuje reguł biznesowych
        item.MarkAsLost();
        await dbContext.SaveChangesAsync();
        return Results.NoContent(); // Sukces (204 No Content)
    }
    catch (InvalidOperationException ex)
    {
        return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest, title: "Błąd zmiany stanu");
    }
});

// Endpoint oznaczania przedmiotu jako BEZPIECZNY
app.MapPut("/api/v1/catalog/items/{id:guid}/safe", async (Guid id, CatalogDbContext dbContext) =>
{
    var item = await dbContext.Items.FindAsync(id);
    if (item is null)
        return Results.NotFound(new { Message = "Nie znaleziono przedmiotu o podanym ID." });

    item.MarkAsSafe();
    await dbContext.SaveChangesAsync();
    return Results.NoContent();
});

// 1. Endpoint do odczytu danych przez kod QR (Publiczny, lekki)
app.MapGet("/api/v1/matching/qr/{token}", async (string token, CatalogDbContext dbContext) =>
{
    var item = await dbContext.Items.FirstOrDefaultAsync(x => x.QrToken == token);
    if (item is null)
        return Results.NotFound(new { Message = "Nieprawidłowy lub nieaktywny kod QR." });

    return Results.Ok(new QrItemResponseDto(item.Id, item.Name, item.Status.ToString()));
});

// 2. Endpoint do wysyłania zgłoszenia znalezienia przedmiotu
app.MapPost("/api/v1/matching/reports", async (CreateReportRequest request, CatalogDbContext dbContext) =>
{
    // Weryfikujemy, czy przedmiot istnieje
    var item = await dbContext.Items.FindAsync(request.ItemId);
    if (item is null)
        return Results.NotFound(new { Message = "Przedmiot nie istnieje." });

    // Zmieniamy status przedmiotu – informujemy system, że ktoś go znalazł
    if (item.Status == Returno.Modules.Catalog.Domain.ItemStatus.Safe)
    {
        item.MarkAsLost(); // Jeśli właściciel zapomniał kliknąć, system robi to automatycznie po skanie
    }

    // Generujemy unikalny kod odzyskiwania czatu dla anonimowego znalazcy (Nasze ulepszenie UX)
    var chatRecoveryCode = Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();

    // W produkcyjnej wersji tutaj zapisalibyśmy rekord do tabeli `discovery_reports`.
    // Na potrzeby tego kroku MVP i testu lokalnego, aktualizujemy stan przedmiotu w bazie.
    await dbContext.SaveChangesAsync();

    return Results.Created($"/api/v1/matching/reports/{item.Id}", new
    {
        Message = "Zgłoszenie zostało pomyślnie wysłane do właściciela.",
        ChatRecoveryCode = chatRecoveryCode,
        Status = item.Status.ToString()
    });
});

// Nowy endpoint do pobierania kodu QR jako pliku graficznego SVG
app.MapGet("/api/v1/catalog/items/qr-download/{token}", async (string token, CatalogDbContext dbContext) =>
{
    // 1. Szukamy przedmiotu w bazie po tokenie
    var item = await dbContext.Items.FirstOrDefaultAsync(x => x.QrToken == token);
    if (item is null)
        return Results.NotFound(new { Message = "Nie znaleziono kodu QR dla podanego przedmiotu." });

    // 2. Generujemy identyczny kod QR lokalnie w C# przy użyciu QRCoder
    using var qrGenerator = new QRCoder.QRCodeGenerator();
    var targetUrl = $"https://localhost:7001/qr/{item.QrToken}";
    using var qrCodeData = qrGenerator.CreateQrCode(targetUrl, QRCoder.QRCodeGenerator.ECCLevel.Q);
    using var qrCode = new QRCoder.SvgQRCode(qrCodeData);
    string qrCodeSvgAsText = qrCode.GetGraphic(20);

    // 3. Zamieniamy tekst SVG na tablicę bajtów
    var fileBytes = System.Text.Encoding.UTF8.GetBytes(qrCodeSvgAsText);

    // 4. Zwracamy czysty plik wektorowy SVG, który przeglądarka automatycznie pobierze lub wyświetli
    return Results.File(
        fileContents: fileBytes,
        contentType: "image/svg+xml",
        fileDownloadName: $"returno-qr-{item.Name.Replace(" ", "-").ToLower()}.svg"
    );
});

// Mapowanie punktu wejścia dla połączeń WebSockets czatu
app.MapHub<Returno.Hubs.ChatHub>("/chatHub");

app.MapGet("/api/v1/matching/chat/{itemId:guid}/history", async (Guid itemId, CatalogDbContext dbContext) =>
{
    var history = await dbContext.ChatMessages
        .Where(x => x.ItemId == itemId)
        .OrderBy(x => x.SentAt)
        .Select(msg => new { msg.SenderLabel, Text = msg.Text, Timestamp = msg.SentAt })
        .ToListAsync();

    return Results.Ok(history);
});

app.MapPost("/api/v1/catalog/items/{id:guid}/confirm-return", async (Guid id, CatalogDbContext dbContext) =>
{
    var item = await dbContext.Items.FindAsync(id);
    if (item is null)
        return Results.NotFound(new { Message = "Nie znaleziono przedmiotu." });

    // 1. Zmieniamy status przedmiotu na Safe (Zwrócony / Bezpieczny)
    item.MarkAsSafe();

    // 2. Symulujemy znalezienie rekordu Znalazcy w bazie (nasz fake FinderId)
    var fakeFinderId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    var stats = await dbContext.UserStats.FindAsync(fakeFinderId);

    if (stats is null)
    {
        stats = new UserStatsEntity { UserId = fakeFinderId, ExperiencePoints = 0, CurrentLevel = 1, ItemsReturnedCount = 0 };
        dbContext.UserStats.Add(stats);
    }

    // 3. NALICZANIE NAGRODY (Reguła z Etapu 3: +50 XP za zwrot przedmiotu)
    stats.ExperiencePoints += 50;
    stats.ItemsReturnedCount += 1;

    // 4. ALGORYTM PROGRESU: Każde 100 punktów to wyższy poziom
    int calculatedLevel = (stats.ExperiencePoints / 100) + 1;
    bool leveledUp = calculatedLevel > stats.CurrentLevel;
    stats.CurrentLevel = calculatedLevel;

    await dbContext.SaveChangesAsync();

    return Results.Ok(new
    {
        Message = "Zwrot przedmiotu potwierdzony! Punkty XP zostały przyznane znalazcy.",
        NewXp = stats.ExperiencePoints,
        CurrentLevel = stats.CurrentLevel,
        LeveledUp = leveledUp // Flaga informująca frontend o awansie (pętla dopaminowa!)
    });
});



// 1. ENDPOINT REJESTRACJI konta
app.MapPost("/api/v1/auth/register", async (AuthRequest request, CatalogDbContext dbContext) =>
{
    var emailNormalized = request.Email.Trim().ToLowerInvariant();
    if (await dbContext.Users.AnyAsync(x => x.Email == emailNormalized))
        return Results.BadRequest(new { Message = "Użytkownik o podanym adresie e-mail już istnieje." });

    // Hashujemy hasło za pomocą bezpiecznego mechanizmu BCrypt wbudowanego lub standardowego
    var user = new UserEntity
    {
        Id = Guid.NewGuid(),
        Email = emailNormalized,
        PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password), // Zainstaluj paczkę BCrypt.Net-Next w projekcie serwera
        CreatedAt = DateTime.UtcNow
    };

    // Automatycznie tworzymy dla niego pusty rekord statystyk grywalizacyjnych!
    var stats = new UserStatsEntity { UserId = user.Id, ExperiencePoints = 0, CurrentLevel = 1, ItemsReturnedCount = 0 };

    dbContext.Users.Add(user);
    dbContext.UserStats.Add(stats);
    await dbContext.SaveChangesAsync();

    return Results.Ok(new { Message = "Konto zostało pomyślnie utworzone!" });
});

// 2. ENDPOINT LOGOWANIA (Wydawanie tokenu JWT)
app.MapPost("/api/v1/auth/login", async (AuthRequest request, CatalogDbContext dbContext) =>
{
    var emailNormalized = request.Email.Trim().ToLowerInvariant();
    var user = await dbContext.Users.FirstOrDefaultAsync(x => x.Email == emailNormalized);

    if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        return Results.BadRequest(new { Message = "Nieprawidłowy adres e-mail lub hasło." });

    // Budujemy zawartość (Claims) tokenu JWT - wpisujemy tam ID zalogowanego użytkownika
    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Email, user.Email)
    };

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    var token = new SecurityTokenDescriptor
    {
        Subject = new ClaimsIdentity(claims),
        Expires = DateTime.UtcNow.AddDays(7), // Token jest ważny przez tydzień
        SigningCredentials = creds,
        Issuer = issuer,
        Audience = issuer
    };

    var tokenHandler = new JwtSecurityTokenHandler();
    var securityToken = tokenHandler.CreateToken(token);

    return Results.Ok(new { Token = tokenHandler.WriteToken(securityToken), Email = user.Email });
});


app.Run();
public record RegisterItemRequest(string Name, string Description, string Category, string? SerialNumber);
public record ItemResponseDto(Guid Id, string Name, string Description, string Category, string? SerialNumber, string Status, string QrToken);
// Rekordy wejściowe i wyjściowe dla modułu zgłoszeń (DTO)
public record QrItemResponseDto(Guid ItemId, string ItemName, string ItemStatus);
public record CreateReportRequest(Guid ItemId, string Description, string? FinderEmail);
public record AuthRequest(string Email, string Password);
