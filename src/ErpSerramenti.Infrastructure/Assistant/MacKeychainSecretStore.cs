using System.Diagnostics;
using System.Text;
using ErpSerramenti.Application.Assistant;

namespace ErpSerramenti.Infrastructure.Assistant;

/// <summary>
/// Store di segreti basato sul portachiavi macOS tramite /usr/bin/security.
/// Il segreto non viene mai passato come argomento del processo per motivi di sicurezza.
/// </summary>
public sealed class MacKeychainSecretStore : ISecretStore
{
    private const string ServiceName = "ErpSerramenti";
    private const string SecurityPath = "/usr/bin/security";

    /// <summary>
    /// Recupera un segreto dal portachiavi macOS.
    /// </summary>
    /// <param name="key">La chiave del segreto.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il valore del segreto oppure <c>null</c> se non trovato.</returns>
    public async Task<string?> GetAsync(string key, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = SecurityPath,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("find-generic-password");
        psi.ArgumentList.Add("-s");
        psi.ArgumentList.Add(ServiceName);
        psi.ArgumentList.Add("-a");
        psi.ArgumentList.Add(key);
        psi.ArgumentList.Add("-w");

        using var process = Process.Start(psi)!;
        process.StandardInput.Close();

        var stdoutTask = process.StandardOutput.ReadToEndAsync(ct);
        var stderrTask = process.StandardError.ReadToEndAsync(ct);

        await process.WaitForExitAsync(ct);

        var stdout = await stdoutTask;
        _ = await stderrTask;

        if (process.ExitCode != 0)
        {
            return null;
        }

        // Rimuove il fine riga finale se presente
        return stdout.TrimEnd('\n', '\r');
    }

    /// <summary>
    /// Salva un segreto nel portachiavi macOS.
    /// Il valore viene inviato tramite stdin per non comparire negli argomenti del processo.
    /// </summary>
    /// <param name="key">La chiave del segreto.</param>
    /// <param name="value">Il valore da salvare.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task SetAsync(string key, string value, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = SecurityPath,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("-i");

        using var process = Process.Start(psi)!;

        var escapedValue = value.Replace("\\", "\\\\").Replace("\"", "\\\"");
        var commandLine = $"add-generic-password -U -s \"{ServiceName}\" -a \"{key}\" -w \"{escapedValue}\"";

        await process.StandardInput.WriteLineAsync(commandLine.AsMemory(), ct);
        process.StandardInput.Close();

        var stdoutTask = process.StandardOutput.ReadToEndAsync(ct);
        var stderrTask = process.StandardError.ReadToEndAsync(ct);

        await process.WaitForExitAsync(ct);

        _ = await stdoutTask;
        var stderr = await stderrTask;

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException("Impossibile salvare la chiave nel portachiavi: " + stderr);
        }
    }

    /// <summary>
    /// Elimina un segreto dal portachiavi macOS. L'esito dell'operazione viene ignorato.
    /// </summary>
    /// <param name="key">La chiave del segreto da eliminare.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task DeleteAsync(string key, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = SecurityPath,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("delete-generic-password");
        psi.ArgumentList.Add("-s");
        psi.ArgumentList.Add(ServiceName);
        psi.ArgumentList.Add("-a");
        psi.ArgumentList.Add(key);

        using var process = Process.Start(psi)!;
        process.StandardInput.Close();

        var stdoutTask = process.StandardOutput.ReadToEndAsync(ct);
        var stderrTask = process.StandardError.ReadToEndAsync(ct);

        await process.WaitForExitAsync(ct);

        _ = await stdoutTask;
        _ = await stderrTask;
    }
}
