using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Printing;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Printing;

public sealed class PrinterSettingsHandlerTests
{
    [Fact]
    public async Task Save_WhenOwnerProvidesValidSettings_PersistsSettings()
    {
        var store = new MemoryPrinterSettingsStore();
        var handler = CreateHandler(store, Role.Owner);
        var settings = new PrinterSettings("Thermal-80", 42, 19, 858);

        var result = await handler.SaveAsync(settings, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        store.Settings.ShouldBe(settings);
    }

    [Fact]
    public async Task Save_WhenSellerAttemptsConfiguration_IsForbidden()
    {
        var store = new MemoryPrinterSettingsStore();
        var handler = CreateHandler(store, Role.Seller);

        var result = await handler.SaveAsync(
            new PrinterSettings("Thermal-80", 42, 19, 858),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.Settings.ShouldBeNull();
    }

    [Theory]
    [InlineData(10, 19, 858)]
    [InlineData(42, -1, 858)]
    [InlineData(42, 19, 65001)]
    public async Task Save_WhenSettingsAreInvalid_RejectsWithoutPersisting(
        int columns,
        int escPosIndex,
        int dotNetCodePage)
    {
        var store = new MemoryPrinterSettingsStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.SaveAsync(
            new PrinterSettings("Thermal-80", columns, escPosIndex, dotNetCodePage),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Printing.InvalidSettings");
        store.Settings.ShouldBeNull();
    }

    private static PrinterSettingsHandler CreateHandler(
        IPrinterSettingsStore store,
        Role role)
    {
        var currentUser = new TestCurrentUser(role);
        return new PrinterSettingsHandler(
            store,
            new AuthorizationService(currentUser));
    }

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class MemoryPrinterSettingsStore : IPrinterSettingsStore
    {
        public PrinterSettings? Settings { get; private set; }

        public Task<PrinterSettings> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Settings ?? new PrinterSettings(null, 42, 19, 858));

        public Task SaveAsync(PrinterSettings settings, CancellationToken cancellationToken)
        {
            Settings = settings;
            return Task.CompletedTask;
        }
    }
}
