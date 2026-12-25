namespace Chabokyaar.Application.Common;

public sealed record AppError(string Code, string Message, string? ActionHint = null);
