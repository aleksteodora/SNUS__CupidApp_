namespace CupidServer.Interfaces;

public interface ICupidService
{
    Task SendLettersAsync(CancellationToken cancellationToken = default);
}