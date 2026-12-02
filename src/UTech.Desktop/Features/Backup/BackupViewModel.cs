using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Features.Backup;
using UTech.Desktop.Resources;

namespace UTech.Desktop.Features.Backup;

public sealed partial class BackupViewModel(
    CreateBackupHandler handler,
    RestoreBackupHandler? restoreHandler = null) : ObservableObject
{
    private static readonly CompositeFormat BackupCreatedFormat =
        CompositeFormat.Parse(Strings.BackupCreated);
    private static readonly CompositeFormat BackupRestoredFormat =
        CompositeFormat.Parse(Strings.BackupRestored);
    private static readonly CompositeFormat BackupUsbCopiesCreatedFormat =
        CompositeFormat.Parse(Strings.BackupUsbCopiesCreated);
    private static readonly CompositeFormat BackupUsbCopyFailuresFormat =
        CompositeFormat.Parse(Strings.BackupUsbCopyFailures);

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _successMessage = string.Empty;

    [RelayCommand]
    private async Task CreateAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        try
        {
            var result = await handler.ExecuteAsync(CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            var backup = result.Value;
            SuccessMessage = string.Format(
                CultureInfo.CurrentCulture,
                BackupCreatedFormat,
                backup.CreatedAtUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture),
                backup.LocalPath);
            if (backup.RemovableCopiesCreated > 0)
            {
                SuccessMessage += Environment.NewLine + string.Format(
                    CultureInfo.CurrentCulture,
                    BackupUsbCopiesCreatedFormat,
                    backup.RemovableCopiesCreated);
            }
            else if (backup.RemovableDrivesDetected == 0)
            {
                SuccessMessage += Environment.NewLine + Strings.BackupNoUsbDetected;
            }

            if (backup.RemovableCopyFailures > 0)
            {
                ErrorMessage = string.Format(
                    CultureInfo.CurrentCulture,
                    BackupUsbCopyFailuresFormat,
                    backup.RemovableCopyFailures);
            }

            if (backup.RetentionWarning)
            {
                ErrorMessage = string.IsNullOrEmpty(ErrorMessage)
                    ? Strings.BackupRetentionWarning
                    : $"{ErrorMessage}{Environment.NewLine}{Strings.BackupRetentionWarning}";
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<bool> RestoreAsync(string backupPath)
    {
        if (IsBusy)
        {
            return false;
        }

        if (restoreHandler is null)
        {
            ErrorMessage = Strings.BackupRestoreUnavailable;
            return false;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        try
        {
            var result = await restoreHandler.ExecuteAsync(backupPath, CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return false;
            }

            SuccessMessage = string.Format(
                CultureInfo.CurrentCulture,
                BackupRestoredFormat,
                result.Value.RestoredPath,
                result.Value.SafetyBackupPath);
            return true;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void Clear()
    {
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
    }
}
