namespace Chabokyaar.Application.Common;

public sealed record AppError(string Code, string Message, string? ActionHint = null);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);
