namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>One row of <see cref="AccessMatrix"/>: the expected status for each <see cref="Who"/>.</summary>
internal sealed record EndpointAccess(string Method, string Path, string Answers)
{
    public bool ChangesData => Method != "GET";

    /// <summary>The address below the project, empty for the project itself.</summary>
    public string Tail => Path[AccessMatrix.Project.Length..];

    public int Expected(Who who) => int.Parse(Answers.Split(' ', StringSplitOptions.RemoveEmptyEntries)[(int)who]);

    public bool Allows(Who who) => Expected(who) is >= 200 and < 300;
}
