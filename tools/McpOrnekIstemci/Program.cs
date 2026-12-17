using System.Text;
using ModelContextProtocol.Client;

// Resmî MCP C# SDK'sıyla yazılmış küçük bir MCP istemcisi: sunucuya bağlanır, araçları listeler,
// birkaçını çağırır. Kullanım: dotnet run -- <uç-nokta> <eposta> <parola>
Console.OutputEncoding = Encoding.UTF8;
var uc = args.Length > 0 ? args[0] : "http://localhost:5101/mcp";
var eposta = args.Length > 1 ? args[1] : "deniz.celik@example.com";
var parola = args.Length > 2 ? args[2] : "uye123";

var kimlik = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{eposta}:{parola}"));
var transport = new HttpClientTransport(new HttpClientTransportOptions
{
    Endpoint = new Uri(uc),
    AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = $"Basic {kimlik}" }
});

await using var istemci = await McpClient.CreateAsync(transport);
Console.WriteLine($"Bağlandı: {istemci.ServerInfo.Name} {istemci.ServerInfo.Version}\n");

Console.WriteLine("== tools/list ==");
foreach (var arac in await istemci.ListToolsAsync())
    Console.WriteLine($"- {arac.Name}: {arac.Description}");

async Task Cagir(string ad, Dictionary<string, object?> parametreler)
{
    Console.WriteLine($"\n== tools/call {ad} {System.Text.Json.JsonSerializer.Serialize(parametreler, new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping })} ==");
    var sonuc = await istemci.CallToolAsync(ad, parametreler);
    foreach (var icerik in sonuc.Content.OfType<ModelContextProtocol.Protocol.TextContentBlock>())
        Console.WriteLine(icerik.Text);
}

var gelecekPazartesi = DateTime.Today.AddDays(((int)DayOfWeek.Monday - (int)DateTime.Today.DayOfWeek + 7) % 7 is 0 ? 7 : ((int)DayOfWeek.Monday - (int)DateTime.Today.DayOfWeek + 7) % 7);
var tarih = gelecekPazartesi.AddDays(7).ToString("yyyy-MM-dd");

await Cagir("asi_takvimi", new() { ["hayvanAdi"] = "Pamuk" });
await Cagir("uygun_saatler", new() { ["hizmetId"] = 2, ["tarih"] = tarih });
await Cagir("randevu_olustur", new() { ["hayvanAdi"] = "Pamuk", ["hizmetId"] = 2, ["veterinerId"] = 1, ["baslangic"] = $"{tarih} 15:00" });
// Aynı saate ikinci istek: çakışma nedeni açıklanmalı.
await Cagir("randevu_olustur", new() { ["hayvanAdi"] = "Karabaş", ["hizmetId"] = 2, ["veterinerId"] = 1, ["baslangic"] = $"{tarih} 15:00" });
