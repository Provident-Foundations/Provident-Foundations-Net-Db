using NetDb.Example.Cli;
using Provident.Foundations.NetDb;
using Provident.Foundations.NetDb.Data;

namespace NetDb.Example;

internal class Program
{
    static async Task Main(string[] args)
    {
        ApplicationExecutor.PrintApplicationHeader();
        ApplicationExecutor.PrintMenu();

        bool canExit = false;

        Database? exampleDb = null;
        Database? customDb = null;
        NetDbConnection? exampleConn = null;
        NetDbConnection? customConn = null;

        do
        {
            char userChoice = ApplicationExecutor.GetMenuChoice();
            switch (userChoice)
            {
                case '1':
                    exampleDb = await ApplicationExecutor.PerformExampleDbCreationAsync();
                    if (exampleDb is not null)
                    {
                        NetDbConnection connection = new NetDbConnection("Data Source=" + exampleDb.FileName);
                        await ApplicationExecutor.EnterExampleDbManagementAsync(connection);

                        await connection.DisposeAsync();
                        await exampleDb.DisposeAsync();
                    }
                    break;

                case '2':
                    exampleConn = await ApplicationExecutor.PerformOpenDbAsync();
                    if (exampleConn is not null)
                    {
                        await ApplicationExecutor.EnterExampleDbManagementAsync(exampleConn);
                        await exampleConn.DisposeAsync();
                    }
                    break;

                case '3':
                    customDb = await ApplicationExecutor.PerformCustomDbCreationAsync();
                    if (customDb is not null)
                    {
                        NetDbConnection connection = new NetDbConnection("Data Source=" + customDb.FileName);
                        await ApplicationExecutor.EnterCustomDbManagementAsync(connection);

                        await connection.DisposeAsync();
                        await customDb.DisposeAsync();
                    }
                    break;

                case '4':
                    customConn = await ApplicationExecutor.PerformOpenDbAsync();
                    if (customConn is not null)
                    {
                        await ApplicationExecutor.EnterCustomDbManagementAsync(customConn);
                        await customConn.DisposeAsync();
                    }
                    break;

                case '5':
                    await ApplicationExecutor.NoOpAsync();
                    break;

                case 'X':
                    Console.WriteLine();
                    Console.WriteLine("Thank you for evaluating Provident Foundations' products.  Have a great, wonderful, and blessed day!");
                    Console.WriteLine();
                    canExit = true;
                    break;

            }

        } while (!canExit);

        if (exampleDb is not null)
        {
            await exampleDb.DisposeAsync();
        }

        if (customDb is not null)
        {
            await customDb.DisposeAsync();
        }

        if (exampleConn is not null)
        {
            await exampleConn.DisposeAsync();
        }

        if (customConn is not null)
        {
            await customConn.DisposeAsync();
        }

        GC.Collect();

    }
}
