using System.Collections.Generic;
using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Cross-level universal Connected Pipe Conduit & Travel Orb visualizer:
/// Physically connects Entry Mouth <-> Exit Mouth in the background layer using M09-B_直管 & M09-C_弯头上接右 tiles
/// plus a color-coded neon guide rail, proximity highlight, and a visible travel energy orb zipping through the pipe!
/// </summary>
public class PipeConduitConnector : MonoBehaviour
{
    public string pipeCode = "A";
    public Vector2 entryMouthPos;
    public Vector2 exitMouthPos;
    public Color conduitColor = new Color(0.25f, 0.96f, 0.80f, 1f);

    private Vector3[] waypoints;
    private LineRenderer neonCoreRail;
    private readonly List<SpriteRenderer> tubeSegments = new List<SpriteRenderer>();
    private GameObject shuttleOrb;
    private SpriteRenderer shuttleOrbRenderer;

    private bool shuttleActive;
    private float shuttleProgress;
    private bool proximityHighlighted;

    private void Awake()
    {
        BuildPhysicalConduitIfNeeded();
    }

    public static Color GetDefaultColorForCode(string code)
    {
        switch (code)
        {
            case "A": return new Color(0.24f, 0.98f, 0.78f, 1f); // Emerald Cyan
            case "B": return new Color(1.00f, 0.76f, 0.24f, 1f); // Amber Gold
            case "C": return new Color(0.92f, 0.40f, 1.00f, 1f); // Neon Magenta
            case "D": return new Color(0.32f, 0.76f, 1.00f, 1f); // Electric Blue
            default:  return new Color(0.45f, 0.95f, 0.85f, 1f);
        }
    }

    public void BuildPhysicalConduitIfNeeded()
    {
        if (neonCoreRail != null && waypoints != null && waypoints.Length >= 2) return;

        Transform old = transform.Find("ConnectedConduitVisual");
        if (old != null) DestroyImmediate(old.gameObject);

        GameObject root = new GameObject("ConnectedConduitVisual");
        root.transform.SetParent(transform, false);
        root.transform.position = Vector3.zero;

        // Compute clean orthogonal pipe route between entryMouthPos and exitMouthPos
        List<Vector3> pts = new List<Vector3>();
        pts.Add(new Vector3(entryMouthPos.x, entryMouthPos.y, 0f));
        if (Mathf.Abs(entryMouthPos.x - exitMouthPos.x) > 0.35f)
        {
            float midY = Mathf.Abs(entryMouthPos.y - exitMouthPos.y) < 0.35f
                ? (entryMouthPos.y - 0.92f)
                : Mathf.Lerp(entryMouthPos.y, exitMouthPos.y, 0.52f);
            pts.Add(new Vector3(entryMouthPos.x, midY, 0f));
            pts.Add(new Vector3(exitMouthPos.x, midY, 0f));
        }
        pts.Add(new Vector3(exitMouthPos.x, exitMouthPos.y, 0f));
        waypoints = pts.ToArray();

        Sprite straightSp = Level04ArtLibrary.LoadSprite("00_跨关通用/03_机关与通行/M09-B_直管");
        Sprite elbowSp = Level04ArtLibrary.LoadSprite("00_跨关通用/03_机关与通行/M09-C_弯头上接右");

        tubeSegments.Clear();
        float stepSize = 0.62f; // M09-B is 64px @ PPU=100 -> 0.64U

        for (int s = 0; s < waypoints.Length - 1; s++)
        {
            Vector3 a = waypoints[s];
            Vector3 b = waypoints[s + 1];
            Vector3 diff = b - a;
            float len = diff.magnitude;
            if (len < 0.2f) continue;

            bool horizontal = Mathf.Abs(diff.x) > Mathf.Abs(diff.y);
            int count = Mathf.Max(1, Mathf.FloorToInt(len / stepSize));
            for (int k = 0; k < count; k++)
            {
                float t = (k + 0.5f) / count;
                // Leave 0.35U margin right at entry/exit mouths so mouths sit cleanly on top
                if ((s == 0 && t * len < 0.35f) || (s == waypoints.Length - 2 && (1f - t) * len < 0.35f))
                    continue;

                Vector3 pos = Vector3.Lerp(a, b, t);
                GameObject seg = new GameObject("PipeSeg_" + s + "_" + k);
                seg.transform.SetParent(root.transform, true);
                seg.transform.position = pos;
                if (horizontal) seg.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                seg.transform.localScale = new Vector3(0.72f, 1.02f, 1f);

                SpriteRenderer sr = seg.AddComponent<SpriteRenderer>();
                sr.sprite = straightSp;
                sr.color = new Color(conduitColor.r * 0.75f, conduitColor.g * 0.75f, conduitColor.b * 0.75f, 0.52f);
                sr.sortingOrder = -6;
                tubeSegments.Add(sr);
            }
        }

        // Place elbow joints at interior corners
        for (int c = 1; c < waypoints.Length - 1; c++)
        {
            GameObject elb = new GameObject("PipeElbow_" + c);
            elb.transform.SetParent(root.transform, true);
            elb.transform.position = waypoints[c];
            elb.transform.localScale = new Vector3(0.82f, 0.82f, 1f);
            SpriteRenderer sr = elb.AddComponent<SpriteRenderer>();
            sr.sprite = elbowSp != null ? elbowSp : straightSp;
            sr.color = new Color(conduitColor.r * 0.85f, conduitColor.g * 0.85f, conduitColor.b * 0.85f, 0.65f);
            sr.sortingOrder = -5;
            tubeSegments.Add(sr);
        }

        // Glowing center guide rail showing exact flow direction Entry -> Exit
        GameObject railObj = new GameObject("NeonFlowRail");
        railObj.transform.SetParent(root.transform, true);
        neonCoreRail = railObj.AddComponent<LineRenderer>();
        neonCoreRail.useWorldSpace = true;
        neonCoreRail.positionCount = waypoints.Length;
        neonCoreRail.SetPositions(waypoints);
        neonCoreRail.startWidth = 0.085f;
        neonCoreRail.endWidth = 0.085f;
        neonCoreRail.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        neonCoreRail.sortingOrder = -4;

        // Shuttle energy orb that travels along the pipe during 0.4s transit
        shuttleOrb = new GameObject("PipeShuttleOrb");
        shuttleOrb.transform.SetParent(root.transform, true);
        shuttleOrbRenderer = shuttleOrb.AddComponent<SpriteRenderer>();
        shuttleOrbRenderer.sprite = Level04ArtLibrary.GetRingOrDiscSprite(false);
        shuttleOrbRenderer.color = new Color(1f, 1f, 1f, 0.95f);
        shuttleOrbRenderer.sortingOrder = 34;
        shuttleOrb.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
        shuttleOrb.SetActive(false);

        ApplyHighlightVisual(false);
    }

