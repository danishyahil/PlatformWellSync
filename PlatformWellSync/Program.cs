using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using PlatformWellSync;

const string BaseUrl = "http://test-demo.aemenersol.com";
const string Username = "user@aemenersol.com";
const string Password = "Test@123";

// Choose the endpoint: dotnet run            -> Actual
//                      dotnet run -- dummy   -> Dummy
var endpoint = args.Length > 0 && args[0].Equals("dummy", StringComparison.OrdinalIgnoreCase)
    ? "/api/PlatformWell/GetPlatformWellDummy"
    : "/api/PlatformWell/GetPlatformWellActual";

using var http = new HttpClient { BaseAddress = new Uri(BaseUrl) };

try
{
    // 1. Login
    Console.WriteLine("Logging in...");
    var loginRes = await http.PostAsJsonAsync("/api/Account/Login",
        new { username = Username, password = Password });
    loginRes.EnsureSuccessStatusCode();

    var raw = (await loginRes.Content.ReadAsStringAsync()).Trim();
    // The token may come back as a plain string ("abc...") or as JSON ({"token":"abc..."})
    string token = raw.StartsWith("{")
        ? JsonDocument.Parse(raw).RootElement.EnumerateObject().First().Value.GetString()!
        : raw.Trim('"');
    http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    Console.WriteLine("Login OK");

    // 2. Fetch data
    Console.WriteLine($"Fetching {endpoint} ...");
    var json = await http.GetStringAsync(endpoint);
    using var doc = JsonDocument.Parse(json);

    // 3. Upsert
    using var db = new AppDbContext();
    int pIns = 0, pUpd = 0, wIns = 0, wUpd = 0, skipped = 0;

    foreach (var p in doc.RootElement.EnumerateArray())
    {
        var pid = Int(p, "id");
        if (pid is null) { skipped++; continue; }

        var platform = await db.Platforms.FindAsync(pid.Value);
        if (platform is null)
        {
            platform = new Platform { Id = pid.Value };
            db.Platforms.Add(platform);
            pIns++;
        }
        else pUpd++;

        if (TryStr(p, "uniqueName", out var pName)) platform.UniqueName = pName;
        if (TryDbl(p, "latitude", out var pLat)) platform.Latitude = pLat;
        if (TryDbl(p, "longitude", out var pLon)) platform.Longitude = pLon;
        if (TryDt(p, "createdAt", out var pCre)) platform.CreatedAt = pCre;
        if (TryDt(p, "updatedAt", out var pUpd2)) platform.UpdatedAt = pUpd2;

        if (p.TryGetProperty("well", out var wells) && wells.ValueKind == JsonValueKind.Array)
        {
            foreach (var w in wells.EnumerateArray())
            {
                var wid = Int(w, "id");
                if (wid is null) { skipped++; continue; }

                var well = await db.Wells.FindAsync(wid.Value);
                if (well is null)
                {
                    well = new Well { Id = wid.Value };
                    db.Wells.Add(well);
                    wIns++;
                }
                else wUpd++;

                well.PlatformId = pid.Value;
                if (TryStr(w, "uniqueName", out var wName)) well.UniqueName = wName;
                if (TryDbl(w, "latitude", out var wLat)) well.Latitude = wLat;
                if (TryDbl(w, "longitude", out var wLon)) well.Longitude = wLon;
                if (TryDt(w, "createdAt", out var wCre)) well.CreatedAt = wCre;
                if (TryDt(w, "updatedAt", out var wUpd2)) well.UpdatedAt = wUpd2;
            }
        }
    }

    await db.SaveChangesAsync();
    Console.WriteLine($"Done. Platforms: {pIns} inserted, {pUpd} updated. Wells: {wIns} inserted, {wUpd} updated. Skipped: {skipped}.");
}
catch (Exception ex)
{
    Console.WriteLine($"Sync failed: {ex.Message}");
}

// ---- Tolerant readers: return true only if the key exists with a usable value ----
static bool TryStr(JsonElement e, string name, out string? value)
{
    value = null;
    if (!e.TryGetProperty(name, out var v)) return false;
    if (v.ValueKind == JsonValueKind.String) { value = v.GetString(); return true; }
    return false;
}

static bool TryDbl(JsonElement e, string name, out double? value)
{
    value = null;
    if (e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number)
    { value = v.GetDouble(); return true; }
    return false;
}

static bool TryDt(JsonElement e, string name, out DateTime? value)
{
    value = null;
    if (e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.TryGetDateTime(out var d))
    { value = d; return true; }
    return false;
}

static int? Int(JsonElement e, string name) =>
    e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : null;