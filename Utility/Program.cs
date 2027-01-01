using Fiourp;
using System;

namespace Unnamed
{
    public static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            // Content/, Saves/ and the FMOD banks are loaded with paths relative to the working directory.
            // Launching from Finder, a shortcut or an IDE can start the game from any folder, so pin it to
            // the folder containing the game.
            Environment.CurrentDirectory = AppContext.BaseDirectory;

            // Confirm on the south button and cancel on the east one, even on Nintendo controllers.
            Input.MapControllersByPosition();

            using (var game = new Platformer())
            {
#if DEBUG
                if (args.Length >= 1 && args[0] != "run")
                {
                    Platformer.LevelArgument = args[0];
                    Console.WriteLine(args[0]);
                }
#endif

                game.Run();
            }
        }
    }
}
