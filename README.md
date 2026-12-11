# ErpSerramenti

ERP multi-postazione per serramentisti: produttori di finestre e porte.

Il progetto nasce per gestire l'intero flusso produttivo: dall'importazione dei profili dei produttori (DXF/DWG), al calcolo della distinta base a partire dalle misure esterne del telaio, fino alla valutazione dei costi dei materiali. I listini tabellari con maggiorazioni (colori, accessori, opzioni) alimentano preventivi e ordini. Fasi successive includeranno l'ottimizzazione del taglio su barre da 6 m e l'export verso le macchine (troncatrici, saldatrici).

> **Stato:** in sviluppo iniziale (fase 0, fondamenta). Nessuna funzione è ancora utilizzabile.
> Se avete richieste, chiedetemi con un messaggio a erpserramenti@proton.me

## Tecnologie

- **C#** su **.NET 10 LTS**
- **Avalonia UI 12** (Windows e macOS)
- **MVVM** con CommunityToolkit.Mvvm
- **EF Core 10** con PostgreSQL condiviso tra più postazioni (SQLite solo per i test)
- **xUnit** per i test

## Struttura

| Percorso | Descrizione |
|---|---|
| `src/ErpSerramenti.Domain` | Dominio puro |
| `src/ErpSerramenti.Calc` | Motore di calcolo distinta, prezzi e taglio |
| `src/ErpSerramenti.Application` | Casi d'uso |
| `src/ErpSerramenti.Infrastructure` | Database e import/export |
| `src/ErpSerramenti.Desktop` | App desktop |
| `tests/ErpSerramenti.Tests` | Test |

## Requisiti

- .NET SDK 10.0.405 o successivo (fissato in `global.json`)
- PostgreSQL 16 o successivo per l'uso reale

## Comandi

```bash
dotnet build ErpSerramenti.slnx
dotnet test ErpSerramenti.slnx
dotnet run --project src/ErpSerramenti.Desktop
```

## Installazione

- **Windows:** `ErpSerramenti-Setup.exe`, costruito da GitHub Actions (CI > Artifacts) con `scripts/windows/ErpSerramenti.iss`.
- **macOS:** `bash scripts/macos/make-pkg.sh` crea `dist/ErpSerramenti.pkg`.

In entrambi si sceglie se installare solo il programma (postazione) o anche il server: in quel caso PostgreSQL viene scaricato e preparato da solo (database `erpserramenti`, utente `erp`), e sul desktop compare un file con i dati per collegare le altre postazioni.
Al primo avvio il programma chiede dove tenere i dati: solo su questo computer (SQLite) oppure in rete (PostgreSQL).
I pacchetti non sono firmati: Windows e macOS mostrano un avviso da superare la prima volta.

## Contribuire

Vedi `CONVENTIONS.md`.

## Licenza

GNU GPL v3 — vedi `LICENSE`.
