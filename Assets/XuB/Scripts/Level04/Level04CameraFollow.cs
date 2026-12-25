using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Smooth camera follow + parallax background driver for Level 4 main map and fixed arena framing for B04.
/// </summary>
public class Level04CameraFollow : MonoBehaviour
{
    public Transform target;
    public bool fixedArenaMode;
    public Vector2 fixedCenter = new Vector2(0f, 4.2f);
    public Vector2 followOffset = new Vector2(1.4f, 1.3f);
    public float smoothSpeed = 7.5f;
    public Rect worldBounds = new Rect(-4f, -6f, 128f, 28f);

    [Header("Optional Parallax Layers")]
    public Transform farBackground;
    public Transform midBackground;
    public float farParallaxFactor = 0.85f;
    public float midParallaxFactor = 0.55f;

    public static readonly Vector2 ReferenceSize = new Vector2(1920f, 1080f);
    private Camera cam;
    private Camera borderClear;
    private int screenWidth, screenHeight;

    private void FitViewport()
    {
        if (!cam || Screen.width < 1 || Screen.height < 1) return;
        if (screenWidth == Screen.width && screenHeight == Screen.height) return;
        screenWidth = Screen.width;
        screenHeight = Screen.height;
        float aspect = ReferenceSize.x / ReferenceSize.y;
        float relative = (float)screenWidth / screenHeight / aspect;
        float width = Mathf.Min(1f, 1f / relative);
        float height = Mathf.Min(1f, relative);
        cam.rect = new Rect((1f - width) * 0.5f, (1f - height) * 0.5f, width, height);
        cam.aspect = aspect;

        // Clear the whole back buffer first so resizing never leaves stale pixels in the bars.
        bool bars = width < 1f || height < 1f;
        if (bars && !borderClear)
        {
            borderClear = new GameObject("Letterbox Clear").AddComponent<Camera>();
            borderClear.transform.SetParent(transform, false);
            borderClear.depth = cam.depth - 1f;
            borderClear.clearFlags = CameraClearFlags.SolidColor;
            borderClear.backgroundColor = Color.black;
            borderClear.cullingMask = 0;
            borderClear.useOcclusionCulling = false;
            borderClear.allowHDR = false;
            borderClear.allowMSAA = false;
        }
        if (borderClear) borderClear.enabled = bars;
    }
    private Vector3 initialBgAnchor;
    private bool anchorSet;

    private void Awake()
    {
        // The two fence posts in this scene block enemies only. Never edit the team layer matrix.
        foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var hitbox in root.GetComponentsInChildren<Collider2D>(true))
                if (hitbox.gameObject.layer == 8 && hitbox.name == "EliteOnlyFencePost")
                    hitbox.excludeLayers = ~(1 << 7);
        cam = GetComponent<Camera>();
        FitViewport();
    }

    private void LateUpdate()
    {
        if (cam == null) cam = GetComponent<Camera>();
        FitViewport();
        Vector3 desired = transform.position;

        if (fixedArenaMode)
        {
            desired.x = fixedCenter.x;
            desired.y = fixedCenter.y;
            transform.position = new Vector3(desired.x, desired.y, -10f);
        }
        else
        {
            if (target == null)
            {
                HajimiPlayerController player = FindObjectOfType<HajimiPlayerController>();
                if (player != null) target = player.transform;
            }
            if (target != null)
            {
                float halfH = cam != null ? cam.orthographicSize : 5.6f;
                float halfW = halfH * (cam != null ? cam.aspect : 16f / 9f);

                float tx = target.position.x + followOffset.x;
                float ty = target.position.y + followOffset.y;

                float minX = worldBounds.xMin + halfW;
                float maxX = Mathf.Max(minX, worldBounds.xMax - halfW);
                float minY = worldBounds.yMin + halfH;
                float maxY = Mathf.Max(minY, worldBounds.yMax - halfH);

                desired.x = Mathf.Clamp(tx, minX, maxX);
                desired.y = Mathf.Clamp(ty, minY, maxY);
                Vector3 next = Vector3.Lerp(transform.position, new Vector3(desired.x, desired.y, -10f), 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime));
                transform.position = next;
            }
        }

        if (!anchorSet)
        {
            initialBgAnchor = transform.position;
            anchorSet = true;
        }

        Vector3 camPos = transform.position;
        if (farBackground != null)
        {
            farBackground.position = new Vector3(
                initialBgAnchor.x + (camPos.x - initialBgAnchor.x) * farParallaxFactor,
                initialBgAnchor.y + (camPos.y - initialBgAnchor.y) * 0.90f,
                20f);
        }
        if (midBackground != null)
        {
            midBackground.position = new Vector3(
                initialBgAnchor.x + (camPos.x - initialBgAnchor.x) * midParallaxFactor,
                initialBgAnchor.y + (camPos.y - initialBgAnchor.y) * 0.72f,
                15f);
        }
    }

    public void SnapImmediately()
    {
        if (fixedArenaMode)
        {
            transform.position = new Vector3(fixedCenter.x, fixedCenter.y, -10f);
            return;
        }
        if (target != null)
        {
            transform.position = new Vector3(target.position.x + followOffset.x, target.position.y + followOffset.y, -10f);
        }
    }
}
}
