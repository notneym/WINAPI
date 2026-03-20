using System.Runtime.InteropServices;
using System.Text;

internal static class ChildProcessManager
{
    public static bool Start(ChildProcess child, string exePath, string childName, int workTimeMs)
    {
        child.Name = childName;
        child.WorkTimeMs = workTimeMs;
        child.StartupInfo = new NativeMethods.STARTUPINFO
        {
            cb = (uint)Marshal.SizeOf<NativeMethods.STARTUPINFO>()
        };

        string command = $"\"{exePath}\" child {childName} {workTimeMs}";
        StringBuilder commandLine = new(command);

        bool result = NativeMethods.CreateProcess(
            lpApplicationName: null,
            lpCommandLine: commandLine,
            lpProcessAttributes: IntPtr.Zero,
            lpThreadAttributes: IntPtr.Zero,
            bInheritHandles: false,
            dwCreationFlags: NativeMethods.CREATE_NEW_CONSOLE,
            lpEnvironment: IntPtr.Zero,
            lpCurrentDirectory: null,
            lpStartupInfo: ref child.StartupInfo,
            lpProcessInformation: out child.ProcessInfo);

        if (!result)
        {
            Console.WriteLine($"[PARENT] Не вдалося створити процес {childName}. Код WinAPI: {Marshal.GetLastWin32Error()}");
            return false;
        }

        Console.WriteLine($"[PARENT] Створено процес {child.Name}. PID = {child.ProcessInfo.dwProcessId}, час роботи = {child.WorkTimeMs} мс");
        return true;
    }

    public static void TerminateAndClose(ChildProcess child)
    {
        if (child.ProcessInfo.hProcess != IntPtr.Zero)
        {
            Console.WriteLine($"[PARENT] Примусове завершення процесу {child.Name}. PID = {child.ProcessInfo.dwProcessId}");
            NativeMethods.TerminateProcess(child.ProcessInfo.hProcess, 1);
            NativeMethods.WaitForSingleObject(child.ProcessInfo.hProcess, NativeMethods.INFINITE);
        }

        CloseHandles(child);
    }

    public static void CloseHandles(ChildProcess child)
    {
        if (child.ProcessInfo.hThread != IntPtr.Zero)
        {
            NativeMethods.CloseHandle(child.ProcessInfo.hThread);
            child.ProcessInfo.hThread = IntPtr.Zero;
        }

        if (child.ProcessInfo.hProcess != IntPtr.Zero)
        {
            NativeMethods.CloseHandle(child.ProcessInfo.hProcess);
            child.ProcessInfo.hProcess = IntPtr.Zero;
        }
    }
}