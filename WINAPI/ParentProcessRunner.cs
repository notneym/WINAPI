using System.Diagnostics;
using System.Runtime.InteropServices;

internal static class ParentProcessRunner
{
    public static int Run()
    {
        Console.WriteLine($"[PARENT] Батьківський процес запущений. PID = {Process.GetCurrentProcess().Id}");

        string exePath = Process.GetCurrentProcess().MainModule!.FileName!;

        ChildProcess first = new();
        ChildProcess second = new();

        if (!ChildProcessManager.Start(first, exePath, "First", 7000))
        {
            return 1;
        }

        if (!ChildProcessManager.Start(second, exePath, "Second", 4000))
        {
            ChildProcessManager.TerminateAndClose(first);
            return 1;
        }

        Console.WriteLine("[PARENT] Очікуємо, який процес завершиться першим...");

        IntPtr[] handles = { first.ProcessInfo.hProcess, second.ProcessInfo.hProcess };
        uint waitResult = NativeMethods.WaitForMultipleObjects(
            (uint)handles.Length,
            handles,
            false,
            NativeMethods.INFINITE);

        ChildProcess restarted = new();
        bool restartedStarted = false;

        if (waitResult == NativeMethods.WAIT_OBJECT_0)
        {
            Console.WriteLine("[PARENT] Першим завершився ПЕРШИЙ процес.");
            Console.WriteLine("[PARENT] За умовою потрібно завершити ДРУГИЙ і запустити ПЕРШИЙ заново.");

            ChildProcessManager.CloseHandles(first);
            ChildProcessManager.TerminateAndClose(second);

            restartedStarted = ChildProcessManager.Start(restarted, exePath, "First_Restarted", 5000);
        }
        else if (waitResult == NativeMethods.WAIT_OBJECT_0 + 1)
        {
            Console.WriteLine("[PARENT] Першим завершився ДРУГИЙ процес.");
            Console.WriteLine("[PARENT] За умовою потрібно завершити ПЕРШИЙ і запустити ДРУГИЙ заново.");

            ChildProcessManager.CloseHandles(second);
            ChildProcessManager.TerminateAndClose(first);

            restartedStarted = ChildProcessManager.Start(restarted, exePath, "Second_Restarted", 5000);
        }
        else
        {
            Console.WriteLine($"[PARENT] Помилка очікування. Код WinAPI: {Marshal.GetLastWin32Error()}");
            ChildProcessManager.TerminateAndClose(first);
            ChildProcessManager.TerminateAndClose(second);
            return 1;
        }

        if (restartedStarted)
        {
            Console.WriteLine("[PARENT] Очікуємо завершення перезапущеного процесу...");
            NativeMethods.WaitForSingleObject(restarted.ProcessInfo.hProcess, NativeMethods.INFINITE);
            Console.WriteLine("[PARENT] Перезапущений процес завершився.");
            ChildProcessManager.CloseHandles(restarted);
        }

        Console.WriteLine("[PARENT] Усі процеси завершені. Робота програми закінчена.");
        return 0;
    }
}