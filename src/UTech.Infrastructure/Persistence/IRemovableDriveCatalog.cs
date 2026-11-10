namespace UTech.Infrastructure.Persistence;

public interface IRemovableDriveCatalog
{
    public IReadOnlyList<string> GetReadyDriveRoots();
}
