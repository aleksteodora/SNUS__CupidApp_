namespace CupidServer.Models;

/// <summary>
/// Interni model koji predstavlja registrovanu osobu.
/// VAZNO: Ovaj objekat se NIKADA ne salje klijentima direktno!
/// Za slanje klientima koristiti LetterDto.
/// </summary>
public class Person
{
    public string ConnectionId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public int Age { get; set; }

    /// <summary>
    /// Broj telefona — OSETLJIV PODATAK.
    /// Salje se klijentima SAMO ako poruka nije odbijanje.
    /// Nikad ne saljemo Person objekat direktno, koristimo LetterDto.
    /// </summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// volatile — garantuje vidljivost promene izmedju Hub niti i BackgroundService niti.
    /// Dok je true, osoba ne moze dobiti novo pismo.
    /// </summary>
    public volatile bool IsWaitingForConfirmation;

    /// <summary>Korisnicka imena koja ova osoba ne zeli da prima pisma od njih.</summary>
    public HashSet<string> BlockedUsers { get; set; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase);
}