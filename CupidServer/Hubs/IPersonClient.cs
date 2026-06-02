using CupidServer.Models;

namespace CupidServer.Hubs;

public interface IPersonClient
{
    // Kupidon dostavlja pismo osobi
    Task ReceiveLetter(LetterDto letter);

    // Sistemska obavestenja registracija, blokiranje, greske
    Task ShowMessage(string message);
}