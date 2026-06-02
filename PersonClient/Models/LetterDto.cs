namespace PersonClient.Models;

public class LetterDto
{
    public string SenderUsername { get; set; } = string.Empty;
    public string SenderCity { get; set; } = string.Empty;
    public int SenderAge { get; set; }

    public string? SenderPhone { get; set; }

    public string Message { get; set; } = string.Empty;
}