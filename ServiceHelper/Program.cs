using System.Diagnostics;
using System.IO;

class Program
{
    static void Main(string[] args)
    {
        string exePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "KertzService2F.exe");

        if (args.Length > 0 && args[0] == "uninstall")
        {
            RunSC("stop KertzService2F");
            RunSC("delete KertzService2F");
        }
        else
        {
            RunSC($"create KertzService2F binPath= \"{exePath}\" start= auto");
            RunSC("start KertzService2F");
        }
    }

    static void RunSC(string args)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "sc",
            Arguments = args,
            UseShellExecute = false,
            CreateNoWindow = true
        })?.WaitForExit();
    }
}
