using System.Collections;
using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// One-way Pipe Portal (A, B, C, D in Level 4):
/// - Bound to E key; 0.4s transition (D-57).
/// - Exit never auto-reverse-teleports; holding E cannot loop-teleport (L04 06).
/// - Respects Level04SessionState.PipesEnabled so disabling pipes lets testers verify 100% walkable fallback routes.
/// </summary>
public class OneWayPipePortal : MonoBehaviour, ILevel04Interactable
{
    public string pipeCode = "A";
    public Vector2 entryInteractPoint;
    public Vector2 exitDestination;
    public float transitionDuration = 0.40f;
    public float interactionRadius = 1.25f;
    public bool lockedByStepButton = false;
    public string lockedHintText = "[管道未通电] 先拉左侧 A 铃引工帽猫踩亮踏钮";
    public SpriteRenderer entryBadgeRenderer;
    public PipeConduitConnector conduitConnector;

    private static bool isTransitioning; public static bool Busy => isTransitioning; public System.Action onEnter, onArrive;

    public Vector2 InteractionPoint { get { return entryInteractPoint; } }
    public float InteractionRadius { get { return interactionRadius; } }
    public string PromptText { get { return lockedByStepButton ? lockedHintText : ("[E] 进入 " + pipeCode + " 管道（通行）"); } }
    public bool CanInteractNow { get { return Level04SessionState.PipesEnabled && !isTransitioning && !lockedByStepButton; } }

    private void OnEnable()
    {
        Level04InteractionManager.Register(this);
    }

    private void OnDisable()
    {
        Level04InteractionManager.Unregister(this);
        isTransitioning = false;
    }

    private void Update()
    {
        if (entryBadgeRenderer != null)
        {
            entryBadgeRenderer.color = (Level04SessionState.PipesEnabled && !lockedByStepButton)
                ? new Color(0.25f, 0.95f, 0.78f, 1f)
                : new Color(0.45f, 0.45f, 0.50f, 0.55f);
        }
    }

    public void ExecuteInteraction(HajimiPlayerController player)
    {
        if (player == null || !CanInteractNow || player.IsAttacking) return;
        StartCoroutine(PipeTravelRoutine(player));
    }

    private IEnumerator PipeTravelRoutine(HajimiPlayerController player)
    {
        isTransitioning = true; onEnter?.Invoke(); player.GetComponent<OwlFlight>()?.StopFlight(); player.enabled=false;
        if (Level04InteractionManager.Instance != null)
            Level04InteractionManager.Instance.RequireReleaseBeforeNextInteraction();

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        SpriteRenderer sr = player.spriteRenderer != null ? player.spriteRenderer : player.GetComponentInChildren<SpriteRenderer>();

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.simulated = false;
        }
        if (sr != null) sr.enabled = false;

        if (conduitConnector == null) conduitConnector = GetComponent<PipeConduitConnector>();
        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = transitionDuration>.8f?Mathf.Clamp01((elapsed-.2f)/.45f):Mathf.Clamp01(elapsed / Mathf.Max(0.05f, transitionDuration));
            if (conduitConnector != null)
            {
                conduitConnector.UpdateShuttleProgress(true, t);
                if (player != null) player.transform.position = conduitConnector.EvaluatePolyline(t);
            }
            yield return null;
        }
        if (conduitConnector != null) conduitConnector.UpdateShuttleProgress(false, 1f);

        if (player != null)
        {
            player.transform.position = new Vector3(exitDestination.x, exitDestination.y, player.transform.position.z);
            if (rb != null)
            {
                rb.position = exitDestination;
                rb.velocity = new Vector2(0f, 3.2f); // Crisp pop-out hop from connected pipe exit!
                rb.simulated = true;
            }
            Physics2D.SyncTransforms();
            if (sr != null) sr.enabled = true; player.enabled=true;player.GetComponent<PlayerTestHealth>()?.PipeProtection();
        }

        if (Level04InteractionManager.Instance != null)
            Level04InteractionManager.Instance.RequireReleaseBeforeNextInteraction();

        isTransitioning = false; onArrive?.Invoke();
    }
}
}
