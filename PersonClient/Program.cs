using Microsoft.AspNetCore.SignalR.Client;
using PersonClient.Models;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.Title = "Haotični Kupidon";

PrintHeader();

// UNOS I VALIDACIJA PODATAKA
string username = ReadNonEmptyString("Unesite korisnicko ime  : ");
string city = ReadNonEmptyString("Unesite grad            : ");
int age = ReadPositiveInt("Unesite godine          : ");
string phone = ReadPhoneNumber("Unesite broj telefona   : ");

Console.WriteLine();
Console.ForegroundColor = ConsoleColor.DarkGray;
Console.WriteLine($"Prijavljujete se: {username} | {city} | {age} god. | {phone}");
Console.ResetColor();
Console.WriteLine();

// KONEKCIJA NA SERVER
const string ServerUrl = "http://localhost:5000/cupidHub";

var connection = new HubConnectionBuilder()
    .WithUrl(ServerUrl)
    .WithAutomaticReconnect()
    .Build();

// Fleg sprecava prijem novog pisma dok korisnik ne potvrdi prethodno
bool isWaitingForConfirmation = false;
object consoleLock = new();

// HENDLERI PORUKA SA SERVERA, moraju biti registrovani PRE StartAsync

// poruke, potvrda registracije, blokiranje, greske...
connection.On<string>("ShowMessage", message =>
{
    lock (consoleLock)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"[SISTEM] {message}");
        Console.ResetColor();
    }
});

// Prijem pisma od Kupidona
connection.On<LetterDto>("ReceiveLetter", letter =>
{
    isWaitingForConfirmation = true;

    lock (consoleLock)
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.WriteLine("╔══════════════════════════════════════════════╗");
        Console.WriteLine("║         NOVO PISMO OD KUPIDONA!              ║");
        Console.WriteLine("╠══════════════════════════════════════════════╣");
        Console.ResetColor();
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"  Korisnicko ime : {letter.SenderUsername}");
        Console.WriteLine($"  Grad           : {letter.SenderCity}");
        Console.WriteLine($"  Godine         : {letter.SenderAge}");

        // Broj telefona se prikazuje SAMO ako nije poruka odbijanja
        if (letter.SenderPhone is not null)
            Console.WriteLine($"  Telefon        : {letter.SenderPhone}");

        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  Poruka         : \"{letter.Message}\"");
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.WriteLine("╚══════════════════════════════════════════════╝");
        Console.ResetColor();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("  >> Pritisnite ENTER da potvrdite prijem.");
        Console.ResetColor();
        Console.WriteLine();
    }
});

// Ponovna registracija nakon automatskog ponovnog spajanja
connection.Reconnected += async _ =>
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("[INFO] Ponovo spojeni. Ponavlja se registracija...");
    Console.ResetColor();
    await connection.InvokeAsync("InitSinglePerson", username, city, age, phone);
};

// POKRETANJE KONEKCIJE
try
{
    await connection.StartAsync();
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("[INFO] Uspesno spojeni sa serverom!");
    Console.ResetColor();
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"[GRESKA] Nije moguce spojiti se sa serverom: {ServerUrl}");
    Console.WriteLine($"         {ex.Message}");
    Console.WriteLine("         Proverite da li je CupidServer pokrenut.");
    Console.ResetColor();
    Console.WriteLine("\nPritisnite bilo koji taster za izlaz...");
    Console.ReadKey();
    return;
}

// REGISTRACIJA OSOBE NA SERVERU
await connection.InvokeAsync("InitSinglePerson", username, city, age, phone);

// UPUTSTVO
Console.ForegroundColor = ConsoleColor.DarkGray;
Console.WriteLine("\n--- KOMANDE -------------------------------------------");
Console.WriteLine("  [ENTER]              Potvrdi prijem pisma");
Console.WriteLine("  /block <username>    Blokiraj korisnika");
Console.WriteLine("  /quit                Izlaz");
Console.WriteLine("-------------------------------------------------------\n");
Console.ResetColor();

