namespace Chabokyaar.UI.Services;

public interface IInteractionService : IConfirmationService
{
    Task<InteractionResult<TResult>> ShowModalAsync<TViewModel, TResult>(
        string title, Func<Action<TResult>, TViewModel> createViewModel) where TViewModel : class;

    Task<InteractionResult<TResult>> ShowDrawerAsync<TViewModel, TResult>(
        string title, Func<Action<TResult>, TViewModel> createViewModel) where TViewModel : class;
}

public sealed record InteractionResult<TResult>(bool IsAccepted, TResult? Value);
