using UnityEngine;

/// <summary>
/// Cross-level universal 2D Enemy Patrol & Perception Sensor (v1.2 upgraded per teammate review):
/// 1. Compact ~2 body-length Sector Vision Cone (`viewRadius = 2.6U` melee / `3.4U` ranged, `±28°`) that NEVER pierces through ANY platform (solid OR one-way!).
/// 2. Patrol Turn Pause (`0.50s` at endpoints/edges before flipping).
/// 3. Smart Acquire, Lose-Aggro & Unreachable Return-to-Patrol:
///    - Acquires target inside forward unblocked sector cone -> brief `!` alert -> Locked Chase.
///    - Immediately returns to patrol (`?`) if target is unreachable (different floor / across gap for `1.0s`) OR out of sight for `1.4s`, with re-aggro debounce so enemies never freeze at cliff edges or whiff into thin air!
/// </summary>
public class EnemyPerceptionSensor : MonoBehaviour
{
    public enum PerceptionStage
    {
        PatrolWalk,
        PatrolTurnPause,
        AlertNotice,
        AggroLocked,
        LostSearch
    }

    public static bool GlobalShowVisionCones = true;
    private static int lastToggleFrame = -1;

    [Header("Patrol & Turn-Around Pause")]
    public float turnPauseSeconds = 0.50f;

    [Header("Compact ~2 Body-Length Sector FOV & Platform-Blocked LOS")]
    public float viewRadius = 2.6f; // ~2 cat body lengths ("两个头身")
    [Range(15f, 75f)] public float viewHalfAngleDeg = 28f;
    public float closeBackSenseRadius = 0.55f;
    public Vector2 eyeOffset = new Vector2(0.18f, 0.56f);
    public LayerMask obstacleMask = 1 << 6; // Blocks on ALL Ground-layer colliders including one-way platforms!

    [Header("Aggro Hold, Unreachable & Lose-Aggro")]
    public float leashRadius = 5.6f;
    public float maxChaseVerticalDelta = 1.65f;
    public float alertNoticeSeconds = 0.18f;
    public float loseSightSeconds = 1.40f;
    public float unreachableGiveUpSeconds = 1.00f;
    public float lostSearchPauseSeconds = 0.55f;
    public float unreachableReaggroCooldown = 1.35f;

    [Header("Vision Cone Visualization (Default Visible)")]
    public bool showVisionCone = true;
    [Range(10, 32)] public int coneRaySegments = 20;
    public int coneSortingOrder = 9;

    public PerceptionStage Stage { get; private set; } = PerceptionStage.PatrolWalk;
    public Transform CurrentTarget { get; private set; }
    public Vector2 LastKnownTargetPos { get; private set; }
    public float StageTimer { get; private set; }
    public float OutOfSightTimer { get; private set; }
    public float UnreachableTimer { get; private set; }
    public bool LostDueToUnreachable { get; private set; }

    private float reaggroBlockedUntil;
    private GameObject coneMeshObj;
    private MeshFilter coneMeshFilter;
    private MeshRenderer coneMeshRenderer;
    private Mesh coneMesh;
    private LineRenderer coneRimLine;
    private int currentFacing = 1;

    public bool IsTurningPaused { get { return Stage == PerceptionStage.PatrolTurnPause; } }
    public bool IsAlerting { get { return Stage == PerceptionStage.AlertNotice; } }
    public bool HasAggro { get { return Stage == PerceptionStage.AlertNotice || Stage == PerceptionStage.AggroLocked; } }
    public bool IsSearchingLost { get { return Stage == PerceptionStage.LostSearch; } }

