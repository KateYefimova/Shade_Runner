using UnityEngine;

public abstract class DoorController : MonoBehaviour, IDoorController
{
    [SerializeField] private DoorInteractable[] controlledDoors;

    public abstract string Requirement { get; }

    protected virtual bool ActiveOnStart => false;

    protected virtual void Awake()
    {
        foreach (DoorInteractable door in controlledDoors)
            door.AddController(this, ActiveOnStart);
    }

    protected void SetDoorsActive(bool active)
    {
        foreach (DoorInteractable door in controlledDoors)
            door.SetControllerActive(this, active);
    }

    protected virtual void OnDrawGizmosSelected()
    {
        if (controlledDoors == null)
            return;

        Gizmos.color = Color.green;
        foreach (DoorInteractable door in controlledDoors)
        {
            if (door != null)
                Gizmos.DrawLine(transform.position, door.transform.position);
        }
    }
}
