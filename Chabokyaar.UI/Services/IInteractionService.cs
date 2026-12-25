namespace Chabokyaar.UI.Services;

public interface IInteractionService : IConfirmationService
{
    Task<InteractionResult<TResult>> ShowModalAsync<TViewModel, TResult>(
        string title, Func<Action<TResult>, TViewModel> createViewModel,
        InteractionContentLayout layout = InteractionContentLayout.Standard) where TViewModel : class;

    Task<InteractionResult<TResult>> ShowDrawerAsync<TViewModel, TResult>(
        string title, Func<Action<TResult>, TViewModel> createViewModel,
        InteractionContentLayout layout = InteractionContentLayout.Standard) where TViewModel : class;
}

public enum InteractionContentLayout
{
    Standard,
    FormShell
}

public sealed record InteractionResult<TResult>(bool IsAccepted, TResult? Value);
