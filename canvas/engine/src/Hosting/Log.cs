// Journal du runtime de dev : console horodatée, synchrone. Synchrone exprès : une trace doit être écrite avant que le
// process meure (OOM, kill) ; un logger asynchrone (console d'ILogger) met en file et perd les derniers messages.
// Dans la langue du terminal, pas dans celle du navigateur qui a fait la requête (I18n).
namespace PpCanvas.Hosting;

static class Log
{
    public static void Info(FormattableString message) => Write("info", message, Console.Out);
    public static void Warn(FormattableString message) => Write("warn", message, Console.Error);
    public static void Error(FormattableString message) => Write("err ", message, Console.Error);

    static void Write(string level, FormattableString message, TextWriter writer) =>
        writer.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {level} {T(message, Terminal)}");
}
