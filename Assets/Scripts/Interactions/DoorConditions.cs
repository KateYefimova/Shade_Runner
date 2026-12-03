using System.Collections.Generic;

public class DoorConditions
{
    private readonly List<IDoorController> controllers = new List<IDoorController>();
    private readonly HashSet<IDoorController> active = new HashSet<IDoorController>();
    private readonly HashSet<IDoorController> activeAtStart = new HashSet<IDoorController>();

    public bool Any => controllers.Count > 0;
    public bool AllMet => active.Count == controllers.Count;
    public bool AllMetAtStart => activeAtStart.Count == controllers.Count;

    public bool Add(IDoorController controller, bool activeOnStart)
    {
        if (controllers.Contains(controller))
            return false;

        controllers.Add(controller);
        if (activeOnStart)
        {
            active.Add(controller);
            activeAtStart.Add(controller);
        }
        return true;
    }

    public void Set(IDoorController controller, bool isActive)
    {
        if (isActive)
            active.Add(controller);
        else
            active.Remove(controller);
    }

    public IDoorController FirstUnmet()
    {
        foreach (IDoorController controller in controllers)
            if (!active.Contains(controller))
                return controller;
        return null;
    }

    public void Reset()
    {
        active.Clear();
        active.UnionWith(activeAtStart);
    }
}
