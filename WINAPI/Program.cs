using System.Text;

internal class Program
{
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        if (args.Length > 0 && args[0].Equals("child", StringComparison.OrdinalIgnoreCase))
        {
            return ChildProcessRunner.Run(args);
        }

        return ParentProcessRunner.Run();
    }
}