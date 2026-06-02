using CupidServer.Interfaces;
using CupidServer.Models;
using CupidServer.Services;
using Microsoft.AspNetCore.SignalR;

namespace CupidServer.Hubs;

public class CupidHub : Hub<IPersonClient>, IPersonHub
{
    private readonly PersonService _personService;

    public CupidHub(PersonService personService)
    {
        _personService = personService;
    }
  
    // Registruje osobu za trazenje partnera
    public async Task InitSinglePerson(string username, string city, int age, string phone)
    {
        var person = new Person
        {
            ConnectionId = Context.ConnectionId,
            Username = username,
            City = city,
            Age = age,
            Phone = phone
        };

        if (!_personService.TryRegister(person))
        {
            await Clients.Caller.ShowMessage(
                $"Korisnicko ime '{username}' je vec zauzeto. Pokusajte ponovo.");
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, "Singles");

        Console.WriteLine($"[SERVER] Prijavljena osoba: '{username}' | Grad: {city} | " +
                          $"Godine: {age} | Ukupno prijavljenih: {_personService.Count}");

        await Clients.Caller.ShowMessage(
            $"Dobrodosli, {username}! Uspesno ste prijavljeni. " +
            "Kupidon ce vam uskoro poslati pismo!");
    }

    // Osoba potvrdjuje da je primila i procitala prethodno pismo
    // to omogucava prijem novog pisma u sledecem krugu
    public async Task ConfirmLetterReceived()
    {
        var person = _personService.GetByConnectionId(Context.ConnectionId);
        if (person == null)
        {
            await Clients.Caller.ShowMessage("Niste prijavljeni u sistem.");
            return;
        }

        person.IsWaitingForConfirmation = false;
        Console.WriteLine($"[SERVER] '{person.Username}' potvrdio/la prijem pisma.");
        await Clients.Caller.ShowMessage(
            "Prijem potvrdjern. Cekajte sledece pismo od Kupidona...");
    }

    // Dodaje korisnika na listu blokiranih, osoba vise nece primati pisma od blokiranog korisnika
    public async Task BlockUser(string usernameToBlock)
    {
        var person = _personService.GetByConnectionId(Context.ConnectionId);
        if (person == null)
        {
            await Clients.Caller.ShowMessage("Niste prijavljeni u sistem.");
            return;
        }

        if (person.Username.Equals(usernameToBlock, StringComparison.OrdinalIgnoreCase))
        {
            await Clients.Caller.ShowMessage("Ne mozete blokirati sami sebe.");
            return;
        }

        person.BlockedUsers.Add(usernameToBlock);
        Console.WriteLine($"[SERVER] '{person.Username}' je blokirao/la '{usernameToBlock}'.");
        await Clients.Caller.ShowMessage(
            $"Korisnik '{usernameToBlock}' je blokiran. " +
            "Necete vise primati pisma od njega/nje.");
    }

    // Automatski se poziva kada se klijent odspoji, uklanja osobu iz sistema.
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var person = _personService.GetByConnectionId(Context.ConnectionId);
        if (person != null)
        {
            Console.WriteLine($"[SERVER] Osoba '{person.Username}' se odjavila.");
            _personService.RemoveByConnectionId(Context.ConnectionId);
        }
        await base.OnDisconnectedAsync(exception);
    }
}