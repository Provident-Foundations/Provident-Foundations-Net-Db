using Provident.Foundations.IO;

namespace NetDb.Example.Cli;

/// <summary>
/// Provides the method and functions for general I/O operations.
/// </summary>
internal static class IoProvider
{
    public static void PromptUserInLine(string message)
    {
        if (!message.EndsWith(' '))
        {
            message += ' ';
        }

        Console.WriteLine();
        Console.Write(message);
    }

    public static string? GetUserPathAndFileNameInput(bool checkIfExists)
    {
        string? fileName = null;
        bool complete = false;

        do
        {
            fileName = Console.ReadLine();
            if (string.IsNullOrEmpty(fileName))
            {
                complete = true;
            }
            else if (checkIfExists)
            {
                if (!File.Exists(fileName))
                {
                    Console.WriteLine();
                    Console.WriteLine($"The file '{fileName}' does not exist.  Please try again.");
                    Console.WriteLine();
                    fileName = null;
                }
                else
                {
                    complete = true;
                }
            }
            else
            {
                complete = true;
            }
        } while (!complete);

        return fileName;
    }
    public static void RemoveExisting(string fileName)
    {
        if (SafeIO.FileExists(fileName))
        {
            SafeIO.DeleteFile(fileName);
        }
    }
}
