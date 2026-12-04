using UnityEngine;
using UnityEngine.Events;
using Yoshida;

// 左右の進行方向を切り替えながら常に上へ進むプレイヤー（縦スクロール用）。
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
[DisallowMultipleComponent]
public sealed class Yoshida_Player : MonoBehaviour
{
    [Header("移動")]
    [SerializeField, Min(0.1f)] private float speed = 7f;
    [SerializeField, Range(5f, 80f)] private float diagonalAngle = 45f;
    [SerializeField, Min(1f)] private float visualTurnSpeed = 2400f;
    [SerializeField] private bool snapVisualRotation = true;

    [Tooltip("向きに合わせて回転させる見た目（任意）")]
    [SerializeField] private Transform visual;

    [Header("入力")]
    [SerializeField] private Yoshida_InputButton turnButton = Yoshida_InputButton.Space;
    [SerializeField] private bool allowMouseClick = true;

    [Header("当たり判定")]
    [Tooltip("このタグのコライダーを壁・障害物として扱う")]
    [SerializeField] private string wallTag = "Wall";

    [Header("ゲームオーバー")]
    [Tooltip("未設定なら MainCamera")]
    [SerializeField] private UnityEngine.Camera gameplayCamera;
    [SerializeField, Min(1f)] private float deathDistanceBelowCamera = 7f;
    [SerializeField] private Yoshida_InputButton restartButton = Yoshida_InputButton.R;

    [Tooltip("死んだ瞬間に呼ばれる（ゲームオーバー画面の表示など）")]
    [SerializeField] private UnityEvent onDied = new UnityEvent();

    private Rigidbody2D body;
    private int horizontalDirection = 1;
    private Vector2 moveDirection;
    private Vector2 wallDirection;
    private Vector2 wallNormal;
    private bool touchingWall;
    private bool dead;

    public bool IsDead => dead;
    public UnityEvent OnDied => onDied;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.freezeRotation = true;

        if (gameplayCamera == null)
        {
            gameplayCamera = UnityEngine.Camera.main;
        }

        RefreshInputDirection();
        UpdateVisualDirection(true);
    }

    private void Update()
    {
        if (dead)
        {
            if (Yoshida_Input.GetButtonDown(restartButton))
            {
                Yoshida_SceneUtility.ReloadCurrentScene();
            }

            return;
        }

        if (Yoshida_Input.GetButtonDown(turnButton) ||
            (allowMouseClick && Yoshida_Input.GetButtonDown(Yoshida_InputButton.MouseLeft)))
        {
            Turn();
        }

        UpdateVisualDirection(false);

        if (gameplayCamera != null &&
            transform.position.y < gameplayCamera.transform.position.y - deathDistanceBelowCamera)
        {
            Die();
        }
    }

    private void FixedUpdate()
    {
        if (dead)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 direction = touchingWall ? wallDirection : moveDirection;
        body.linearVelocity = direction.normalized * speed;
    }

    /// <summary>左右の進行方向を切り替える。ボタン入力以外（UI ボタンなど）から呼んでもよい。</summary>
    public void Turn()
    {
        if (dead)
        {
            return;
        }

        horizontalDirection *= -1;
        RefreshInputDirection();

        // 壁から離れる方向に切り替えたときだけ、壁沿い移動を解除する。
        if (touchingWall && Vector2.Dot(moveDirection, wallNormal) >= 0f)
        {
            touchingWall = false;
        }

        UpdateVisualDirection(true);
    }

    /// <summary>プレイヤーを倒す。他のスクリプトから呼んでもよい。</summary>
    public void Die()
    {
        if (dead)
        {
            return;
        }

        dead = true;
        body.linearVelocity = Vector2.zero;
        Debug.Log($"GAME OVER - {restartButton} キーでリトライ", this);
        onDied.Invoke();
    }

    private void RefreshInputDirection()
    {
        moveDirection = Quaternion.Euler(0f, 0f, -horizontalDirection * diagonalAngle) * Vector2.up;
    }

    private void UpdateVisualDirection(bool forceImmediate)
    {
        if (visual == null)
        {
            return;
        }

        Vector2 direction = touchingWall ? wallDirection : moveDirection;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        Quaternion targetRotation = Quaternion.Euler(0f, 0f, angle);

        if (snapVisualRotation || forceImmediate)
        {
            visual.rotation = targetRotation;
            return;
        }

        visual.rotation = Quaternion.RotateTowards(
            visual.rotation,
            targetRotation,
            visualTurnSpeed * Time.deltaTime);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleWallCollision(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        HandleWallCollision(collision);
    }

    private void HandleWallCollision(Collision2D collision)
    {
        if (dead || !IsWall(collision.gameObject) || collision.contactCount == 0)
        {
            return;
        }

        Vector2 bestSideNormal = Vector2.zero;
        float bestHorizontalScore = 0f;

        for (int index = 0; index < collision.contactCount; index++)
        {
            Vector2 normal = collision.GetContact(index).normal;

            // 障害物の下面に衝突したらゲームオーバー。
            if (normal.y < -0.65f)
            {
                Die();
                return;
            }

            float horizontalScore = Mathf.Abs(normal.x);
            bool movingIntoWall = Vector2.Dot(moveDirection, normal) < 0f;
            if (horizontalScore > 0.35f && movingIntoWall && horizontalScore > bestHorizontalScore)
            {
                bestHorizontalScore = horizontalScore;
                bestSideNormal = normal;
            }
        }

        // 側面にぶつかったら、移動と見た目をその壁と平行に揃える。
        if (bestHorizontalScore > 0f)
        {
            wallNormal = bestSideNormal;
            wallDirection = new Vector2(-wallNormal.y, wallNormal.x).normalized;
            if (wallDirection.y < 0f)
            {
                wallDirection = -wallDirection;
            }

            touchingWall = true;
            body.linearVelocity = wallDirection * speed;
            UpdateVisualDirection(true);
        }
        else
        {
            touchingWall = false;
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (IsWall(collision.gameObject))
        {
            touchingWall = false;
        }
    }

    private bool IsWall(GameObject other)
    {
        return !string.IsNullOrEmpty(wallTag) && other.CompareTag(wallTag);
    }
}
