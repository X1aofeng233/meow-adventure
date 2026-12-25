using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatAdventure.XuB
{
/// <summary>
/// v1.5 Section 7.4 Post-Boss Active Dialogue & M08 Star-Tide Wormhole Interactable:
/// - After B04 圆头猫 is defeated (0/21), Yuantou says: "我守了这么久，真能把它交给你吗？"
/// - Player must first touch the glowing Skill Token (8/9), then actively press [E] beside Yuantou Cat to open the Dual Ending choice (Entrust vs Persuade/Share).
/// - If Persuade/Share is confirmed, M08 星潮虫洞 opens; interacting with M08 writes Level 5 entry save and proceeds!
/// </summary>
public class YuantouPostVictoryTalk : MonoBehaviour, ILevel04Interactable
{
    public bool isWormholePortal = false;
    public YuantouBossController boss;
    public YuantouSkillTokenPickup requiredToken;
    public SpriteRenderer talkBubbleRenderer;
    public Vector2 interactOffset = new Vector2(0f, 0.55f);

    private Sprite[] talkFrames;

    public Vector2 InteractionPoint { get { return (Vector2)transform.position + interactOffset; } }
    public float InteractionRadius { get { return 1.65f; } }

    public string PromptText
    {
        get
        {
            if (isWormholePortal)
            {
                return "[E] 进入 M08 星潮虫洞（保存 8/9 与四技能，前往第五关 · 失落喵星）";
            }
            if (requiredToken != null && !requiredToken.IsCollected)
            {
                return "[E] 与圆头猫对话（请先触碰旁边发光的哈气信物！）";
            }
            return "[E] 与圆头猫对话（选择【交托碎片结束本局】或【劝说共享开启虫洞】）";
        }
    }

    public bool CanInteractNow
    {
        get
        {
            if (isWormholePortal) return gameObject.activeInHierarchy && Level04SessionState.SharedWormholeOpened;
            return boss != null && boss.IsVictory && !Level04SessionState.EntrustEndingFinalized;
        }
    }

    private void Awake()
    {
        talkFrames = NeonGlassArt.Frames("Talk", 8);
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
        if (talkBubbleRenderer != null)
        {
            bool show = CanInteractNow;
            talkBubbleRenderer.enabled = show;
            if (show && talkFrames != null && talkFrames.Length > 0)
            {
                int idx = Mathf.FloorToInt(Time.time * 8f) % talkFrames.Length;
                if (talkFrames[idx] != null) talkBubbleRenderer.sprite = talkFrames[idx];
            }
        }
    }

    public void ExecuteInteraction(HajimiPlayerController player)
    {
        if (player == null) return;
        Level04PlayerHUDAndSkills hud = player.GetComponent<Level04PlayerHUDAndSkills>();

        if (isWormholePortal)
        {
            PlayerTestHealth hp = player.GetComponent<PlayerTestHealth>();
            PlayerExtraActions extra = player.GetComponent<PlayerExtraActions>();
            Level04SessionState.RecordLevel5WormholeEntry(hp != null ? hp.CurrentLives : 9, extra != null ? extra.Energy : 35f);
            if (XuScene.TryOpen("Level05_Graybox"))
            {
                return;
            }
            else if (hud != null)
            {
                hud.ShowToast("已正式写入第五关入口状态（持有 8/9 碎片 + 四项主动技能 + 当前装备与鱼干币）！");
            }
            return;
        }

        if (requiredToken != null && !requiredToken.IsCollected)
        {
            if (hud != null) hud.ShowToast("圆头猫：“先接住那枚发光的哈气信物吧，再告诉我你的决定。”");
            return;
        }

        if (hud != null) hud.OpenDualEndingChoiceModal();
    }
}
}
