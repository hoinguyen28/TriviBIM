using System.Text;
using BimPlatform.Application.Accounts.Commands.CreateUser;
using BimPlatform.Domain.Exceptions;
using FluentValidation;
using MediatR;

namespace BimPlatform.API.Startup;

/// <summary>
/// "create-admin --username name". The password comes from standard input, because arguments are visible
/// in the process list and in the shell history.
/// </summary>
public static class CreateAdminCommand
{
    private const string Name = "create-admin";
    private const string Usage = "Usage: create-admin --username <name>   (the password is read from standard input)";

    public static bool IsRequested(string[] args) => args is [Name, ..];

    public static async Task<int> RunAsync(string[] args, IServiceProvider services)
    {
        // Arguments are not repeated in messages: one of them could be a password.
        if (args is not [Name, "--username", var username])
            return Fail(Usage);

        string? password;
        try
        {
            password = PasswordInput.Read();
        }
        catch (DecoderFallbackException)
        {
            return Fail("The password on standard input must be UTF-8.");
        }

        var command = new CreateUserCommand(username, username, password, IsAdmin: true);
        using var scope = services.CreateScope();
        // Checked before the migration, so that a refused command leaves an empty database empty.
        var check = await scope.ServiceProvider.GetRequiredService<IValidator<CreateUserCommand>>().ValidateAsync(command);
        if (!check.IsValid)
            return Fail(string.Join(Environment.NewLine, check.Errors.Select(e => e.ErrorMessage)));

        await DatabaseStartup.MigrateAsync(services);
        try
        {
            await scope.ServiceProvider.GetRequiredService<IMediator>().Send(command);
        }
        catch (UsernameTakenException ex)
        {
            return Fail(ex.Message);
        }
        Console.WriteLine("The administrator was created.");
        return 0;
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }
}
