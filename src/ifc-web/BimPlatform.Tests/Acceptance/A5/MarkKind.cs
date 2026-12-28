namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>What happens at a mark while the gate is closed. The names have four letters because the trigger cuts them off.</summary>
internal enum MarkKind
{
    /// <summary>The server goes on.</summary>
    Pass,

    /// <summary>The server waits in the middle of the reading.</summary>
    Stop,

    /// <summary>The database refuses the row with <see cref="ReadingGate.DatabaseText"/>.</summary>
    Fail,
}
