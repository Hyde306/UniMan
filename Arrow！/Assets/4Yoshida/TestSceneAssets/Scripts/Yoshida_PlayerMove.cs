using System.Collections.Generic;
using UnityEngine;

namespace Yoshida.TestScene
{
    /// <summary>
    /// 左右に動くプレイヤー（対戦用）。
    /// ・方向キー：最初の 1 回で動き出し、以降は押すたびに左右反転
    /// ・ダッシュキー：押している間だけ速くなる
    /// ・プレイヤー同士がぶつかると、速さと向きに応じて弾き合う
    /// 縦位置は開始時の高さ（レーン）に戻ろうとする。操作キーはインスペクターで変更できる。
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class Yoshida_PlayerMove : MonoBehaviour
    {
        [Header("移動")]
        [SerializeField, Min(0f)] private float moveSpeed = 5f;
        [SerializeField, Min(0f)] private float dashSpeed = 10f;

        [Tooltip("最初に動く向き（1 = 右、-1 = 左）")]
        [SerializeField] private int startDirection = 1;

        [Tooltip("押されて縦にずれたとき、元の高さに戻る速さ")]
        [SerializeField, Min(0f)] private float verticalRecoverySpeed = 4f;

        [Header("操作")]
        [SerializeField] private Yoshida_InputButton directionKey = Yoshida_InputButton.Space;
        [SerializeField] private Yoshida_InputButton dashKey = Yoshida_InputButton.LeftShift;

        [Header("当たり判定")]
        [Tooltip("このタグのものは「止まる壁」として扱わず、そのまま接触する（ゲームオーバー判定用）")]
        [SerializeField] private string passThroughTag = "GameOver";

        [Header("プレイヤー同士の衝突")]
        [SerializeField, Min(0f)] private float knockbackForce = 10f;
        [SerializeField, Min(0f)] private float dashKnockbackForce = 20f;
        [SerializeField, Min(0f)] private float knockbackDuration = 0.2f;
        [SerializeField, Min(0f)] private float facingBonus = 0.2f;
        [SerializeField, Min(0f)] private float selfRecoil = 0.25f;
        [SerializeField, Min(0f)] private float minimumImpactSpeed = 0.5f;

        private const float Skin = 0.01f;

        private readonly List<RaycastHit2D> obstacleHits = new List<RaycastHit2D>(8);
        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private SpriteRenderer playerSprite;
        private PhysicsMaterial2D contactMaterial;
        private ContactFilter2D solidColliders;
        private bool rightFacingFlip;
        private float laneY;
        private int moveDirection;
        private int facingDirection;
        private bool isMoving;
        private bool dashHeld;
        private Vector2 velocityBeforeStep;
        private double resolvedAt = double.NegativeInfinity;
        private float knockbackRemaining;
        private float knockbackElapsed;
        private float knockbackPeakSpeed;
        private Vector2 knockbackDirection;

        /// <summary>false にすると入力を受け付けない（カウントダウン中など）。</summary>
        public bool InputEnabled { get; set; } = true;
        public bool IsMoving => isMoving;
        public bool IsDashing => isMoving && dashHeld;
        public int MoveDirection => moveDirection;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            playerSprite = GetComponent<SpriteRenderer>();

            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            contactMaterial = new PhysicsMaterial2D("Yoshida Player Contact")
            {
                friction = 0f,
                bounciness = 0f
            };
            bodyCollider.sharedMaterial = contactMaterial;

            laneY = body.position.y;
            moveDirection = startDirection >= 0 ? 1 : -1;
            if (playerSprite != null)
            {
                rightFacingFlip = playerSprite.flipX ^ (moveDirection < 0);
            }

            FaceMoveDirection();
            solidColliders = new ContactFilter2D { useTriggers = false };
        }

        private void OnDestroy()
        {
            if (contactMaterial != null)
            {
                Destroy(contactMaterial);
            }
        }

        private void Update()
        {
            if (Time.timeScale == 0f || !InputEnabled)
            {
                dashHeld = false;
                return;
            }

            if (Yoshida_Input.GetButtonDown(directionKey))
            {
                if (isMoving)
                {
                    moveDirection *= -1;
                }

                isMoving = true;
                if (knockbackRemaining <= 0f)
                {
                    FaceMoveDirection();
                }
            }

            dashHeld = Yoshida_Input.GetButton(dashKey);
        }

        private void FixedUpdate()
        {
            Vector2 velocity = GetMoveVelocity();
            if (knockbackRemaining > 0f)
            {
                float remaining = knockbackDuration > 0f ? Mathf.Clamp01(knockbackRemaining / knockbackDuration) : 0f;
                velocity = knockbackDirection * (knockbackPeakSpeed * Mathf.SmoothStep(0f, 1f, remaining));
                knockbackElapsed += Time.fixedDeltaTime;
                knockbackRemaining = knockbackDuration - knockbackElapsed;
            }
            else
            {
                FaceMoveDirection();
            }

            // 衝突の前に記録し、両者の押し返しに同じ時点の速度を使う。
            velocityBeforeStep = StopAtObstacles(velocity);
            body.linearVelocity = velocityBeforeStep;
        }

