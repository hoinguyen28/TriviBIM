using System.Text;

namespace BimPlatform.API.Startup;

public static class PasswordInput
{
    /// <summary>The first line of standard input as UTF-8, or keys typed without showing them.</summary>
    public static string? Read()
    {
        if (!Console.IsInputRedirected)
            return ReadKeys();
        using var reader = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
        return reader.ReadLine();
    }

    private static string ReadKeys()
    {
        Console.Write("Password: ");
        var password = new StringBuilder();
        while (Console.ReadKey(intercept: true) is { Key: not ConsoleKey.Enter } key)
        {
            if (key.Key == ConsoleKey.Backspace)
                password.Length = Math.Max(0, password.Length - 1);
            else if (key.KeyChar != '\0')
                password.Append(key.KeyChar);
        }
        Console.WriteLine();
        return password.ToString();
    }
}
