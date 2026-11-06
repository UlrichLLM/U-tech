namespace UTech.Domain.Identity;

public sealed record PasswordHash(string Hash, string Salt, int Iterations);
