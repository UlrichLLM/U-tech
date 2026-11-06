using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Invoices;
using UTech.Desktop.Features.Invoices;
using UTech.Domain.Identity;

namespace UTech.Desktop.Tests.Invoices;

public sealed class ShopLogoViewModelTests
{
    [Fact]
    public async Task SaveLogo_DisablesSelectionUntilPersistenceCompletes()
    {
        var store = new DelayedShopLogoStore();
        var viewModel = CreateViewModel(store);
        var saveTask = viewModel.SaveLogoAsync([137, 80, 78, 71, 13, 10, 26, 10]);

        await store.SaveStarted.Task;
        Assert.True(viewModel.IsBusy);
        Assert.False(viewModel.CanChooseLogo);
        Assert.False(viewModel.CanRemoveLogo);

        store.CompleteSave();
        await saveTask;

        Assert.True(viewModel.HasLogo);
        Assert.True(viewModel.CanChooseLogo);
        Assert.True(viewModel.CanRemoveLogo);
        Assert.Empty(viewModel.ErrorMessage);

        await viewModel.RemoveCommand.ExecuteAsync(null);

        Assert.False(viewModel.HasLogo);
        Assert.False(viewModel.CanRemoveLogo);
    }

    private static ShopLogoViewModel CreateViewModel(IShopLogoStore store) =>
        new(new ShopLogoHandler(store, new AuthorizationService(new OwnerCurrentUser())));

    private sealed class DelayedShopLogoStore : IShopLogoStore
    {
        private readonly TaskCompletionSource _saveCompletion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource SaveStarted { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<byte[]?> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult<byte[]?>(null);

        public async Task SaveAsync(byte[]? logoBytes, CancellationToken cancellationToken)
        {
            SaveStarted.TrySetResult();
            await _saveCompletion.Task.WaitAsync(cancellationToken);
        }

        public void CompleteSave() => _saveCompletion.TrySetResult();
    }

    private sealed class OwnerCurrentUser : ICurrentUser
    {
        public long Id => 42;

        public Role Role => Role.Owner;

        public bool MustChangePassword => false;
    }
}
