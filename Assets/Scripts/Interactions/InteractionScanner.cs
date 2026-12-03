using UnityEngine;

public class InteractionScanner
{
    private const float LineOfSightSkin = 0.05f;

    private readonly Rigidbody2D owner;
    private readonly Collider2D[] hitBuffer = new Collider2D[16];
    private readonly RaycastHit2D[] losBuffer = new RaycastHit2D[8];
    private readonly ContactFilter2D interactFilter;
    private readonly ContactFilter2D blockFilter;

    public InteractionScanner(Rigidbody2D owner, LayerMask interactableLayers, LayerMask blockingLayers)
    {
        this.owner = owner;

        ContactFilter2D interact = new ContactFilter2D();
        interact.SetLayerMask(interactableLayers);
        interact.useTriggers = true;
        interactFilter = interact;

        ContactFilter2D block = new ContactFilter2D();
        block.SetLayerMask(blockingLayers);
        block.useTriggers = false;
        blockFilter = block;
    }

    public IInteractable FindNearest(PlayerInteraction player, float radius)
    {
        Vector2 pos = owner.transform.position;
        int count = Physics2D.OverlapCircle(pos, radius, interactFilter, hitBuffer);

        IInteractable nearest = null;
        float minDistance = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Collider2D col = hitBuffer[i];
            IInteractable interactable = col.GetComponentInParent<IInteractable>();
            if (interactable == null || !interactable.CanInteract(player))
                continue;

            Vector2 closest = col.ClosestPoint(pos);
            float distance = Vector2.Distance(pos, closest);
            if (distance >= minDistance)
                continue;

            if (!IsPathClear(pos, closest, interactable) && !IsPathClear(pos, col.bounds.center, interactable))
                continue;

            minDistance = distance;
            nearest = interactable;
        }

        return nearest;
    }

    private bool IsPathClear(Vector2 from, Vector2 to, IInteractable target)
    {
        Vector2 delta = to - from;
        float length = delta.magnitude - LineOfSightSkin;
        if (length <= 0f)
            return true;

        int hits = Physics2D.Raycast(from, delta.normalized, blockFilter, losBuffer, length);
        for (int i = 0; i < hits; i++)
        {
            Collider2D hit = losBuffer[i].collider;
            if (hit.attachedRigidbody == owner || hit.GetComponentInParent<IInteractable>() == target)
                continue;
            return false;
        }
        return true;
    }
}
