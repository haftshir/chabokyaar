namespace Chabokyaar.UI.Services;

public interface INavigationAware
{
    Task OnNavigatedToAsync() => Task.CompletedTask;
    Task OnNavigatedFromAsync() => Task.CompletedTask;
}

public interface INavigationAware<in TIntent> : INavigationAware
{
    Task ApplyNavigationIntentAsync(TIntent intent);
}
