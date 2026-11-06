namespace UTech.Domain.Common;

#pragma warning disable CA1716 // The documented domain contract names this type Error (M0-05).
public sealed record Error(string Code, string Message);
#pragma warning restore CA1716
