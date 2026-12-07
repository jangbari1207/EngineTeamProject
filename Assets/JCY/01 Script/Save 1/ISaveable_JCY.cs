public interface ISaveable_JCY
{
    string SaveId { get; }

    int RestoreOrder { get; }

    string CaptureState();

    void RestoreState(string json);
}

public static class SaveOrder_JCY
{
    public const int Inventory = -100;
    public const int Quest = 0;
    public const int WorldObject = 100;
    public const int AfterWorldObject = 150;
    public const int Player = 200;
}
