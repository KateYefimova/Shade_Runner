using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Camera))]
public class CameraFlyby : MonoBehaviour
{
    [SerializeField] private float moveTime = 1.3f;
    [SerializeField] private float overviewHold = 1.5f;
    [SerializeField] private float exitHold = 1.2f;
    [SerializeField] private float exitViewSize = 4f;
    [SerializeField] private float overviewMargin = 1f;

    private Camera cam;
    private CameraFollow follow;
    private GameManager game;
    private bool skipped;

    private bool Interrupted => skipped || game.Model.State != GameState.Intro;

    private void Start()
    {
        cam = GetComponent<Camera>();
        follow = GetComponent<CameraFollow>();
        game = GameManager.Instance;

        PlayerStatus player = FindFirstObjectByType<PlayerStatus>();
        ExitZone exit = FindFirstObjectByType<ExitZone>();

        if (game == null || player == null || !cam.orthographic || !game.BeginIntro())
        {
            enabled = false;
            return;
        }

        StartCoroutine(Fly(player.transform, exit));
    }

    private void Update()
    {
        if (game == null || game.Model.State != GameState.Intro) return;

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        if ((kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) ||
            (mouse != null && mouse.leftButton.wasPressedThisFrame))
            skipped = true;
    }

    private IEnumerator Fly(Transform player, ExitZone exit)
    {
        if (follow != null) follow.enabled = false;

        float startSize = cam.orthographicSize;
        transform.position = Flat(player.position);
        yield return null;

        Bounds level = LevelBounds(player.position, exit);
        float overviewSize = Mathf.Max(level.extents.y, level.extents.x / cam.aspect) + overviewMargin;

        yield return MoveTo(level.center, overviewSize);
        yield return Hold(overviewHold);

        if (exit != null)
        {
            Collider2D area = exit.GetComponent<Collider2D>();
            yield return MoveTo(area != null ? area.bounds.center : exit.transform.position, exitViewSize);
            yield return Hold(exitHold);
        }

        yield return MoveTo(player.position, startSize);

        cam.orthographicSize = startSize;
        transform.position = Flat(player.position);
        if (follow != null) follow.enabled = true;
        game.EndIntro();
        enabled = false;
    }

    private IEnumerator MoveTo(Vector3 target, float size)
    {
        Vector3 from = transform.position;
        float fromSize = cam.orthographicSize;
        target = Flat(target);

        for (float time = 0f; time < moveTime && !Interrupted; time += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            float k = Mathf.SmoothStep(0f, 1f, time / moveTime);
            transform.position = Vector3.Lerp(from, target, k);
            cam.orthographicSize = Mathf.Lerp(fromSize, size, k);
            yield return null;
        }

        if (Interrupted) yield break;
        transform.position = target;
        cam.orthographicSize = size;
    }

    private IEnumerator Hold(float duration)
    {
        for (float time = 0f; time < duration && !Interrupted; time += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            yield return null;
    }

    private Vector3 Flat(Vector3 position) => new Vector3(position.x, position.y, transform.position.z);

    private static Bounds LevelBounds(Vector3 player, ExitZone exit)
    {
        var bounds = new Bounds(player, Vector3.zero);
        if (exit != null) bounds.Encapsulate(exit.transform.position);

        GameObject floorObject = GameObject.Find("Floor");
        Tilemap floor = floorObject != null ? floorObject.GetComponent<Tilemap>() : null;
        if (floor != null)
        {
            floor.CompressBounds();
            Bounds local = floor.localBounds;
            bounds.Encapsulate(floor.transform.TransformPoint(local.min));
            bounds.Encapsulate(floor.transform.TransformPoint(local.max));
        }
        return bounds;
    }
}
