using CupidServer.Models;
using System.Collections.Concurrent;

namespace CupidServer.Services;

public class PersonService
{
    // Dve mape za brzu pretragu i po ConnectionId i po Username
    private readonly ConcurrentDictionary<string, Person> _byConnectionId = new();
    private readonly ConcurrentDictionary<string, Person> _byUsername =
        new(StringComparer.OrdinalIgnoreCase);

    public int Count => _byConnectionId.Count;

    // Registruje osobui vraca false ako korisnicko ime vec postoji
    public bool TryRegister(Person person)
    {
        // Proveravamo da li username vec postoji pre nego sto dodamo
        if (_byUsername.ContainsKey(person.Username))
            return false;

        _byConnectionId[person.ConnectionId] = person;
        _byUsername[person.Username] = person;
        return true;
    }

    public Person? GetByConnectionId(string connectionId) =>
        _byConnectionId.TryGetValue(connectionId, out var p) ? p : null;

    public Person? GetByUsername(string username) =>
        _byUsername.TryGetValue(username, out var p) ? p : null;

    // Vraca thread-safe snapshot liste svih prijavljenih osoba.
    public List<Person> GetAll() => _byConnectionId.Values.ToList();

    public void RemoveByConnectionId(string connectionId)
    {
        if (_byConnectionId.TryRemove(connectionId, out var person))
            _byUsername.TryRemove(person.Username, out _);
    }
}