using Provident.Foundations.IO;
using Provident.Foundations.NetDb;
using Provident.Foundations.NetDb.Data;

namespace NetDb.Example.Cli;

/// <summary>
/// Provides the static methods and functions for the top-level of the console application execution.
/// </summary>
public static class ApplicationExecutor
{
    /// <summary>
    /// Prints the application header.
    /// </summary>
    public static void PrintApplicationHeader()
    {
        Console.WriteLine();
        Console.WriteLine("NetDB Example Command Line Interface");
        Console.WriteLine("Version 11.98.0.0");
        Console.WriteLine("Copyright (C) 2026 by Provident Foundations.  All rights reserved.");
        Console.WriteLine();
    }

    /// <summary>
    /// Prints the main menu on the console.
    /// </summary>
    public static void PrintMenu()
    {
        Console.WriteLine("  +-------------------------------+");
        Console.WriteLine("  | Command Options:              |");
        Console.WriteLine("  +-------------------------------+");
        Console.WriteLine("  | 1. Create Example Database.   |");
        Console.WriteLine("  | 2. Open Example Database.     |");
        Console.WriteLine("  | 3. Create Custom Database.    |");
        Console.WriteLine("  | 4. Open Custom Database.      |");
        Console.WriteLine("  | 5. Export a database to XML.  |");
        Console.WriteLine("  |                               |");
        Console.WriteLine("  +-------------------------------+");
        Console.WriteLine("  | 6 or X. Exit the application. |");
        Console.WriteLine("  +-------------------------------+");
    }

    /// <summary>
    /// Collects the user choice from the main menu.
    /// </summary>
    /// <returns>
    /// A <see cref="char"/> containing the user's selection.
    /// </returns>
    public static char GetMenuChoice()
    {
        Console.WriteLine();
        Console.Write("Enter your choice: ");

        char returnChar = '\0';
        bool canReturn = false;
        do
        {
            ConsoleKeyInfo selectedOptions = Console.ReadKey();
            switch (selectedOptions.Key)
            {
                case ConsoleKey.D1:
                    returnChar = '1';
                    break;

                case ConsoleKey.D2:
                    returnChar = '2';
                    break;

                case ConsoleKey.D3:
                    returnChar = '3';
                    break;

                case ConsoleKey.D4:
                    returnChar = '4';
                    break;

                case ConsoleKey.D5:
                    returnChar = '5';
                    break;

                case ConsoleKey.D6:
                case ConsoleKey.X:
                    returnChar = 'X';
                    break;

                default:
                    returnChar = '\0';
                    break;
            }
            canReturn = (returnChar != '\0');
            if (!canReturn)
            {
                Console.WriteLine();
                Console.WriteLine("Invalid Selection.  Try again.");
                Console.WriteLine();
                PrintMenu();
                Console.WriteLine();
                Console.WriteLine("Enter your choice: ");

            }

        } while (!canReturn);
        return returnChar;
    }

    /// <summary>
    /// Prompts the user for a new file name, and creates a new example database.
    /// </summary>
    /// <returns>
    /// A .NetDB <see cref="Database"/> instance, if successful; otherwise, returns <b>null</b>.
    /// </returns>
    public static async Task<Database?> PerformExampleDbCreationAsync()
    {
        Database? exampleDb = null;

        IoProvider.PromptUserInLine("Enter the new file name for the example database: ");
        string? fileName = IoProvider.GetUserPathAndFileNameInput(false);

        if (fileName is null)
        {
            Console.WriteLine();
            Console.WriteLine(" No file name entered, cancelling operation.");
            Console.WriteLine();
        }
        else
        {
            IoProvider.RemoveExisting(fileName);
            exampleDb = new Database(fileName);

            try
            {
                await exampleDb.ExecuteAsync(DatabaseGenerationScript.SQL).ConfigureAwait(false);
                await exampleDb.CheckpointAsync().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Console.WriteLine();
                Console.WriteLine($"ERROR: {ex.Message}");
                Console.WriteLine();
                exampleDb.Dispose();
                exampleDb = null;
            }
        }
        return exampleDb;
    }

    /// <summary>
    /// Prompts the user for a new file name, and opens the specified database.
    /// </summary>
    /// <returns>
    /// A .NetDB ADO <see cref="NetDbConnection"/> instance, if successful; otherwise, returns <b>null</b>.
    /// </returns>
    public static async Task<NetDbConnection?> PerformOpenDbAsync()
    {
        NetDbConnection? newConnection = null;

        IoProvider.PromptUserInLine("Enter the file name of the database to open: ");
        string? fileName = IoProvider.GetUserPathAndFileNameInput(false);

        if (fileName is null)
        {
            Console.WriteLine();
            Console.WriteLine(" No file name entered, cancelling operation.");
            Console.WriteLine();
        }
        else
        {
            if (SafeIO.FileExists(fileName))
            {
                try
                {
                    newConnection = new NetDbConnection("Data Source=" + fileName);
                    await newConnection.OpenAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    Console.WriteLine();
                    Console.WriteLine($"ERROR: {ex.Message}");
                    Console.WriteLine();
                    newConnection?.Dispose();
                    newConnection = null;
                }
            }
            else
            {
                Console.WriteLine();
                Console.WriteLine($"ERROR: The file you specified does not exist.");
                Console.WriteLine();
            }
        }
        return newConnection;

    }


    /// <summary>
    /// Prompts the user for a new file name, and creates a new custom, empty database.
    /// </summary>
    /// <returns>
    /// A .NetDB <see cref="Database"/> instance, if successful; otherwise, returns <b>null</b>.
    /// </returns>
    public static async Task<Database?> PerformCustomDbCreationAsync()
    {
        Database? exampleDb = null;

        IoProvider.PromptUserInLine("Enter the new file name for the new database: ");
        string? fileName = IoProvider.GetUserPathAndFileNameInput(false);

        if (fileName is null)
        {
            Console.WriteLine();
            Console.WriteLine(" No file name entered, cancelling operation.");
            Console.WriteLine();
        }
        else
        {
            IoProvider.RemoveExisting(fileName);
            exampleDb = new Database(fileName);
            await exampleDb.CheckpointAsync();
        }

        return exampleDb;
    }

    public static Task NoOpAsync()
    {
        Console.WriteLine();
        Console.WriteLine(" -- Not yet implemented --");
        Console.WriteLine();
        return Task.CompletedTask;
    }

    public static async Task EnterExampleDbManagementAsync(NetDbConnection exampleConn)
    {
        await ExampleDbManager.ExecuteAsync(exampleConn).ConfigureAwait(false);
    }
    public static async Task EnterCustomDbManagementAsync(NetDbConnection customConn)
    {

    }

}