// GLAVNA PETLJA — OBRADA UNOSA
while (connection.State is HubConnectionState.Connected or HubConnectionState.Reconnecting)
{
    string? input = Console.ReadLine()?.Trim();

    // ENTER, potvrda pisma
    if (string.IsNullOrEmpty(input))
    {
        if (isWaitingForConfirmation)
        {
            isWaitingForConfirmation = false;
            try { await connection.InvokeAsync("ConfirmLetterReceived"); }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[GRESKA] Potvrda nije uspela: {ex.Message}");
                Console.ResetColor();
            }
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("[INFO] Nema pisama za potvrdu. Cekajte Kupidona...");
            Console.ResetColor();
        }
        continue;
    }

    // Izlaz
    if (input.Equals("/quit", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Dovidjenja!");
        break;
    }

    // /block username
    if (input.StartsWith("/block ", StringComparison.OrdinalIgnoreCase))
    {
        string userToBlock = input[7..].Trim();
        if (string.IsNullOrWhiteSpace(userToBlock))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("[GRESKA] Primer upotrebe: /block marko123");
            Console.ResetColor();
        }
        else
        {
            try { await connection.InvokeAsync("BlockUser", userToBlock); }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[GRESKA] Blokiranje nije uspelo: {ex.Message}");
                Console.ResetColor();
            }
        }
        continue;
    }

    // Nepoznata komanda
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("[INFO] Nepoznata komanda. Koristite /block <username> ili /quit.");
    Console.ResetColor();
}

if (connection.State != HubConnectionState.Disconnected)
    await connection.StopAsync();

Console.WriteLine("Aplikacija zatvorena.");

// POMOCNE METODE ZA VALIDACIJU
static void PrintHeader()
{
    Console.WriteLine("╔══════════════════════════════════════════════╗");
    Console.WriteLine("║          HAOTIČNI KUPIDON                    ║");
    Console.WriteLine("║      Sistem za trazenje partnera             ║");
    Console.WriteLine("╚══════════════════════════════════════════════╝");
    Console.WriteLine();
}

// Trazi string koji nije prazan. Petlja sve dok korisnik ne unese nesto.
static string ReadNonEmptyString(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        string? value = Console.ReadLine()?.Trim();
        if (!string.IsNullOrWhiteSpace(value)) return value;

        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("  Ovo polje ne moze biti prazno. Pokusajte ponovo.");
        Console.ResetColor();
    }
}

// Trazi pozitivan ceo broj za ostalo javlja gredsku
static int ReadPositiveInt(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        string? input = Console.ReadLine()?.Trim();

        if (string.IsNullOrWhiteSpace(input))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("  Polje ne moze biti prazno. Unesite pozitivan ceo broj.");
            Console.ResetColor();
            continue;
        }

        if (!int.TryParse(input, out int value))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("  Uneli ste karaktere umesto broja. Unesite ceo broj (pr. 25).");
            Console.ResetColor();
            continue;
        }

        if (value <= 0)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("  Broj mora biti pozitivan (veci od 0). Pokusajte ponovo.");
            Console.ResetColor();
            continue;
        }

        return value;
    }
}

// broj telefona, min 6 cifara
static string ReadPhoneNumber(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        string? input = Console.ReadLine()?.Trim();

        if (string.IsNullOrWhiteSpace(input))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("  Broj telefona ne moze biti prazan.");
            Console.ResetColor();
            continue;
        }

        string digits = input.StartsWith('+') ? input[1..] : input;

        if (!digits.All(char.IsDigit))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("  Broj telefona sme sadrzati samo cifre (i opciono '+' na pocetku).");
            Console.ResetColor();
            continue;
        }

        if (digits.Length < 6)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("  Broj telefona je previse kratak. Unesite validan broj.");
            Console.ResetColor();
            continue;
        }

        return input;
    }
}