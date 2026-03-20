using System.Diagnostics;
using System.Threading;

internal static class ChildProcessRunner
{
    public static int Run(string[] args)
    {
        if (args.Length < 3)
        {
            Console.WriteLine("[CHILD] Недостатньо аргументів.");
            return 1;
        }

        string childName = args[1];
        int workTimeMs = int.Parse(args[2]);

        Console.WriteLine($"[CHILD {childName}] Початок роботи. PID = {Process.GetCurrentProcess().Id}, час = {workTimeMs} мс");
        Thread.Sleep(workTimeMs);
        Console.WriteLine($"[CHILD {childName}] Нормальне завершення.");

        return 0;
    }
}