using Chabokyaar.Application.Abstractions;
using Chabokyaar.UI.ViewModels.Inventory;
using Chabokyaar.UI.Views.Inventory;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;

namespace Chabokyaar.UI.Services;

public sealed class InitialStockSession(IServiceProvider services)
{
    public LedgerSelection? LedgerOrigin { get; set; }
    public Guid BatchId { get; private set; } = Guid.NewGuid();
    public void StartNew() => BatchId = Guid.NewGuid();
    public Task<TResult> Query<TQuery, TResult>(TQuery query, CancellationToken token = default) =>
        services.GetRequiredService<IQueryHandler<TQuery, TResult>>().HandleAsync(query, token);
    public Task<TResult> Command<TCommand, TResult>(TCommand command, CancellationToken token = default) =>
        services.GetRequiredService<ICommandHandler<TCommand, TResult>>().HandleAsync(command, token);
    public bool Open(bool refreshOriginOnSuccess)
    {
        using var vm = new InitialStockBatchViewModel(this, services.GetRequiredService<IConfirmationService>(), refreshOriginOnSuccess);
        var window = new InitialStockBatchWindow { DataContext = vm, Owner = System.Windows.Application.Current.MainWindow };
        window.ShowDialog();
        return vm.HasCommitted;
    }
}
