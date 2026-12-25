using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Left / Right Bell interactable inside B04 Yuantou Cat's 20-Grid Rooftop Arena (v1.5 Section 7.4 & 9.4):
/// - Bell hangs directly under the barrel at x = -5.0U (Grid 5) and x = +5.0U (Grid 15).
/// - Pull rope sits 2 grids outside the drop zone at x = -7.0U (Grid 3) and x = +7.0U (Grid 17).
/// - Only active on the currently lit side; ringing lures both marked E16 adds to center ±0.50U to fill both paw marks!
/// </summary>
public class YuantouArenaBell : MonoBehaviour, ILevel04Interactable
{
    public int sideSign = -1; // -1 = Left (x=-5), +1 = Right (x=+5)
    public YuantouBossController boss;
    public SpriteRenderer bellRenderer;
    public SpriteRenderer lampRenderer;
    public BellSoundwaveEmitter soundwaveEmitter;
    public Vector2 pullRopeWorldPos;
    public Vector2 interactOffset = new Vector2(-2.0f, -1.6f);

    private Sprite lampLit;
    private Sprite lampWarn;
    private Sprite lampLocked;
    private float swingUntil;

    public Vector2 InteractionPoint
    {
        get
        {
            if (pullRopeWorldPos.sqrMagnitude > 0.01f) return pullRopeWorldPos;
            return (Vector2)transform.position + interactOffset;
        }
    }

    public float InteractionRadius { get { return 1.35f; } }

    public string PromptText
    {
        get
        {
            return sideSign < 0
                ? "[E] 摇响左侧桶下铃（聚两只带印小怪填满两个猫印，再去 x=-3 拉桶绳）"
                : "[E] 摇响右侧桶下铃（聚两只带印小怪填满两个猫印，再去 x=+3 拉桶绳）";
        }
    }

    public bool CanInteractNow
    {
        get { return boss != null && boss.CanRingArenaBell(sideSign); }
    }

    private void Awake()
    {
        lampLit = Level04ArtLibrary.LoadSprite("00_跨关通用/独立部件/T11_指示灯_就绪");
        lampWarn = Level04ArtLibrary.LoadSprite("00_跨关通用/独立部件/T11_指示灯_预警");
        lampLocked = Level04ArtLibrary.LoadSprite("00_跨关通用/独立部件/T11_指示灯_锁定");
        if (soundwaveEmitter == null) soundwaveEmitter = GetComponent<BellSoundwaveEmitter>();
        if (soundwaveEmitter == null) soundwaveEmitter = gameObject.AddComponent<BellSoundwaveEmitter>();
        soundwaveEmitter.maxWaveRadius = 15.0f;
        soundwaveEmitter.EnsureWaveObjects();
    }

    private void OnEnable() { Level04InteractionManager.Register(this); }
    private void OnDisable() { Level04InteractionManager.Unregister(this); }

    private void Update()
    {
        if (lampLit == null) Awake();

        if (bellRenderer != null)
        {
            if (Time.time < swingUntil)
                bellRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 26f) * 16f);
            else
                bellRenderer.transform.localRotation = Quaternion.identity;
        }

        if (lampRenderer != null && boss != null)
        {
            int stateCode = boss.GetBellLampVisualState(sideSign);
            if (stateCode == 2)
            {
                lampRenderer.sprite = lampWarn;
                lampRenderer.color = new Color(1f, 0.82f, 0.22f, 1f);
                lampRenderer.transform.localScale = new Vector3(1.45f, 1.45f, 1f);
            }
            else if (stateCode == 1)
            {
                lampRenderer.sprite = lampLit;
                lampRenderer.color = new Color(0.38f, 1f, 0.78f, 1f);
                lampRenderer.transform.localScale = new Vector3(1.45f, 1.45f, 1f);
            }
            else
            {
                lampRenderer.sprite = lampLocked;
                lampRenderer.color = new Color(0.32f, 0.32f, 0.38f, 0.50f);
                lampRenderer.transform.localScale = new Vector3(1.0f, 1.0f, 1f);
            }
        }
    }

    public void ExecuteInteraction(HajimiPlayerController player)
    {
        if (boss != null && boss.TryTriggerArenaBell(sideSign))
        {
            swingUntil = Time.time + 2.5f;
            if (soundwaveEmitter == null) soundwaveEmitter = GetComponent<BellSoundwaveEmitter>();
            if (soundwaveEmitter == null) soundwaveEmitter = gameObject.AddComponent<BellSoundwaveEmitter>();
            soundwaveEmitter.TriggerWavePulse(14.0f, 3.2f);
        }
    }
}
}
