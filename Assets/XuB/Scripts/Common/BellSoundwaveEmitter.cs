using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Cross-level universal Bell Acoustic Soundwave Visualizer (reusable in Level 3, Level 4, and Boss arenas):
/// Renders 3 staggered expanding concentric soundwave ripples + exact 8.0U attraction radius boundary ring + floating musical notes.
/// </summary>
public class BellSoundwaveEmitter : MonoBehaviour
{
    public float maxWaveRadius = 8.0f;
    public Color primaryWaveColor = new Color(0.32f, 0.96f, 1.0f, 0.65f);
    public Color accentWaveColor = new Color(1.0f, 0.86f, 0.32f, 0.58f);
    public int waveSortingOrder = 28;

    private LineRenderer[] waveRipples;
    private LineRenderer radiusBoundaryCircle;
    private TextMesh[] floatingNotes;

    private float activeUntil;
    private float emitStartTime;

    private void Awake()
    {
        EnsureWaveObjects();
    }

    public void EnsureWaveObjects()
    {
        if (waveRipples != null && waveRipples.Length == 3 && waveRipples[0] != null) return;

        Transform old = transform.Find("BellSoundwaveFX");
        if (old != null) DestroyImmediate(old.gameObject);

        GameObject root = new GameObject("BellSoundwaveFX");
        root.transform.SetParent(transform, false);

        Material lineMat = new Material(Shader.Find("Sprites/Default"));
        waveRipples = new LineRenderer[3];

        for (int i = 0; i < 3; i++)
        {
            GameObject rObj = new GameObject("AcousticRipple_" + i);
            rObj.transform.SetParent(root.transform, false);
            LineRenderer lr = rObj.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.startWidth = 0.06f;
            lr.endWidth = 0.06f;
            lr.sharedMaterial = lineMat;
            lr.sortingOrder = waveSortingOrder + i;
            BuildCirclePoints(lr, 1.0f, 56);
            lr.enabled = false;
            waveRipples[i] = lr;
        }

        // Exact maxWaveRadius (e.g. 9.0U) acoustic range indicator circle
        GameObject boundObj = new GameObject("AcousticRangeBoundary");
        boundObj.transform.SetParent(root.transform, false);
        radiusBoundaryCircle = boundObj.AddComponent<LineRenderer>();
        radiusBoundaryCircle.useWorldSpace = false;
        radiusBoundaryCircle.loop = true;
        radiusBoundaryCircle.startWidth = 0.045f;
        radiusBoundaryCircle.endWidth = 0.045f;
        radiusBoundaryCircle.sharedMaterial = lineMat;
        radiusBoundaryCircle.sortingOrder = waveSortingOrder - 1;
        BuildBoundaryCirclePoints(maxWaveRadius);
        radiusBoundaryCircle.enabled = false;

        // Floating musical notes around bell
        floatingNotes = new TextMesh[2];
        string[] symbols = { "♪ 音波扩散", "♫ " + maxWaveRadius.ToString("0.#") + "U 引诱范围" };
        for (int n = 0; n < 2; n++)
        {
            GameObject nObj = new GameObject("MusicNote_" + n);
            nObj.transform.SetParent(root.transform, false);
            nObj.transform.localScale = new Vector3(0.10f, 0.10f, 1f);
            TextMesh tm = nObj.AddComponent<TextMesh>();
            tm.font = Level04ArtLibrary.GetUIFont();
            tm.text = symbols[n];
            tm.fontSize = 24;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = accentWaveColor;
            MeshRenderer mr = nObj.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingOrder = waveSortingOrder + 5;
                if (tm.font != null && tm.font.material != null) mr.sharedMaterial = tm.font.material;
            }
            nObj.SetActive(false);
            floatingNotes[n] = tm;
        }
    }

    private static void BuildCirclePoints(LineRenderer lr, float radius, int segments)
    {
        if (lr == null) return;
        lr.positionCount = segments;
        for (int i = 0; i < segments; i++)
        {
            float rad = (i / (float)segments) * Mathf.PI * 2f;
            lr.SetPosition(i, new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius, 0f));
        }
    }

    private void BuildBoundaryCirclePoints(float radius)
    {
        BuildCirclePoints(radiusBoundaryCircle, radius, 56);
    }

    public void TriggerWavePulse(float radius, float activeSeconds)
    {
        EnsureWaveObjects();
        maxWaveRadius = Mathf.Max(1.5f, radius);
        if (floatingNotes != null && floatingNotes.Length > 1 && floatingNotes[1] != null)
            floatingNotes[1].text = "♫ " + maxWaveRadius.ToString("0.#") + "U 引诱范围";
        BuildBoundaryCirclePoints(maxWaveRadius);
        emitStartTime = Time.time;
        activeUntil = Time.time + Mathf.Max(1.0f, activeSeconds);
        UpdateWaveVisualsAtElapsed(0.15f, true);
    }

    /// <summary>
    /// Updates staggered expanding soundwaves; also directly callable at any sample time for deterministic screenshots.
    /// </summary>
    public void UpdateWaveVisualsAtElapsed(float elapsed, bool forceActive)
    {
        EnsureWaveObjects();
        bool active = forceActive || Time.time < activeUntil;

        if (radiusBoundaryCircle != null)
        {
            radiusBoundaryCircle.enabled = active;
            if (active)
            {
                Color bc = new Color(primaryWaveColor.r, primaryWaveColor.g, primaryWaveColor.b, 0.34f + 0.14f * Mathf.Sin(elapsed * 6f));
                radiusBoundaryCircle.startColor = bc;
                radiusBoundaryCircle.endColor = bc;
            }
        }

        for (int i = 0; i < 3; i++)
        {
            if (waveRipples[i] == null) continue;
            waveRipples[i].enabled = active;
            if (!active) continue;

            // Stagger 3 crisp concentric line waves across a 1.35s cycle
            float phase = ((elapsed * 0.85f) + i * 0.333f) % 1.0f;
            float r = Mathf.Lerp(0.45f, maxWaveRadius, phase);
            waveRipples[i].transform.localScale = new Vector3(r, r, 1f);

            Color c = (i % 2 == 0) ? primaryWaveColor : accentWaveColor;
            float alpha = (1.0f - phase) * c.a;
            Color rc = new Color(c.r, c.g, c.b, Mathf.Clamp01(alpha));
            waveRipples[i].startColor = rc;
            waveRipples[i].endColor = rc;
        }

        if (floatingNotes != null)
        {
            for (int n = 0; n < floatingNotes.Length; n++)
            {
                if (floatingNotes[n] == null) continue;
                floatingNotes[n].gameObject.SetActive(active);
                if (!active) continue;
                float dir = n == 0 ? -1f : 1f;
                float bob = Mathf.Sin(elapsed * 5f + n * 1.7f) * 0.18f;
                floatingNotes[n].transform.localPosition = new Vector3(dir * 1.45f, 0.78f + bob, 0f);
            }
        }
    }

    private void Update()
    {
        if (Time.time < activeUntil)
        {
            UpdateWaveVisualsAtElapsed(Time.time - emitStartTime, true);
        }
        else if (radiusBoundaryCircle != null && radiusBoundaryCircle.enabled)
        {
            UpdateWaveVisualsAtElapsed(0f, false);
        }
    }
}
}
