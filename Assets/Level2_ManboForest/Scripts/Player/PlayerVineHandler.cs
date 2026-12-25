using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Level2ManboForest
{
    /// <summary>
    /// Non-invasive Level 2 add-on for HajimiPlayer v1.1:
    /// 1. Vine climbing (auto-grab in air or W/S grab, W/S climb, Space+A/D leap off & reset double jump).
    /// 2. OneWayPlatform drop-through (S + Space).
    /// Works without modifying teammates' HajimiPlayerController.cs.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(HajimiPlayerController))]
    public class PlayerVineHandler : MonoBehaviour
    {
        [Header("Vine Climbing")]
        public float climbSpeed = 4.6f;
        public float vineJumpUpSpeed = 10.2f;
        public float vineJumpSideSpeed = 6.2f;
        public float regrabCooldown = 0.24f;
        public string vineTag = "Vine";

        [Header("One-Way Platform Drop-Through (S + Space)")]
        public float dropThroughDuration = 0.28f;

        [Header("Read-Only State")]
        [SerializeField] private bool isOnVine;

        private Rigidbody2D body;
        private BoxCollider2D box;
        private HajimiPlayerController controller;
        private PlayerTestHealth health;
        private PlayerExtraActions extraActions;

        private float savedGravityScale = 3f;
        private float regrabBlockedUntil;
        private Collider2D currentVine;
        private readonly List<Collider2D> overlappingVines = new List<Collider2D>();
        private readonly RaycastHit2D[] dropHits = new RaycastHit2D[8];

        public bool IsOnVine { get { return isOnVine; } }

        // C01 timings are in milliseconds, including the long resting poses.
        private class Clip
        {
            readonly Sprite[] frames;
            readonly int[] ends;
            readonly int length;
            public Clip(string name, params int[] ms)
            {
                frames=new Sprite[ms.Length];
                ends=new int[ms.Length];
                for(int i=0;i<ms.Length;i++)
                {
                    frames[i]=Resources.Load<Sprite>("Forest/"+name+(i+1).ToString("00"));
                    length+=ms[i];
                    ends[i]=length;
                }
            }
            public Sprite Sample(float seconds)
            {
                int t=(int)(seconds*1000)%length;
                for(int i=0;i<ends.Length;i++) if(t<ends[i]) return frames[i];
                return frames[0];
            }
        }
        Clip climb,hold,slide,leap;
        float jumpedAt=-1;
        void LateUpdate()
        {
            // Let the player read Space first, then consume the queued jump only
            // when the chord is used on a supporting one-way platform.
            if (!isOnVine && !health.ControlsBlocked && !extraActions.BlocksController)
                TryOneWayDropThrough();

            if(!controller.spriteRenderer || health.IsDead || extraActions.IsPitSequence) return;
            if(isOnVine)
            {
                var clip=Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?climb:
                    Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?slide:hold;
                controller.spriteRenderer.sprite=clip.Sample(Time.time);
            }
            else if(Time.time-jumpedAt<.2f && !controller.IsGrounded)
                controller.spriteRenderer.sprite=leap.Sample(Time.time-jumpedAt);
        }

        private void Awake()
        {
            climb=new Clip("Climb",85,85,80,85,85,80);
            hold=new Clip("Hold",340,120,340);
            slide=new Clip("Slide",130,70,130);
            leap=new Clip("Leap",60,65,75);
            body = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            controller = GetComponent<HajimiPlayerController>();
            health = GetComponent<PlayerTestHealth>();
            extraActions = GetComponent<PlayerExtraActions>();
            savedGravityScale = body.gravityScale > 0.01f ? body.gravityScale : 3f;
        }

        private void Update()
        {
            if (health != null && (health.IsDead || health.ControlsBlocked))
            {
                if (isOnVine) DetachFromVine(false, 0f);
                return;
            }
            if (extraActions != null && extraActions.IsPitSequence)
            {
                if (isOnVine) DetachFromVine(false, 0f);
                return;
            }

            if (isOnVine)
            {
                HandleVineInput();
            }
            else
            {
                TryAutoOrInputGrabVine();
            }
        }

        private void FixedUpdate()
        {
            if (!isOnVine) return;
            if (currentVine == null || !currentVine.enabled)
            {
                DetachFromVine(false, 0f);
                return;
            }

            float v = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);

            Bounds vb = currentVine.bounds;
            float clampedY = Mathf.Clamp(body.position.y + v * climbSpeed * Time.fixedDeltaTime, vb.min.y + 0.15f, vb.max.y - 0.15f);
            float targetX = Mathf.Lerp(body.position.x, vb.center.x, 14f * Time.fixedDeltaTime);
            body.velocity = Vector2.zero;
            body.MovePosition(new Vector2(targetX, clampedY));
        }

        private void HandleVineInput()
        {
            float h = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);

            if (h != 0f && controller != null && controller.spriteRenderer != null)
            {
                controller.spriteRenderer.flipX = h < 0f;
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                DetachFromVine(true, h);
            }
        }

        private void TryAutoOrInputGrabVine()
        {
            if (Time.time < regrabBlockedUntil) return;
            overlappingVines.RemoveAll(c => c == null || !c.enabled);
            if (overlappingVines.Count == 0) return;

            bool wantsGrab = !controller.IsGrounded
                          || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)
                          || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            if (!wantsGrab) return;

            AttachToVine(overlappingVines[0]);
        }

        private void AttachToVine(Collider2D vine)
        {
            isOnVine = true;
            currentVine = vine;
            savedGravityScale = body.gravityScale > 0.01f ? body.gravityScale : 3f;
            body.gravityScale = 0f;
            body.velocity = Vector2.zero;

            if (controller != null)
            {
                controller.ResetTestActions();
                controller.enabled = false;
                controller.PlayExtraAnimation("Idle");
            }
        }

        private void DetachFromVine(bool withJump, float sideDir)
        {
            isOnVine = false;
            currentVine = null;
            regrabBlockedUntil = Time.time + regrabCooldown;
            body.gravityScale = savedGravityScale;

            if (controller != null)
            {
                controller.enabled = true;
                controller.ResetTestActions(); // Resets double jump count!
            }

            if (withJump)
            {
                jumpedAt=Time.time;
                body.velocity = new Vector2(sideDir * vineJumpSideSpeed, vineJumpUpSpeed);
                if (controller != null) controller.PlayExtraAnimation("Jump");
            }
        }

        private void TryOneWayDropThrough()
        {
            if (!controller.IsGrounded) return;
            bool holdingDown = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            if (!holdingDown || !Input.GetKeyDown(KeyCode.Space)) return;

            ContactFilter2D filter = new ContactFilter2D();
            filter.SetLayerMask(controller.groundLayer);
            filter.useTriggers = false;
            int count = box.Cast(Vector2.down, filter, dropHits, controller.groundCheckDistance);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = dropHits[i].collider;
                if (dropHits[i].normal.y > .65f && col != null && col.usedByEffector &&
                    col.TryGetComponent<PlatformEffector2D>(out var effector) && effector.useOneWay)
                {
                    float horizontalSpeed = body.velocity.x;
                    controller.ResetTestActions();
                    StartCoroutine(DropThroughRoutine(col));
                    body.velocity = new Vector2(horizontalSpeed, -2.5f);
                    break;
                }
            }
        }

        private IEnumerator DropThroughRoutine(Collider2D platformCol)
        {
            Physics2D.IgnoreCollision(box, platformCol, true);
            yield return new WaitForSeconds(dropThroughDuration);
            if (box != null && platformCol != null)
            {
                Physics2D.IgnoreCollision(box, platformCol, false);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other != null && other.CompareTag(vineTag) && !overlappingVines.Contains(other))
            {
                overlappingVines.Add(other);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other != null)
            {
                overlappingVines.Remove(other);
                if (isOnVine && other == currentVine)
                {
                    DetachFromVine(false, 0f);
                }
            }
        }
    }
}
