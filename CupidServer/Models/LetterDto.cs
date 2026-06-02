namespace CupidServer.Models;

public class LetterDto
{
    public string SenderUsername { get; set; } = string.Empty;
    public string SenderCity { get; set; } = string.Empty;
    public int SenderAge { get; set; }

    // null = poruka odbijanja i klijent NE prikazuje telefon
    // string = pismo zainteresovane osobe i klijent prikayuje telefon
    public string? SenderPhone { get; set; }

    public string Message { get; set; } = string.Empty;
}