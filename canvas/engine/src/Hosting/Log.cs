// Journal du runtime de dev : console horodatée, synchrone. Synchrone exprès : une trace doit être écrite avant que le
// process meure (OOM, kill) ; un logger asynchrone (console d'ILogger) met en file et perd les derniers messages.
namespace PpCanvas.Hosting;

static class Log
{
    public static void Info(string message) => Write("info", message, Console.Out);
    public static void Warn(string message) => Write("warn", message, Console.Error);
    public static void Error(string message) => Write("err ", message, Console.Error);

    static void Write(string level, string message, TextWriter writer) =>
        writer.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {level} {message}");
}
