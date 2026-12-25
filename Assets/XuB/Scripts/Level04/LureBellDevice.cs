using System.Collections.Generic;
using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Lure Bell device (M01) aligned with v1.5 Section 9.2 (line 207 & 225):
/// - Search radius: 9.0U (9 格), re-ring cooldown: 1.0s (configurable), dwell: 5.0s.
/// - Latest bell overrides old lure target; 2 enemies settle cleanly at ±0.50U around centerline inside 2.5U barrel drop zone.
/// </summary>
public class LureBellDevice : MonoBehaviour, ILevel04Interactable
{
    public string bellId = "Bell_R1";
    public Vector2 pullKnotPosition;
    public Vector2 targetLureStandPoint;
    public float platformFloorY;
    public float searchRadius = 9.0f;
    public float dwellSeconds = 5.0f;
    public float cooldownSeconds = 1.0f;
    public float interactionRadius = 1.35f;

    public SpriteRenderer bellRenderer;
    public SpriteRenderer indicatorRenderer;
    public SpriteRenderer targetZoneMarker;
    public BellSoundwaveEmitter soundwaveEmitter;

    private float cooldownUntil;
    private float ringAnimUntil;
    private Sprite[] swingFrames;
    private Sprite bellIdleSprite;
    private Sprite lampReady;
    private Sprite lampCooldown;

    public bool IsOnCooldown { get { return Time.time < cooldownUntil; } }
    public float CooldownRemaining { get { return Mathf.Max(0f, cooldownUntil - Time.time); } }

    public Vector2 InteractionPoint { get { return pullKnotPosition; } }
    public float InteractionRadius { get { return interactionRadius; } }

    public string PromptText
    {
        get
        {
            switch (bellId)
            {
                case "A": return "[E] 拉铃 · 引工帽猫踩钮点灯";
                case "B": return "[E] 拉铃 · 引敌人经过蒸汽口，聚到压板下";
                case "Plate0":
                case "Plate1": return "[E] 拉铃 · 引工帽猫踩钮，关闭护罩";
                case "L04_Bell1": return "[E] 拉响第一组教学铃（引街道双怪到桶1中线，退出阴影再拉桶绳）";
                case "L04_Bell2": return "[E] 拉响第二组聚怪铃（两侧来敌聚至桶2落区，可滑翔越过齿轮电板去松绳）";
                default: return "[E] 拉响引诱铃（半径9格聚怪停留5秒）";
            }
        }
    }

    public bool CanInteractNow { get { return !IsOnCooldown; } }

    private void Awake()
    {
        bellIdleSprite = Level04ArtLibrary.LoadSprite("00_跨关通用/03_机关与通行/M01-A_铃体");
        swingFrames = new[]
        {
            Level04ArtLibrary.LoadSprite("00_跨关通用/机关与拾取反馈/引诱铃铛摆动/逐帧/01_过渡"),
            Level04ArtLibrary.LoadSprite("00_跨关通用/机关与拾取反馈/引诱铃铛摆动/逐帧/03_铃声引诱"),
            Level04ArtLibrary.LoadSprite("00_跨关通用/机关与拾取反馈/引诱铃铛摆动/逐帧/07_过渡"),
            Level04ArtLibrary.LoadSprite("00_跨关通用/机关与拾取反馈/引诱铃铛摆动/逐帧/11_过渡")
        };
        lampReady = Level04ArtLibrary.LoadSprite("00_跨关通用/独立部件/T11_指示灯_就绪");
        lampCooldown = Level04ArtLibrary.LoadSprite("00_跨关通用/独立部件/T11_指示灯_锁定");
        if (soundwaveEmitter == null) soundwaveEmitter = GetComponent<BellSoundwaveEmitter>();
        if (soundwaveEmitter == null) soundwaveEmitter = gameObject.AddComponent<BellSoundwaveEmitter>();
        soundwaveEmitter.maxWaveRadius = searchRadius;
        soundwaveEmitter.EnsureWaveObjects();
    }

    private void OnEnable()
    {
        Level04InteractionManager.Register(this);
    }

    private void OnDisable()
    {
        Level04InteractionManager.Unregister(this);
    }

    private void Update()
    {
        if (bellRenderer != null)
        {
            if (Time.time < ringAnimUntil && swingFrames != null && swingFrames.Length > 0)
            {
                int idx = Mathf.FloorToInt((Time.time * 12f) % swingFrames.Length);
                if (swingFrames[idx] != null) bellRenderer.sprite = swingFrames[idx];
                bellRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 24f) * 14f);
            }
            else
            {
                if (bellIdleSprite != null) bellRenderer.sprite = bellIdleSprite;
                bellRenderer.transform.localRotation = Quaternion.identity;
            }
        }

        if (indicatorRenderer != null)
        {
            indicatorRenderer.sprite = IsOnCooldown ? lampCooldown : lampReady;
        }

        if (targetZoneMarker != null)
        {
            bool activeLure = Time.time < ringAnimUntil;
            targetZoneMarker.enabled = activeLure;
            if (activeLure)
            {
                Color c = targetZoneMarker.color;
                c.a = 0.45f + 0.35f * Mathf.Sin(Time.time * 8f);
                targetZoneMarker.color = c;
            }
        }
    }

    public void ExecuteInteraction(HajimiPlayerController player)
    {
        RingBell();
    }

    public System.Action onRing;

    public int RingBell()
    {
        if (IsOnCooldown) return 0;
        onRing?.Invoke();
        cooldownUntil = Time.time + cooldownSeconds;
        ringAnimUntil = Time.time + dwellSeconds;
        if (soundwaveEmitter == null) soundwaveEmitter = GetComponent<BellSoundwaveEmitter>();
        if (soundwaveEmitter == null) soundwaveEmitter = gameObject.AddComponent<BellSoundwaveEmitter>();
        soundwaveEmitter.TriggerWavePulse(searchRadius, dwellSeconds);

        Level04EnemyAgent[] allEnemies = FindObjectsOfType<Level04EnemyAgent>();
        List<Level04EnemyAgent> lured = new List<Level04EnemyAgent>();

        foreach (Level04EnemyAgent enemy in allEnemies)
        {
            if (enemy == null || enemy.IsDead || enemy.isEliteFenced) continue;
            float dist = Vector2.Distance(transform.position, enemy.transform.position);
            if (dist > searchRadius) continue;
            if (Mathf.Abs(enemy.PlatformFloorY - platformFloorY) > 1.1f) continue;
            if (!enemy.CanReachXOnPlatform(targetLureStandPoint.x)) continue;
            lured.Add(enemy);
        }

        lured.Sort((left, right) => left.transform.position.x.CompareTo(right.transform.position.x));
        // v1.5 line 225: two enemies settle cleanly at ±0.50U around centerline inside 2.5U barrel drop zone!
        for (int i = 0; i < lured.Count; i++)
        {
            float step = lured.Count == 2 ? 1.0f : 0.72f;
            float offset = lured.Count > 1 ? (i - (lured.Count - 1) * 0.5f) * step : 0f;
            lured[i].LureToPoint(targetLureStandPoint.x + offset, dwellSeconds);
        }

        Debug.Log("[Level04] " + bellId + " rung! Lured enemies count=" + lured.Count);
        return lured.Count;
    }
}
}
