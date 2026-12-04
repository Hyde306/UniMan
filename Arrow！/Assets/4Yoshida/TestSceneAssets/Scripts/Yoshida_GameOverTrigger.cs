using UnityEngine;
using UnityEngine.Events;

namespace Yoshida.TestScene
{
    /// <summary>
    /// プレイヤーに付ける。gameOverTag の付いたものに触れたら Yoshida_GameOverManager に負けを報告する。
    /// プレイヤー番号・名前・色・勝利パネルはインスペクターで設定する（オブジェクト名は見ない）。
    /// </summary>
    [DisallowMultipleComponent]
    public class Yoshida_GameOverTrigger : MonoBehaviour
    {
        [Header("プレイヤー情報")]
        [Tooltip("プレイヤー番号（1, 2, 3 ...）")]
        [SerializeField, Min(1)] private int playerNumber = 1;

        [Tooltip("勝利テキストに使う名前。空なら「Player + 番号」")]
        [SerializeField] private string displayName;

        [Tooltip("勝利テキストの文字色")]
        [SerializeField] private Color playerColor = Color.white;

        [Tooltip("勝者画像に使うスプライト。空ならこのオブジェクトの SpriteRenderer の画像を使う")]
        [SerializeField] private Sprite portrait;

        [Tooltip("このプレイヤーが勝ったときに表示するパネル（任意）。開始時は自動で非表示になる")]
        [SerializeField] private GameObject winPanel;

        [Header("ゲームオーバー判定")]
        [Tooltip("未設定ならシーン内から自動で探す")]
        [SerializeField] private Yoshida_GameOverManager gameOverManager;

        [Tooltip("このタグのコライダーに触れたら負け")]
        [SerializeField] private string gameOverTag = "GameOver";

        [Header("イベント")]
        [Tooltip("このプレイヤーが負けた瞬間に呼ばれる（効果音・エフェクトなど）")]
        [SerializeField] private UnityEvent onDefeated = new UnityEvent();

        public int PlayerNumber => playerNumber;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? "Player" + playerNumber : displayName;
        public Color PlayerColor => playerColor;
        public GameObject WinPanel => winPanel;
        public string GameOverTag => gameOverTag;
        public bool IsDefeated { get; private set; }

        public Sprite Portrait
        {
            get
            {
                if (portrait != null)
                {
                    return portrait;
                }

                SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
                return spriteRenderer != null ? spriteRenderer.sprite : null;
            }
        }

        private void Awake()
        {
            if (winPanel != null)
            {
                winPanel.SetActive(false);
            }

            if (gameOverManager == null)
            {
                gameOverManager = FindFirstObjectByType<Yoshida_GameOverManager>();
            }

            if (gameOverManager == null)
            {
                Debug.LogWarning($"[Yoshida] {name}: シーンに Yoshida_GameOverManager がありません。負けても画面は切り替わりません。", this);
            }
        }

        private void OnEnable()
        {
            if (gameOverManager != null)
            {
                gameOverManager.Register(this);
            }
        }

        private void OnDisable()
        {
            if (gameOverManager != null)
            {
                gameOverManager.Unregister(this);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (IsGameOverObject(collision.collider))
            {
                Defeat();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsGameOverObject(other))
            {
                Defeat();
            }
        }

        /// <summary>このプレイヤーを負けにする。落下判定など、他のスクリプトから呼んでもよい。</summary>
        public void Defeat()
        {
            if (IsDefeated)
            {
                return;
            }

            if (gameOverManager != null)
            {
                gameOverManager.GameOver(this);
            }
            else
            {
                MarkDefeated();
            }
        }

        /// <summary>GameOverManager から呼ばれる。負け状態にしてイベントを出す。</summary>
        internal void MarkDefeated()
        {
            if (IsDefeated)
            {
                return;
            }

            IsDefeated = true;
            onDefeated.Invoke();
        }

        private bool IsGameOverObject(Collider2D other)
        {
            return other != null && !string.IsNullOrEmpty(gameOverTag) && other.CompareTag(gameOverTag);
        }
    }
}
