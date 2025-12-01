using Microsoft.AspNetCore.SignalR;
using QRCoder;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Formats.Png;
using System.Diagnostics;
using System.IO;

// EXTERNE URL ABFRAGEN
Console.WriteLine("Gib deine öffentliche URL ein (z.B. https://xyz.ngrok.io):");
string inputUrl = Console.ReadLine()?.Trim();

if (string.IsNullOrWhiteSpace(inputUrl))
{
    Console.WriteLine("Keine URL eingegeben → ngrok oder öffentliche URL ist erforderlich!");
    return;
}

string baseUrl = inputUrl;
int port = 5247;

Console.WriteLine($"Externe Adresse: {baseUrl}");

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();
builder.Services.AddRouting();

var app = builder.Build();
app.UseStaticFiles();

// SIGNALR-HUB
app.MapHub<QuizHub>("/quizHub");

// QR-SEITE
app.MapGet("/", () =>
{
    string clientUrl = $"{baseUrl}/client.html";

    // QR generieren
    using var qrGenerator = new QRCodeGenerator();
    var qrData = qrGenerator.CreateQrCode(clientUrl, QRCodeGenerator.ECCLevel.Q);

    // QRCoder -> PNG Stream
    using var qrCode = new PngByteQRCode(qrData);
    byte[] qrBytes = qrCode.GetGraphic(20); // Pixel pro Modul = 20

    string b64 = Convert.ToBase64String(qrBytes);

    return Results.Content($@"
        <html>
        <body style='font-family:sans-serif; text-align:center'>
            <h1>Quiz Beitreten</h1>
            <p>Mit dem Handy scannen:</p>
            <img src='data:image/png;base64,{b64}' style='width:260px' />
            <p>Adresse: {clientUrl}</p>
        </body>
        </html>
    ", "text/html");
});

// SERVER START
string listenUrl = $"http://0.0.0.0:{port}";
app.Urls.Add(listenUrl);

// SERVER ASYNCHRON STARTEN
var serverTask = app.RunAsync();

// KLEINEN DELAY EINFÜGEN, DANN BROWSER ÖFFNEN
await Task.Delay(500);
try
{
    Process.Start(new ProcessStartInfo
    {
        FileName = $"{baseUrl}/",
        UseShellExecute = true
    });
}
catch { }

// WARTEN BIS SERVER STOPPT
await serverTask;

// SIGNALR HUB
public class QuizHub : Hub
{
    public async Task SendToAll(string message)
    {
        await Clients.All.SendAsync("ReceiveMessage", message);
    }
}
