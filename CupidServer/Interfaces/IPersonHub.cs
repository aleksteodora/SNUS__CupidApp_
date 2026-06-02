namespace CupidServer.Interfaces;

public interface IPersonHub
{
    Task InitSinglePerson(string username, string city, int age, string phone);
    Task ConfirmLetterReceived();
    Task BlockUser(string usernameToBlock);
}