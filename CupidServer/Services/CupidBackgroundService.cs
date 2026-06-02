using CupidServer.Hubs;
using CupidServer.Interfaces;
using CupidServer.Models;
using Microsoft.AspNetCore.SignalR;
using System.Security.Cryptography;

namespace CupidServer.Services;

public class CupidBackgroundService : BackgroundService, ICupidService
{
    private readonly PersonService _personService;
    private readonly IHubContext<CupidHub, IPersonClient> _hubContext;
    private readonly ILogger<CupidBackgroundService> _logger;

    // Tri moguce poruke koje Kupidon moze poslati
    private static readonly string[] Messages =
    {
        "Radujem se nasem susretu!",
        "Zelim da se upoznamo.",
        "Nisam zainteresovan/a za upoznavanje."
    };

    // TimeSpan.FromSeconds(10)
    private static readonly TimeSpan SendInterval = TimeSpan.FromMinutes(1);

    public CupidBackgroundService(
        PersonService personService,
        IHubContext<CupidHub, IPersonClient> hubContext,
        ILogger<CupidBackgroundService> logger)
    {
        _personService = personService;
        _hubContext = hubContext;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Kupidon je spreman i ceka prijavljene osobe...");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(SendInterval, stoppingToken);
                await SendLettersAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break; // Normalan izlaz pri gasenju aplikacije
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[KUPIDON] Greska pri slanju pisama.");
            }
        }
    }

    // rolazi kroz sve prijavljene osobe
    // i svakome salje pismo od najboljeg para prema prema alg
    public async Task SendLettersAsync(CancellationToken cancellationToken = default)
    {
        var persons = _personService.GetAll();
        _logger.LogInformation(
            $"[KUPIDON] Nova runda slanja pisama. Prijavljenih: {persons.Count}");

        if (persons.Count < 2)
        {
            _logger.LogInformation("[KUPIDON] Nedovoljno osoba (minimum 2). Preskacam rundu.");
            return;
        }

        foreach (var recipient in persons)
        {
            if (cancellationToken.IsCancellationRequested) break;

            // Preskacemo osobu koja jos nije potvrdila prethodno pismo
            if (recipient.IsWaitingForConfirmation)
            {
                _logger.LogInformation(
                    $"[KUPIDON] '{recipient.Username}' ceka potvrdu prethodnog pisma. Preskacam.");
                continue;
            }

            // Pronalazimo najboljeg para za ovu osobu
            var sender = FindBestMatch(recipient, persons);
            if (sender == null)
            {
                _logger.LogInformation(
                    $"[KUPIDON] Nije pronadjen par za '{recipient.Username}' (svi blokirani?).");
                continue;
            }

            // Nasumicno biramo poruku
            var message = PickRandomMessage();
            bool interested = !message.Equals(
                "Nisam zainteresovan/a za upoznavanje.", StringComparison.Ordinal);

            // Kreiramo DTO, ne saljemo Person objekat
            // br telefona se ukljucuje SAMO ako poruka nije odbijanje
            var letter = new LetterDto
            {
                SenderUsername = sender.Username,
                SenderCity = sender.City,
                SenderAge = sender.Age,
                SenderPhone = interested ? sender.Phone : null,
                Message = message
            };

            // Sprecavamo prijem novog pisma dok korisnik ne potvrdi ovo
            recipient.IsWaitingForConfirmation = true;

            // Saljemo SAMO primaocu, ne svima
            await _hubContext.Clients.Client(recipient.ConnectionId).ReceiveLetter(letter);

            _logger.LogInformation(
                $"[KUPIDON] {sender.Username} --> {recipient.Username} | " +
                $"'{message}' | Telefon: {(interested ? "prikazan" : "skriven")}");
        }
    }

    // Algoritam za pronalazenje najboljeg para za datu osobu
    private Person? FindBestMatch(Person recipient, List<Person> allPersons)
    {
        Person? bestMatch = null;
        int bestScore = -1;

#pragma warning disable SYSLIB0023 
        using var rng = new RNGCryptoServiceProvider();
#pragma warning restore SYSLIB0023

        var randomBytes = new byte[4];

        foreach (var candidate in allPersons)
        {
            // Osoba ne sme dobiti pismo od same sebe
            if (candidate.ConnectionId == recipient.ConnectionId)
                continue;

            // Proveravamo da li je kandidat blokiran od strane primaoca
            if (recipient.BlockedUsers.Contains(candidate.Username))
                continue;

            int score = 0;

            // Isti grad +30 poena
            if (string.Equals(candidate.City, recipient.City, StringComparison.OrdinalIgnoreCase))
                score += 30;

            // Slicne godine +20 poena
            if (Math.Abs(candidate.Age - recipient.Age) <= 2)
                score += 20;

            // Nasumicni faktor 0-100, RNGCryptoServiceProvider
            rng.GetBytes(randomBytes);
            int randomFactor = (int)(BitConverter.ToUInt32(randomBytes, 0) % 101u);
            score += randomFactor;

            if (score > bestScore)
            {
                bestScore = score;
                bestMatch = candidate;
            }
        }

        return bestMatch;
    }

    // Nasumicno bira jednu od tri poruke, RNGCryptoServiceProvider
    private static string PickRandomMessage()
    {
#pragma warning disable SYSLIB0023
        using var rng = new RNGCryptoServiceProvider();
#pragma warning restore SYSLIB0023

        var bytes = new byte[4];
        rng.GetBytes(bytes);
        uint index = BitConverter.ToUInt32(bytes, 0) % (uint)Messages.Length;
        return Messages[index];
    }
}