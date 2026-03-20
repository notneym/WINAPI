internal sealed class ChildProcess
{
    public string Name { get; set; } = string.Empty;
    public int WorkTimeMs { get; set; }

    public NativeMethods.PROCESS_INFORMATION ProcessInfo;
    public NativeMethods.STARTUPINFO StartupInfo;
}