    public void SetProximityHighlight(bool highlighted)
    {
        if (proximityHighlighted == highlighted && neonCoreRail != null) return;
        proximityHighlighted = highlighted;
        ApplyHighlightVisual(highlighted);
    }

    private void ApplyHighlightVisual(bool highlighted)
    {
        bool enabled = Level04SessionState.PipesEnabled;
        Color railCol = !enabled
            ? new Color(0.4f, 0.4f, 0.45f, 0.20f)
            : (highlighted
                ? new Color(conduitColor.r, conduitColor.g, conduitColor.b, 0.92f)
                : new Color(conduitColor.r, conduitColor.g, conduitColor.b, 0.48f));

        if (neonCoreRail != null)
        {
            neonCoreRail.startColor = railCol;
            neonCoreRail.endColor = railCol;
            neonCoreRail.startWidth = highlighted ? 0.13f : 0.08f;
            neonCoreRail.endWidth = highlighted ? 0.13f : 0.08f;
        }

        float tubeAlpha = !enabled ? 0.22f : (highlighted ? 0.80f : 0.50f);
        for (int i = 0; i < tubeSegments.Count; i++)
        {
            if (tubeSegments[i] != null)
            {
                tubeSegments[i].color = new Color(conduitColor.r * 0.82f, conduitColor.g * 0.82f, conduitColor.b * 0.82f, tubeAlpha);
            }
        }
    }

    public void UpdateShuttleProgress(bool active, float normalizedT)
    {
        BuildPhysicalConduitIfNeeded();
        shuttleActive = active;
        shuttleProgress = Mathf.Clamp01(normalizedT);
        if (shuttleOrb != null)
        {
            shuttleOrb.SetActive(active);
            if (active)
            {
                shuttleOrb.transform.position = EvaluatePolyline(shuttleProgress);
                shuttleOrbRenderer.color = Color.Lerp(conduitColor, Color.white, 0.45f);
            }
        }
    }

    public Vector3 EvaluatePolyline(float t)
    {
        if (waypoints == null || waypoints.Length == 0) return transform.position;
        if (waypoints.Length == 1) return waypoints[0];

        float totalLen = 0f;
        for (int i = 0; i < waypoints.Length - 1; i++)
            totalLen += Vector3.Distance(waypoints[i], waypoints[i + 1]);

        if (totalLen < 0.001f) return waypoints[0];
        float targetDist = Mathf.Clamp01(t) * totalLen;
        float acc = 0f;
        for (int i = 0; i < waypoints.Length - 1; i++)
        {
            float segLen = Vector3.Distance(waypoints[i], waypoints[i + 1]);
            if (acc + segLen >= targetDist)
            {
                float localT = segLen > 0.0001f ? (targetDist - acc) / segLen : 0f;
                return Vector3.Lerp(waypoints[i], waypoints[i + 1], localT);
            }
            acc += segLen;
        }
        return waypoints[waypoints.Length - 1];
    }

    private void Update()
    {
        bool nearEntry = Level04InteractionManager.Instance != null
            && Level04InteractionManager.Instance.CurrentCandidate is OneWayPipePortal portal
            && portal.pipeCode == pipeCode;
        ApplyHighlightVisual(nearEntry || shuttleActive);
    }
}
}
