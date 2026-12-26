// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives.Showcase.Levels;

namespace EricksonLopez.DomainPrimitives.Showcase;

/// <summary>
/// Provides the entry point and dual-mode execution coordinator for the DomainPrimitives Showcase.
/// </summary>
public static class Program
{
    private static readonly ILevel[] Levels =
    [
        new Level00_Conceptual(),
        new Level01_QuickStart(),
        new Level02_Configuration(),
        new Level03_RealWorldUseCases(),
        new Level04_AdvancedIntegration(),
        new Level05_Processing(),
        new Level06_ErrorHandling(),
        new Level07_Scalability(),
        new Level08_Customization(),
        new Level09_Extensions(),
        new Level10_EnterpriseArchitecture(),
        new Level11_ComprehensiveApiCoverage(),
    ];

    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        bool runAll = args.Length > 0 &&
                      (string.Equals(args[0], "--all", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(args[0], "-a", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(args[0], "all", StringComparison.OrdinalIgnoreCase));

        if (runAll)
        {
            return await RunAllLevelsAsync();
        }

        if (Console.IsInputRedirected)
        {
            return await RunAllLevelsAsync();
        }

        while (true)
        {
            if (!Console.IsOutputRedirected)
            {
                Console.Clear();
            }

            PrintHeader();
            Console.WriteLine(" Select a pedagogical level to execute:");
            Console.WriteLine(" -----------------------------------------------------------------------------");
            foreach (var level in Levels)
            {
                Console.WriteLine($" [{level.LevelNumber,2}] Level {level.LevelNumber:D2} - {level.Title}");
            }
            Console.WriteLine(" [ A] Run ALL levels sequentially");
            Console.WriteLine(" [ Q] Quit");
            Console.WriteLine(" -----------------------------------------------------------------------------");
            Console.Write(" Enter an option: ");

            string? input = Console.ReadLine()?.Trim().ToUpperInvariant();
            if (input is null or "Q")
            {
                break;
            }

            try
            {
                if (input == "A")
                {
                    int code = await RunAllLevelsAsync();
                    if (code != 0)
                    {
                        return code;
                    }
                }
                else if (int.TryParse(input, out int selected) && selected >= 0 && selected < Levels.Length)
                {
                    await Levels[selected].RunAsync();
                }
                else
                {
                    Console.WriteLine("Invalid option. Please try again.");
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n[ERROR]: {ex.Message}");
                Console.ResetColor();
            }

            if (Console.IsInputRedirected)
            {
                break;
            }

            Console.WriteLine("\nPress ENTER to continue...");
            if (Console.ReadLine() is null)
            {
                break;
            }
        }

        return 0;
    }

    private static async Task<int> RunAllLevelsAsync()
    {
        var totalSw = Stopwatch.StartNew();
        PrintHeader();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(" >> RUNNING FULL DOMAIN PRIMITIVES SHOWCASE (LEVELS 00 THROUGH 11) <<\n");
        Console.ResetColor();

        try
        {
            foreach (var level in Levels)
            {
                var levelSw = Stopwatch.StartNew();
                await level.RunAsync();
                levelSw.Stop();
                Console.WriteLine($"   [Timing] Level {level.LevelNumber:D2} finished in {levelSw.Elapsed.TotalMilliseconds:F2} ms");
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"\n[FATAL ERROR]: Showcase execution aborted: {ex}");
            Console.ResetColor();
            return 1;
        }

        totalSw.Stop();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("================================================================================");
        Console.WriteLine($" [OK] DOMAIN PRIMITIVES SHOWCASE COMPLETED in {totalSw.Elapsed.TotalMilliseconds:F2} ms");
        Console.WriteLine("================================================================================\n");
        Console.ResetColor();
        return 0;
    }

    private static void PrintHeader()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(@"
+==============================================================================+
|              ERICKSONLOPEZ.DOMAINPRIMITIVES - OFFICIAL SHOWCASE              |
|            Executable Reference Implementation & Progressive API Guide       |
+==============================================================================+");
        Console.ResetColor();
    }
}
