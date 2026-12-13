using System.Text.Json;
using Microsoft.Extensions.AI;

namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Utility per il trimming della cronologia chat al fine di non superare
/// la finestra di contesto dei modelli locali di piccole dimensioni.
/// </summary>
public static class ChatHistoryTrimmer
{
    /// <summary>
    /// Riduce la cronologia della chat rimuovendo blocchi di messaggi dal più vecchio,
    /// in modo che la somma totale dei caratteri non superi <paramref name="maxChars"/>.
    /// Il primo messaggio di sistema non viene mai rimosso. L'ultimo scambio (dall'ultimo
    /// messaggio <see cref="ChatRole.User"/> in poi) non viene mai rimosso.
    /// </summary>
    /// <param name="history">La cronologia dei messaggi da trimmare.</param>
    /// <param name="maxChars">Il numero massimo di caratteri consentiti.</param>
    public static void Trim(List<ChatMessage> history, int maxChars)
    {
        if (history.Count == 0)
        {
            return;
        }

        int systemEnd = 0;
        if (history[0].Role == ChatRole.System)
        {
            systemEnd = 1;
        }

        while (true)
        {
            int total = 0;
            for (int i = 0; i < history.Count; i++)
            {
                total += Size(history[i]);
            }

            if (total <= maxChars)
            {
                break;
            }

            // Trova gli indici dei messaggi User dopo il messaggio di sistema
            var userIndices = new List<int>();
            for (int i = systemEnd; i < history.Count; i++)
            {
                if (history[i].Role == ChatRole.User)
                {
                    userIndices.Add(i);
                }
            }

            // Servono almeno due messaggi User per poter rimuovere un blocco
            if (userIndices.Count < 2)
            {
                break;
            }

            // Non rimuovere mai l'ultimo scambio: il secondo User (o successivo) è il limite
            // Il blocco da rimuovere va da systemEnd fino al messaggio precedente il secondo User (escluso)
            int secondUserIndex = userIndices[1];

            // Se il secondo User è l'ultimo messaggio, non possiamo rimuovere nulla
            // (l'ultimo scambio va preservato)
            if (secondUserIndex >= history.Count)
            {
                break;
            }

            // Rimuove dal primo messaggio dopo il sistema fino al messaggio precedente il secondo User
            int removeCount = secondUserIndex - systemEnd;
            if (removeCount <= 0)
            {
                break;
            }

            history.RemoveRange(systemEnd, removeCount);
        }
    }

    /// <summary>
    /// Stima la dimensione in caratteri di un singolo messaggio di chat,
    /// sommando la lunghezza dei contenuti testuali, delle chiamate a funzione
    /// e dei risultati di funzione serializzati in JSON.
    /// </summary>
    /// <param name="m">Il messaggio da valutare.</param>
    /// <returns>La dimensione stimata del messaggio in caratteri.</returns>
    private static int Size(ChatMessage m)
    {
        int size = 0;

        foreach (var content in m.Contents)
        {
            switch (content)
            {
                case TextContent text:
                    size += text.Text.Length;
                    break;

                case FunctionCallContent call:
                    size += call.Name.Length;
                    if (call.Arguments is not null)
                    {
                        size += JsonSerializer.Serialize(call.Arguments, AIJsonUtilities.DefaultOptions).Length;
                    }
                    break;

                case FunctionResultContent result:
                    if (result.Result is not null)
                    {
                        size += JsonSerializer.Serialize(result.Result, AIJsonUtilities.DefaultOptions).Length;
                    }
                    break;
            }
        }

        return size;
    }
}
