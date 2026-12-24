using System;

namespace Unnamed
{
    public static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            using (var game = new Platformer())
            {
#if DEBUG
                if (args.Length >= 1 && args[0] != "run")
                {
                    Platformer.LevelArgument = args[0];
                    Console.WriteLine(args[0]);
                }

                /*if(!(Environment.CurrentDirectory.EndsWith("Debug/net8.0") || Environment.CurrentDirectory.EndsWith("Debug\\net8.0")))
                    Environment.CurrentDirectory = Environment.CurrentDirectory + "/bin/x64/Debug/net8.0";*/
#endif
                //Environment.CurrentDirectory = AppDomain.CurrentDomain.BaseDirectory;

                game.Run();
            }
        }
    }
}
