using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using System.Text.Json;
using System.Net.Http.Headers;
using Blazored.LocalStorage;
using Microsoft.JSInterop; // Dodane!

namespace Returno.Client.Auth;

public sealed class JwtAuthStateProvider : AuthenticationStateProvider
{
    private readonly HttpClient _httpClient;
    private readonly ILocalStorageService _localStorage;
    private readonly IJSRuntime _jsRuntime; // Dodane do sprawdzania środowiska
    private readonly AuthenticationState _anonymous;

    public JwtAuthStateProvider(HttpClient httpClient, ILocalStorageService localStorage, IJSRuntime jsRuntime)
    {
        _httpClient = httpClient;
        _localStorage = localStorage;
        _jsRuntime = jsRuntime;
        _anonymous = new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        try
        {
            // KLUCZOWE: Jeśli kod wykonuje się na serwerze (Prerendering), 
            // JSRuntime nie jest dostępny. Natychmiast zwracamy stan anonimowy.
            if (!_jsRuntime.GetType().Name.Contains("WebView") && _jsRuntime is IJSInProcessRuntime == false)
            {
                return _anonymous;
            }

            // Kod wykonuje się w przeglądarce (WebAssembly) - możemy bezpiecznie odczytać localStorage
            var token = await _localStorage.GetItemAsync<string>("authToken");

            if (string.IsNullOrWhiteSpace(token))
            {
                return _anonymous;
            }

            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("bearer", token);

            var claims = ParseClaimsFromJwt(token);
            var authenticatedUser = new ClaimsPrincipal(new ClaimsIdentity(claims, "jwt"));
            return new AuthenticationState(authenticatedUser);
        }
        catch
        {
            // W razie jakichkolwiek błędów z JSInterop zwracamy stan bezpieczny (anonimowy)
            return _anonymous;
        }
    }

    public async Task NotifyUserAuthentication(string token)
    {
        await _localStorage.SetItemAsync("authToken", token);

        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("bearer", token);

        var claims = ParseClaimsFromJwt(token);
        var authenticatedUser = new ClaimsPrincipal(new ClaimsIdentity(claims, "jwt"));
        var authState = Task.FromResult(new AuthenticationState(authenticatedUser));
        NotifyAuthenticationStateChanged(authState);
    }

    public async Task NotifyUserLogout()
    {
        await _localStorage.RemoveItemAsync("authToken");

        _httpClient.DefaultRequestHeaders.Authorization = null;

        var authState = Task.FromResult(_anonymous);
        NotifyAuthenticationStateChanged(authState);
    }

    private IEnumerable<Claim> ParseClaimsFromJwt(string jwt)
    {
        var claims = new List<Claim>();

        // Zabezpieczenie przed błędnym formatem tokenu
        var segments = jwt.Split('.');
        if (segments.Length < 2) return claims;

        var payload = segments[1];

        switch (payload.Length % 4)
        {
            case 2: payload += "=="; break;
            case 3: payload += "="; break;
        }

        var jsonBytes = Convert.FromBase64String(payload);
        var keyValuePairs = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonBytes);

        if (keyValuePairs != null)
        {
            foreach (var kvp in keyValuePairs)
            {
                // Poprawione parsowanie nazw claimów z .NET
                if (kvp.Key == "sub" || kvp.Key.EndsWith("nameidentifier"))
                {
                    claims.Add(new Claim(ClaimTypes.NameIdentifier, kvp.Value.ToString() ?? ""));
                }
                else if (kvp.Key == "email" || kvp.Key.EndsWith("emailaddress"))
                {
                    claims.Add(new Claim(ClaimTypes.Email, kvp.Value.ToString() ?? ""));
                }
                else
                {
                    claims.Add(new Claim(kvp.Key, kvp.Value.ToString() ?? ""));
                }
            }
        }

        return claims;
    }
}
