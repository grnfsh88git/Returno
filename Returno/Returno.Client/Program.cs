using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services; // Dodaj ten using
using Microsoft.AspNetCore.Components.Authorization;
using Returno.Client.Auth;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// 1. Rejestracja MudBlazor po stronie klienta (aby komunikaty działały w przeglądarce)
builder.Services.AddMudServices();

// 2. Rejestracja HttpClient skierowanego na Twój serwer backendowy
builder.Services.AddScoped(sp => new HttpClient
{
    // Pobiera bazowy adres, na którym uruchomiona jest cała aplikacja
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
});
builder.Services.AddAuthorizationCore();
builder.Services.AddScoped<JwtAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<JwtAuthStateProvider>());

await builder.Build().RunAsync();
