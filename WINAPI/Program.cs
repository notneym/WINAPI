using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

internal class Program
{
    private const uint INFINITE = 0xFFFFFFFF;
    private const uint WAIT_OBJECT_0 = 0x00000000;
    private const uint CREATE_NEW_CONSOLE = 0x00000010;
    private const uint PROCESS_TERMINATE = 0x0001;
    private const uint SYNCHRONIZE = 0x00100000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct STARTUPINFO
    {
        public uint cb;
        public string lpReserved;
        public string lpDesktop;
        public string lpTitle;
        public uint dwX;
        public uint dwY;
        public uint dwXSize;
        public uint dwYSize;
        public uint dwXCountChars;
        public uint dwYCountChars;
        public uint dwFillAttribute;
        public uint dwFlags;
        public short wShowWindow;
        public short cbReserved2;
        public IntPtr lpReserved2;
        public IntPtr hStdInput;
        public IntPtr hStdOutput;
        public IntPtr hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PROCESS_INFORMATION
    {
        public IntPtr hProcess;
        public IntPtr hThread;
        public uint dwProcessId;
        public uint dwThreadId;
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CreateProcess(
        string lpApplicationName,
        StringBuilder lpCommandLine,
        IntPtr lpProcessAttributes,
        IntPtr lpThreadAttributes,
        bool bInheritHandles,
        uint dwCreationFlags,
        IntPtr lpEnvironment,
        string lpCurrentDirectory,
        ref STARTUPINFO lpStartupInfo,
        out PROCESS_INFORMATION lpProcessInformation);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint WaitForMultipleObjects(
        uint nCount,
        IntPtr[] lpHandles,
        bool bWaitAll,
        uint dwMilliseconds);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint WaitForSingleObject(
        IntPtr hHandle,
        uint dwMilliseconds);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool TerminateProcess(
        IntPtr hProcess,
        uint uExitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

    private sealed class ChildProcess
    {
        public string Name { get; set; } = string.Empty;
        public int WorkTimeMs { get; set; }
        public PROCESS_INFORMATION ProcessInfo;
        public STARTUPINFO StartupInfo;
    }

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        if (args.Length > 0 && args[0].Equals("child", StringComparison.OrdinalIgnoreCase))
        {
            return RunChild(args);
        }

        return RunParent();
    }

    private static int RunParent()
    {
        Console.WriteLine($"[PARENT] Батьківський процес запущений. PID = {Process.GetCurrentProcess().Id}");

        string exePath = Process.GetCurrentProcess().MainModule!.FileName!;

        var first = new ChildProcess();
        var second = new ChildProcess();

        if (!StartChildProcess(first, exePath, "First", 7000))
        {
            return 1;
        }

        if (!StartChildProcess(second, exePath, "Second", 4000))
        {
            TerminateAndClose(first);
            return 1;
        }

        Console.WriteLine("[PARENT] Очікуємо, який процес завершиться першим...");

        IntPtr[] handles = { first.ProcessInfo.hProcess, second.ProcessInfo.hProcess };
        uint waitResult = WaitForMultipleObjects((uint)handles.Length, handles, false, INFINITE);

        ChildProcess restarted = new ChildProcess();
        bool restartedStarted = false;

        if (waitResult == WAIT_OBJECT_0)
        {
            Console.WriteLine("[PARENT] Першим завершився ПЕРШИЙ процес.");
            Console.WriteLine("[PARENT] За умовою потрібно завершити ДРУГИЙ і запустити ПЕРШИЙ заново.");

            CloseHandles(first);
            TerminateAndClose(second);

            restartedStarted = StartChildProcess(restarted, exePath, "First_Restarted", 5000);
        }
        else if (waitResult == WAIT_OBJECT_0 + 1)
        {
            Console.WriteLine("[PARENT] Першим завершився ДРУГИЙ процес.");
            Console.WriteLine("[PARENT] За умовою потрібно завершити ПЕРШИЙ і запустити ДРУГИЙ заново.");

            CloseHandles(second);
            TerminateAndClose(first);

            restartedStarted = StartChildProcess(restarted, exePath, "Second_Restarted", 5000);
        }
        else
        {
            Console.WriteLine($"[PARENT] Помилка очікування. Код WinAPI: {Marshal.GetLastWin32Error()}");
            TerminateAndClose(first);
            TerminateAndClose(second);
            return 1;
        }

        if (restartedStarted)
        {
            Console.WriteLine("[PARENT] Очікуємо завершення перезапущеного процесу...");
            WaitForSingleObject(restarted.ProcessInfo.hProcess, INFINITE);
            Console.WriteLine("[PARENT] Перезапущений процес завершився.");
            CloseHandles(restarted);
        }

        Console.WriteLine("[PARENT] Усі процеси завершені. Робота програми закінчена.");
        return 0;
    }

    private static int RunChild(string[] args)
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

    private static bool StartChildProcess(ChildProcess child, string exePath, string childName, int workTimeMs)
    {
        child.Name = childName;
        child.WorkTimeMs = workTimeMs;
        child.StartupInfo = new STARTUPINFO();
        child.StartupInfo.cb = (uint)Marshal.SizeOf<STARTUPINFO>();

        string command = $"\"{exePath}\" child {childName} {workTimeMs}";
        StringBuilder commandLine = new StringBuilder(command);

        bool result = CreateProcess(
            null,
            commandLine,
            IntPtr.Zero,
            IntPtr.Zero,
            false,
            CREATE_NEW_CONSOLE,
            IntPtr.Zero,
            null,
            ref child.StartupInfo,
            out child.ProcessInfo);

        if (!result)
        {
            Console.WriteLine($"[PARENT] Не вдалося створити процес {childName}. Код WinAPI: {Marshal.GetLastWin32Error()}");
            return false;
        }

        Console.WriteLine($"[PARENT] Створено процес {child.Name}. PID = {child.ProcessInfo.dwProcessId}, час роботи = {child.WorkTimeMs} мс");
        return true;
    }

    private static void TerminateAndClose(ChildProcess child)
    {
        if (child.ProcessInfo.hProcess != IntPtr.Zero)
        {
            Console.WriteLine($"[PARENT] Примусове завершення процесу {child.Name}. PID = {child.ProcessInfo.dwProcessId}");
            TerminateProcess(child.ProcessInfo.hProcess, 1);
            WaitForSingleObject(child.ProcessInfo.hProcess, INFINITE);
        }

        CloseHandles(child);
    }

    private static void CloseHandles(ChildProcess child)
    {
        if (child.ProcessInfo.hThread != IntPtr.Zero)
        {
            CloseHandle(child.ProcessInfo.hThread);
            child.ProcessInfo.hThread = IntPtr.Zero;
        }

        if (child.ProcessInfo.hProcess != IntPtr.Zero)
        {
            CloseHandle(child.ProcessInfo.hProcess);
            child.ProcessInfo.hProcess = IntPtr.Zero;
        }
    }
}
