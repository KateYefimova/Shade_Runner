using System.Collections.Generic;

public class DataPickup : Pickup
{
    private static readonly List<DataPickup> all = new List<DataPickup>();

    public static int Total => all.Count;

    public static int Found
    {
        get
        {
            int count = 0;
            foreach (DataPickup pickup in all)
                if (pickup.IsCollected) count++;
            return count;
        }
    }

    private void OnEnable() => all.Add(this);

    private void OnDisable() => all.Remove(this);
}
