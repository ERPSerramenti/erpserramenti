# CONVENTIONS.md — ErpSerramenti

## 1. Struttura della soluzione e dipendenze

```
src/ErpSerramenti.Domain        → entità, value object (Misura, Denaro, Percentuale), enum, regole pure. NON dipende da nulla.
src/ErpSerramenti.Calc          → motore distinta, prezzi, ferramenta, ottimizzazione taglio. Dipende da Domain.
src/ErpSerramenti.Application   → casi d'uso, servizi, DTO, interfacce repository, validazioni. Dipende da Domain e Calc.
src/ErpSerramenti.Infrastructure→ EF Core DbContext, configurazioni, migrazioni (PostgreSQL e SQLite), PDF, import/export. Dipende da Application.
src/ErpSerramenti.Desktop       → Avalonia UI, MVVM (CommunityToolkit.Mvvm), viste e ViewModel. Dipende da Application e Infrastructure (solo per DI).
tests/ErpSerramenti.Tests       → xUnit: dominio, calcolo, servizi con SQLite in memoria.
```

Le dipendenze sono ammesse **solo in questa direzione**. Mai dipendenze inverse o trasversali.

## 2. Nomi

- **Codice** (classi, proprietà, metodi, namespace, variabili): **inglese**.
- **Testi interfaccia**: **italiano**, estratti da file `.resx`.
- **Commenti XML `///`** sui membri pubblici: **italiano**.
- **Namespace**: nome del progetto + cartella, sempre **file-scoped** (`namespace ErpSerramenti.Domain.Entities;`).

## 3. Regole di codice

- Una classe per file; file sotto ~300 righe.
- `<Nullable>enable</Nullable>` obbligatorio; **zero warning** al build.
- `decimal` per importi, prezzi, costi. **Mai `double`** per valori monetari.
- Misure intere in **millimetri** (`int`).
- Arrotondamenti espliciti con `MidpointRounding.AwayFromZero`.
- **Niente logica** nel code-behind delle viste Avalonia.
- Servizi iniettati con `Microsoft.Extensions.DependencyInjection`.
- Accesso ai dati **asincrono** con `CancellationToken`.

## 4. Entità

- Chiave primaria: `int Id`. Codici univoci con **indice unico**, mai chiave primaria testuale.
- Relazioni con **tabelle vere**; mai liste di id serializzate in una stringa.
- Enum tipizzati invece di flag testuali.
- **Concorrenza ottimistica**: colonna di versione (`uint Version`) su ogni entità modificabile.
- Mapping EF esclusivamente in classi `IEntityTypeConfiguration<T>` in **Infrastructure**; **mai** attributi EF nel Domain.

## 5. Ordine di lavoro per ogni entità

1. Entità (Domain)
2. Configurazione EF (Infrastructure)
3. Migrazione
4. Servizio (Application)
5. Test (tests)
6. ViewModel (Desktop)
7. Vista (Desktop)

## 6. Unità di lavoro

Ogni scheda in `docs/tasks/` contiene:

| Campo | Descrizione |
|---|---|
| **Obiettivo** | Cosa si realizza |
| **File** | Max 1-2 file toccati |
| **Contesto** | Riferimenti minimi al codice esistente |
| **Specifica** | Regole di business dettagliate |
| **Criteri di accettazione** | Compila senza warning, test passano |
| **Test** | Casi di test attesi |

**Ciclo**: prompt → codice → `dotnet build` e `dotnet test` → correzione → commit.

## 7. Git

- Commit **piccoli**, **uno per unità di lavoro**.
- Messaggio di commit in **italiano**, descrittivo e conciso.
- Formato: `Aggiungi <entità>: <azione breve>` (es. `Aggiungi Profilo: entità e configurazione EF`).
