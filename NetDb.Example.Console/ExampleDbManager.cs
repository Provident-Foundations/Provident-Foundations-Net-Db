using Provident.Foundations.NetDb.Data;

namespace NetDb.Example.Cli;

/// <summary>
/// Provides the functions and methods for working with the example database.
/// </summary>
internal static class ExampleDbManager
{
    public static async Task ExecuteAsync(NetDbConnection connection)
    {
        bool exit = false;
        do
        {
            PrintMenu();
            char userSelection = GetChoice();
            exit = ProcessSelection(userSelection);
        } while (!exit);
    }

    private static void PrintMenu()
    {
        Console.WriteLine();
        Console.WriteLine("  +-------------------------------+");
        Console.WriteLine("  | Example DB Command Options:   |");
        Console.WriteLine("  +-------------------------------+");
        Console.WriteLine("  | 1. Create A Person            |");
        Console.WriteLine("  | 2. Query Persons Table.       |");
        Console.WriteLine("  | 3. Create A User              |");
        Console.WriteLine("  | 4. Query the Users Table      |");
        Console.WriteLine("  | 5. Export the database to XML.|");
        Console.WriteLine("  |                               |");
        Console.WriteLine("  +-------------------------------+");
        Console.WriteLine("  | 6 or X. Close and Exit.       |");
        Console.WriteLine("  +-------------------------------+");
    }
    private static char GetChoice()
    {
        char userChar = '\0';
        Console.WriteLine();
        Console.Write("Enter the selection: ");
        bool exit = true;
        do
        {
            ConsoleKeyInfo selection = Console.ReadKey();
            switch (selection.Key)
            {
                case ConsoleKey.D1:
                    userChar = '1';
                    break;

                case ConsoleKey.D2:
                    userChar = '2';
                    break;

                case ConsoleKey.D3:
                    userChar = '3';
                    break;

                case ConsoleKey.D4:
                    userChar = '4';
                    break;

                case ConsoleKey.D5:
                    userChar = '5';
                    break;

                case ConsoleKey.D6:
                case ConsoleKey.X:
                    userChar = 'X';
                    break;

                default:
                    exit = false;
                    Console.WriteLine();
                    Console.WriteLine("Invalid selection.");
                    Console.WriteLine();
                    PrintMenu();
                    break;
            }
        } while (!exit);
        return userChar;
    }

    private static bool ProcessSelection(char userSelection)
    {
        bool exit = false;
        switch (userSelection)
        {
            case '1':
                break;

            case '2':
                break;

            case '3':
                break;

            case '4':
                break;

            case '5':
                break;

            case 'X':
                exit = true;
                break;
        }
        return exit;
    }
}
