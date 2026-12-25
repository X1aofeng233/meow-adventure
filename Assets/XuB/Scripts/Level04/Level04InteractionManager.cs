using System.Collections.Generic;
using UnityEngine;

namespace CatAdventure.XuB
{
public interface ILevel04Interactable
{
    Vector2 InteractionPoint { get; }
    float InteractionRadius { get; }
    string PromptText { get; }
    bool CanInteractNow { get; }
    void ExecuteInteraction(HajimiPlayerController player);
}

/// <summary>
/// Central E-key dispatcher enforcing Level 4 V2 anti-misinput rules (L04 04, L04 06, L04 07):
/// 1. When overlapping multiple triggers (e.g. Bell + Rope Knot in R3, Shop + Exit in R5), ONLY the single nearest available action is displayed and executed.
/// 2. Holding E continuously NEVER triggers a second action; E must be physically released after any interaction or UI close before re-triggering.
/// </summary>
public class Level04InteractionManager : MonoBehaviour
{
    public static Level04InteractionManager Instance { get; private set; }
    private static readonly List<ILevel04Interactable> Registered = new List<ILevel04Interactable>();

    public ILevel04Interactable CurrentCandidate { get; private set; }
    public bool ModalLockActive { get; private set; }
    private bool requireKeyRelease;

    private HajimiPlayerController player;
    private GameObject floatingPromptObj;
    private SpriteRenderer floatingIconRenderer;
    private Sprite iconReady;
    private Sprite iconPressed;

    public static void Register(ILevel04Interactable item)
    {
        if (item != null && !Registered.Contains(item)) Registered.Add(item);
    }

    public static void Unregister(ILevel04Interactable item)
    {
        Registered.Remove(item);
    }

    private void Awake()
    {
        Instance = this;
        iconReady = Level04ArtLibrary.LoadSprite("00_跨关通用/独立部件/UI_E键_可交互");
        iconPressed = Level04ArtLibrary.LoadSprite("00_跨关通用/独立部件/UI_E键_按下");

        floatingPromptObj = new GameObject("FloatingEKeyPrompt");
        floatingPromptObj.transform.SetParent(transform, false);
        floatingIconRenderer = floatingPromptObj.AddComponent<SpriteRenderer>();
        floatingIconRenderer.sprite = iconReady;
        floatingIconRenderer.sortingOrder = 120;
        floatingPromptObj.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
        floatingPromptObj.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void SetModalLock(bool locked)
    {
        ModalLockActive = locked;
        requireKeyRelease = true;
    }

    public void RequireReleaseBeforeNextInteraction()
    {
        requireKeyRelease = true;
    }

    private void Update()
    {
        if (!Input.GetKey(KeyCode.E))
        {
            requireKeyRelease = false;
        }

        if (ModalLockActive)
        {
            CurrentCandidate = null;
            if (floatingPromptObj != null) floatingPromptObj.SetActive(false);
            return;
        }

        if (player == null) player = FindObjectOfType<HajimiPlayerController>();
        if (player == null) return;

        Vector2 pPos = player.transform.position;
        ILevel04Interactable best = null;
        float bestDistSq = float.MaxValue;

        for (int i = Registered.Count - 1; i >= 0; i--)
        {
            ILevel04Interactable item = Registered[i];
            if (item == null || (item as Object) == null)
            {
                Registered.RemoveAt(i);
                continue;
            }
            if (!item.CanInteractNow) continue;
            float r = Mathf.Max(0.4f, item.InteractionRadius);
            float dSq = (item.InteractionPoint - pPos).sqrMagnitude;
            if(gameObject.scene.name.StartsWith("Level03")){
 r=Mathf.Min(1.2f,r);
 if(OneWayPipePortal.Busy||Physics2D.Linecast(pPos,item.InteractionPoint,1<<6).collider)continue;
 if(Mathf.Abs(dSq-bestDistSq)<.0001f&&best is OneWayPipePortal&&item is LureBellDevice)bestDistSq=dSq+.001f;
 }
 if (dSq <= r * r && dSq < bestDistSq)
            {
                bestDistSq = dSq;
                best = item;
            }
        }

        CurrentCandidate = best;

        if (floatingPromptObj != null)
        {
            if (best != null)
            {
                floatingPromptObj.SetActive(true);
                float bob = Mathf.Sin(Time.time * 5.5f) * 0.07f;
                floatingPromptObj.transform.position = new Vector3(best.InteractionPoint.x, best.InteractionPoint.y + 0.85f + bob, 0f);
                floatingIconRenderer.sprite = (requireKeyRelease && Input.GetKey(KeyCode.E)) ? iconPressed : iconReady;
            }
            else
            {
                floatingPromptObj.SetActive(false);
            }
        }

        if (best != null && !requireKeyRelease && Input.GetKeyDown(KeyCode.E))
        {
            requireKeyRelease = true;
            best.ExecuteInteraction(player);
        }
    }
}
}
