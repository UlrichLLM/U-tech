namespace UTech.Application.Features.Identity;

public sealed record ResetUserPasswordCommand(long UserId, string TemporaryPassword);