        /// <summary>移動方向を外から変える（1 = 右、-1 = 左）。</summary>
        public void SetDirection(int direction)
        {
            moveDirection = direction >= 0 ? 1 : -1;
            if (knockbackRemaining <= 0f)
            {
                FaceMoveDirection();
            }
        }

        /// <summary>外から動き出させる／止める。</summary>
        public void SetMoving(bool moving)
        {
            isMoving = moving;
        }

        private Vector2 GetMoveVelocity()
        {
            float speed = dashHeld ? dashSpeed : moveSpeed;
            float x = isMoving ? speed * moveDirection : 0f;
            float y = Mathf.Clamp(
                (laneY - body.position.y) / Time.fixedDeltaTime,
                -verticalRecoverySpeed, verticalRecoverySpeed);
            return new Vector2(x, y);
        }

        /// <summary>壁や箱に当たる手前で止まるよう、横方向の速度を削る。</summary>
        private Vector2 StopAtObstacles(Vector2 velocity)
        {
            if (Mathf.Abs(velocity.x) < 0.001f)
            {
                return velocity;
            }

            float step = Time.fixedDeltaTime;
            Vector2 direction = velocity.x > 0f ? Vector2.right : Vector2.left;
            float travel = Mathf.Abs(velocity.x) * step;
            int hitCount = body.Cast(direction, solidColliders, obstacleHits, travel + Skin);

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = obstacleHits[i];
                if (ShouldPassThrough(hit))
                {
                    continue;
                }

                if (hit.distance <= Skin)
                {
                    ColliderDistance2D separation = bodyCollider.Distance(hit.collider);
                    if (!separation.isValid || Vector2.Dot(direction, separation.normal) >= -0.01f)
                    {
                        continue;
                    }
                }
                else if (Vector2.Dot(direction, hit.normal) >= -0.01f)
                {
                    continue;
                }

                travel = Mathf.Min(travel, Mathf.Max(0f, hit.distance - Skin));
            }

            velocity.x = direction.x * travel / step;
            return velocity;
        }

        private bool ShouldPassThrough(RaycastHit2D hit)
        {
            if (!string.IsNullOrEmpty(passThroughTag) && hit.collider.CompareTag(passThroughTag))
            {
                return true;
            }

            // プレイヤー同士は止まらずにぶつかって弾き合う。
            return hit.rigidbody != null && hit.rigidbody.TryGetComponent<Yoshida_PlayerMove>(out _);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (Time.timeScale == 0f || collision.contactCount == 0 || collision.rigidbody == null ||
                !collision.rigidbody.TryGetComponent(out Yoshida_PlayerMove other) || !other.isActiveAndEnabled)
            {
                return;
            }

            double now = Time.fixedTimeAsDouble;
            if (resolvedAt == now && other.resolvedAt == now)
            {
                return;
            }

            Vector2 normal = collision.GetContact(0).normal;
            Vector2 awayFromOther = (Vector2)(bodyCollider.bounds.center - other.bodyCollider.bounds.center);
            if (Vector2.Dot(normal, awayFromOther) < 0f)
            {
                normal = -normal;
            }

            float myApproach = Vector2.Dot(velocityBeforeStep, -normal);
            float otherApproach = Vector2.Dot(other.velocityBeforeStep, normal);
            float closingSpeed = myApproach + otherApproach;
            if (closingSpeed <= Mathf.Max(minimumImpactSpeed, other.minimumImpactSpeed))
            {
                return;
            }

            float approachSpeed = Mathf.Max(0f, myApproach) + Mathf.Max(0f, otherApproach);
            float closingRatio = Mathf.Clamp01(closingSpeed / approachSpeed);
            float myImpact = GetImpactSpeed(myApproach, -normal) * closingRatio;
            float otherImpact = other.GetImpactSpeed(otherApproach, normal) * closingRatio;
            resolvedAt = now;
            other.resolvedAt = now;
            StartKnockback(normal, otherImpact + myImpact * selfRecoil);
            other.StartKnockback(-normal, myImpact + otherImpact * other.selfRecoil);
        }

        private float GetImpactSpeed(float approach, Vector2 towardOpponent)
        {
            if (approach <= 0f)
            {
                return 0f;
            }

            float fullSpeed = Mathf.Abs(velocityBeforeStep.x);
            float speedRatio = Mathf.InverseLerp(moveSpeed, Mathf.Max(moveSpeed + 0.01f, dashSpeed), fullSpeed);
            float baseImpact = Mathf.Lerp(knockbackForce, dashKnockbackForce, speedRatio);
            float alignment = Mathf.Clamp01(towardOpponent.x * facingDirection);
            float referenceSpeed = Mathf.Max(0.01f, Mathf.Max(fullSpeed, moveSpeed));
            return approach / referenceSpeed * baseImpact * (1f + alignment * facingBonus);
        }

        private void StartKnockback(Vector2 direction, float speed)
        {
            knockbackDirection = direction;
            knockbackPeakSpeed = speed;
            knockbackElapsed = 0f;
            knockbackRemaining = knockbackDuration;
        }

        private void FaceMoveDirection()
        {
            facingDirection = moveDirection;
            if (playerSprite != null)
            {
                playerSprite.flipX = rightFacingFlip ^ (facingDirection < 0);
            }
        }
    }
}
