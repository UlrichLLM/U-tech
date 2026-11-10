using System.IO;

namespace UTech.Infrastructure.Persistence;

public sealed class WindowsRemovableDriveCatalog : IRemovableDriveCatalog
{
    public IReadOnlyList<string> GetReadyDriveRoots() =>
        DriveInfo.GetDrives()
            .Where(drive => drive.DriveType == DriveType.Removable && drive.IsReady)
            .Select(drive => drive.RootDirectory.FullName)
            .ToArray();
}
