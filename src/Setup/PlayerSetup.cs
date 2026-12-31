#if !TEST
using System;
using System.IO;

// Lives in DoNotFeedTheAccess\Setup inside the game folder. The installer runs it.
// After unpacking the ZIP by hand, the player starts it.
internal static class PlayerSetup {
    static int Usage() {
        Console.WriteLine("Do Not Feed the Access for Do Not Feed the Monkeys, Windows game build 4480036");
        Console.WriteLine("Prepare.exe install    add the mod to the game in this folder");
        Console.WriteLine("Prepare.exe uninstall  put the original game files back");
        Console.WriteLine("Prepare.exe status     check the game and the mod");
        Console.WriteLine("A game folder can follow the command. Without a command it installs.");
        return 2;
    }
    public static int Main(string[] args) {
        string action=args.Length==0?"install":args[0];
        if(args.Length>2 || (action!="install" && action!="uninstall" && action!="status"))return Usage();
        int result=0;
        try {
            var folder=new GameFolder(args.Length==2?args[1]:Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"..\.."));
            if(action=="install")folder.Install();
            else if(action=="uninstall")folder.Remove();
            else folder.Status();
        } catch(Exception e) {
            Console.Error.WriteLine("Do Not Feed the Access could not continue. "+e.Message);
            result=1;
        }
        // Started from Explorer, the window would close before it can be read.
        if(args.Length==0 && !Console.IsInputRedirected && !Console.IsOutputRedirected) {
            Console.WriteLine("Press Enter to close.");
            Console.ReadLine();
        }
        return result;
    }
}
#endif
