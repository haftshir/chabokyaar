namespace Chabokyaar.UI.Abstractions;

/// <summary>
/// سازگاری یکپارچه با قراردادهای CQRS در Chabokyaar.Application.Abstractions.
/// همچنین قابل استفاده مستقل در ViewModelهای پوسته.
/// </summary>
public interface IQueryHandler<in TQuery, TResult> : Chabokyaar.Application.Abstractions.IQueryHandler<TQuery, TResult>;

public interface ICommandHandler<in TCommand, TResult> : Chabokyaar.Application.Abstractions.ICommandHandler<TCommand, TResult>;