    // Call after the owning agent has assigned its layer mask. Legacy defaults remain opt-in compatible.
    public void ConfigureV15(float baseRange, bool elite=false) {
        viewRadius = Mathf.Max(.1f,baseRange)*(elite?1.2f:1f);
        leashRadius = viewRadius+2f;
        alertNoticeSeconds=elite?.15f:.30f;
        loseSightSeconds=2f;
        unreachableGiveUpSeconds=2f;
    }
    private void OnDestroy(){
        if(!Application.isPlaying)return;
        if(coneMeshRenderer && coneMeshRenderer.sharedMaterial)Destroy(coneMeshRenderer.sharedMaterial);
        if(coneMesh)Destroy(coneMesh);
    }
    private void Awake()
    {
        EnsureVisionConeObjects();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.V) && Time.frameCount != lastToggleFrame)
        {
            lastToggleFrame = Time.frameCount;
            GlobalShowVisionCones = !GlobalShowVisionCones;
        }
    }

    public void EnsureVisionConeObjects()
    {
        if (coneMeshObj != null) return;
        Transform existing = transform.Find("FOV_VisionCone");
        if (existing != null) DestroyImmediate(existing.gameObject);

        coneMeshObj = new GameObject("FOV_VisionCone");
        coneMeshObj.transform.SetParent(transform, false);
        coneMeshObj.transform.localPosition = Vector3.zero;

        coneMeshFilter = coneMeshObj.AddComponent<MeshFilter>();
        coneMeshRenderer = coneMeshObj.AddComponent<MeshRenderer>();
        Material mat = new Material(Shader.Find("Sprites/Default"));
        coneMeshRenderer.sharedMaterial = mat;
        coneMeshRenderer.sortingOrder = coneSortingOrder;

        coneMesh = new Mesh { name = "DynamicFOVCone_NoPlatformPierce" };
        coneMesh.MarkDynamic();
        coneMeshFilter.sharedMesh = coneMesh;

        GameObject rimObj = new GameObject("FOV_Rim");
        rimObj.transform.SetParent(coneMeshObj.transform, false);
        coneRimLine = rimObj.AddComponent<LineRenderer>();
        coneRimLine.useWorldSpace = true;
        coneRimLine.loop = true;
        coneRimLine.startWidth = 0.032f;
        coneRimLine.endWidth = 0.032f;
        coneRimLine.sharedMaterial = mat;
        coneRimLine.sortingOrder = coneSortingOrder + 1;
    }

    public Vector2 GetEyeWorldPosition(int facing)
    {
        int dir = facing >= 0 ? 1 : -1;
        return (Vector2)transform.position + new Vector2(eyeOffset.x * dir, eyeOffset.y);
    }

    public bool TryStepPatrolTurnPause(float dt, ref int facing, ref int patrolDir, int desiredNewDir)
    {
        if (desiredNewDir == patrolDir && Stage != PerceptionStage.PatrolTurnPause) return false;

        if (Stage != PerceptionStage.PatrolTurnPause)
        {
            Stage = PerceptionStage.PatrolTurnPause;
            StageTimer = turnPauseSeconds;
        }

        StageTimer -= dt;
        if (StageTimer <= 0f)
        {
            patrolDir = desiredNewDir;
            facing = desiredNewDir;
            Stage = PerceptionStage.PatrolWalk;
            return false;
        }
        return true;
    }

    public void ForceAggroOnHit(Transform attacker, ref int facing)
    {
        if (attacker == null) return;
        CurrentTarget = attacker;
        LastKnownTargetPos = attacker.position;
        OutOfSightTimer = 0f;
        UnreachableTimer = 0f;
        reaggroBlockedUntil = 0f;
        facing = attacker.position.x >= transform.position.x ? 1 : -1;
        Stage = PerceptionStage.AggroLocked;
        StageTimer = 0f;
    }

    public void ForceResetToPatrol()
    {
        Stage = PerceptionStage.PatrolWalk;
        CurrentTarget = null;
        OutOfSightTimer = 0f;
        UnreachableTimer = 0f;
        StageTimer = 0f;
    }

    /// <summary>
    /// Evaluates compact ~2-body sector FOV, strict platform-blocked LOS, and unreachable/out-of-sight return-to-patrol.
    /// </summary>
    public void TickPerception(
        Transform candidateTarget,
        int facing,
        float dt,
        bool externalLureOverride,
        bool targetReachableOrHittable,
        out bool justAlerted,
        out bool justLostAggro)
    {
        justAlerted = false;
        justLostAggro = false;
        currentFacing = facing >= 0 ? 1 : -1;

        if (externalLureOverride)
        {
            RebuildVisionConeMesh(currentFacing, false);
            return;
        }

        bool canAcquireNow = Time.time >= reaggroBlockedUntil
            && targetReachableOrHittable
            && candidateTarget != null
            && CheckTargetInSectorAndUnblocked(candidateTarget, currentFacing);

        bool hasDirectLOS = candidateTarget != null
            && HasUnblockedLineOfSight(GetEyeWorldPosition(currentFacing), GetTargetCenter(candidateTarget));

        switch (Stage)
        {
            case PerceptionStage.PatrolWalk:
            case PerceptionStage.PatrolTurnPause:
                if (canAcquireNow)
                {
                    CurrentTarget = candidateTarget;
                    LastKnownTargetPos = candidateTarget.position;
                    OutOfSightTimer = 0f;
                    UnreachableTimer = 0f;
                    LostDueToUnreachable = false;
                    Stage = PerceptionStage.AlertNotice;
                    StageTimer = alertNoticeSeconds;
                    justAlerted = true;
                }
                break;

            case PerceptionStage.AlertNotice:
                if (candidateTarget != CurrentTarget || !canAcquireNow) {
                    EnterLostSearch(false, out justLostAggro);
                    break;
                }
                LastKnownTargetPos = candidateTarget.position;
                StageTimer -= dt;
                if (StageTimer <= 0f)
                {
                    Stage = PerceptionStage.AggroLocked;
                }
                break;

            case PerceptionStage.AggroLocked:
                if (candidateTarget == null || !candidateTarget.gameObject.activeInHierarchy || candidateTarget != CurrentTarget)
                {
                    EnterLostSearch(false, out justLostAggro);
                    break;
                }

                Vector2 diff = (Vector2)candidateTarget.position - (Vector2)transform.position;
                float dist = diff.magnitude;

                if (dist > leashRadius)
                {
                    EnterLostSearch(false, out justLostAggro);
                    break;
                }

                // Point 4: "够不着、或者跟丢了，就回去巡逻"
                if (!targetReachableOrHittable)
                {
                    UnreachableTimer += dt;
                    if (UnreachableTimer >= unreachableGiveUpSeconds)
                    {
                        reaggroBlockedUntil = Time.time + unreachableReaggroCooldown;
                        EnterLostSearch(true, out justLostAggro);
                        break;
                    }
                }
                else
                {
                    UnreachableTimer = 0f;
                }

                if (hasDirectLOS && Mathf.Abs(diff.y) <= maxChaseVerticalDelta)
                {
                    OutOfSightTimer = 0f;
                    LastKnownTargetPos = candidateTarget.position;
                }
                else
                {
                    OutOfSightTimer += dt;
                    if (OutOfSightTimer >= loseSightSeconds)
                    {
                        EnterLostSearch(false, out justLostAggro);
                    }
                }
                break;

            case PerceptionStage.LostSearch:
                if (canAcquireNow)
                {
                    CurrentTarget = candidateTarget;
                    LastKnownTargetPos = candidateTarget.position;
                    OutOfSightTimer = 0f;
                    UnreachableTimer = 0f;
                    Stage = PerceptionStage.AlertNotice;
                    StageTimer = alertNoticeSeconds * 0.75f;
                    justAlerted = true;
                    break;
                }
                StageTimer -= dt;
                if (StageTimer <= 0f)
                {
                    CurrentTarget = null;
                    Stage = PerceptionStage.PatrolWalk;
                }
                break;
        }

        RebuildVisionConeMesh(currentFacing, false);
    }

    private void EnterLostSearch(bool dueToUnreachable, out bool justLost)
    {
        CurrentTarget = null;
        LostDueToUnreachable = dueToUnreachable;
        Stage = PerceptionStage.LostSearch;
        StageTimer = lostSearchPauseSeconds;
        OutOfSightTimer = 0f;
        UnreachableTimer = 0f;
        justLost = true;
    }

    public bool CheckTargetInSectorAndUnblocked(Transform target, int facing)
    {
        if (target == null || !target.gameObject.activeInHierarchy) return false;
        Vector2 eye = GetEyeWorldPosition(facing);
        Vector2 targetPt = GetTargetCenter(target);
        Vector2 toTarget = targetPt - eye;
        float dist = toTarget.magnitude;
        if (dist > viewRadius) return false;

        if (dist <= closeBackSenseRadius)
        {
            return HasUnblockedLineOfSight(eye, targetPt);
        }

        if (dist < 0.001f) return true;
        Vector2 forward = new Vector2(facing >= 0 ? 1f : -1f, 0f);
        float cosThreshold = Mathf.Cos(viewHalfAngleDeg * Mathf.Deg2Rad);
        float dot = Vector2.Dot(toTarget / dist, forward);
        if (dot < cosThreshold) return false;

        return HasUnblockedLineOfSight(eye, targetPt);
    }

    /// <summary>
    /// Strict platform-blocking LOS: ALL non-trigger Ground-layer platforms (both solid AND one-way platforms) block sight!
    /// </summary>
    readonly RaycastHit2D[] hits = new RaycastHit2D[16];
    int Cast(Vector2 start, Vector2 dir, float length) {
        var filter = new ContactFilter2D();
        filter.SetLayerMask(obstacleMask);
        filter.useTriggers = false;
        return Physics2D.Raycast(start,dir,filter,hits,length);
    }
    public bool HasUnblockedLineOfSight(Vector2 fromWorld, Vector2 toWorld)
    {
        Vector2 delta = toWorld - fromWorld;
        float dist = delta.magnitude;
        if (dist < 0.00001f) return true;

        int count = Cast(fromWorld, delta / dist, dist);
        for (int i = 0; i < count; i++)
        {
            Collider2D c = hits[i].collider;
            if (c == null || c.isTrigger) continue;
            if (c.transform.IsChildOf(transform)) continue; // Ignore tiny self-contact tolerance
            return false; // Blocked by platform or wall!
        }
        return true;
    }

    public static Vector2 GetTargetCenter(Transform target)
    {
        BoxCollider2D box = target.GetComponent<BoxCollider2D>();
        if (box != null) return (Vector2)target.TransformPoint(box.offset);
        return (Vector2)target.position + new Vector2(0f, 0.35f);
    }

    Vector3[] verts, rimWorldPts;
    Color[] colors;
    int[] tris;
    public void RebuildVisionConeMesh(int facing, bool hideForce)
    {
        EnsureVisionConeObjects();
        bool visible = showVisionCone && GlobalShowVisionCones && !hideForce;
        if (coneMeshObj.activeSelf != visible) coneMeshObj.SetActive(visible);
        if (!visible) return;

        currentFacing = facing >= 0 ? 1 : -1;
        int segs = Mathf.Clamp(coneRaySegments, 10, 36);
        Vector2 eyeWorld = GetEyeWorldPosition(currentFacing);
        Vector3 localOrigin = transform.InverseTransformPoint(eyeWorld);

        if (verts == null || verts.Length != segs+2) { verts = new Vector3[segs + 2];
        colors = new Color[segs + 2];
        tris = new int[segs * 3];
        rimWorldPts = new Vector3[segs + 2]; }

        Color baseCol = GetStageConeColor();
        Color nearCol = new Color(baseCol.r, baseCol.g, baseCol.b, baseCol.a * 1.40f);
        Color farCol = new Color(baseCol.r, baseCol.g, baseCol.b, baseCol.a * 0.38f);
        Color rimCol = new Color(baseCol.r, baseCol.g, baseCol.b, Mathf.Clamp01(baseCol.a * 2.5f));

        verts[0] = localOrigin;
        colors[0] = nearCol;
        rimWorldPts[0] = new Vector3(eyeWorld.x, eyeWorld.y, 0f);

        float baseAngle = currentFacing >= 0 ? 0f : 180f;
        for (int i = 0; i <= segs; i++)
        {
            float t = (float)i / segs;
            float offsetDeg = Mathf.Lerp(-viewHalfAngleDeg, viewHalfAngleDeg, t);
            float rad = (baseAngle + offsetDeg) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

            float reach = viewRadius;
            // Every Ground-layer collider (including one-way platforms!) clips the cone cleanly so it NEVER passes through platforms!
            int count = Cast(eyeWorld, dir, viewRadius);
            for (int h = 0; h < count; h++)
            {
                Collider2D c = hits[h].collider;
                if (c == null || c.isTrigger) continue;
                if (c.transform.IsChildOf(transform)) continue;
                if (hits[h].distance < reach) reach = hits[h].distance;
            }

            Vector2 endWorld = eyeWorld + dir * reach;
            verts[i + 1] = transform.InverseTransformPoint(endWorld);
            colors[i + 1] = farCol;
            rimWorldPts[i + 1] = new Vector3(endWorld.x, endWorld.y, 0f);

            if (i < segs)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = i + 2;
            }
        }

        coneMesh.Clear();
        coneMesh.vertices = verts;
        coneMesh.colors = colors;
        coneMesh.triangles = tris;
        coneMesh.RecalculateBounds();

        if (coneRimLine != null)
        {
            coneRimLine.positionCount = rimWorldPts.Length;
            coneRimLine.SetPositions(rimWorldPts);
            coneRimLine.startColor = rimCol;
            coneRimLine.endColor = rimCol;
        }
    }

    private Color GetStageConeColor()
    {
        switch (Stage)
        {
            case PerceptionStage.AlertNotice:
            case PerceptionStage.AggroLocked:
                return new Color(1.0f, 0.28f, 0.24f, 0.28f);
            case PerceptionStage.LostSearch:
                return new Color(1.0f, 0.84f, 0.22f, 0.25f);
            case PerceptionStage.PatrolTurnPause:
                return new Color(0.65f, 0.90f, 1.0f, 0.18f);
            case PerceptionStage.PatrolWalk:
            default:
                return new Color(0.28f, 0.94f, 0.96f, 0.22f);
        }
    }

    public void SetStageForPreview(PerceptionStage previewStage, int facing)
    {
        Stage = previewStage;
        RebuildVisionConeMesh(facing, false);
    }
}
