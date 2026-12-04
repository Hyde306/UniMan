using UnityEngine;

namespace Yoshida.TestScene
{
    /// <summary>
    /// 一定の速さで動き続けるオブジェクト（Kinematic の Rigidbody2D で動かす）。
    /// BackgroundManager がステージ区間に自動で付けるほか、手動で好きなオブジェクトに付けてもよい。
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Yoshida_AutoScroll : MonoBehaviour
    {
        [Tooltip("動く向き")]
        [SerializeField] private Vector2 direction = Vector2.down;

        [Tooltip("1 秒あたりに動く距離")]
        [SerializeField, Min(0f)] private float speed;

        private Rigidbody2D body;

        public float Speed => speed;
        public Vector2 Direction => direction;
        public float CenterY => body != null ? body.position.y : transform.position.y;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private void OnEnable()
        {
            ApplyVelocity();
        }

        public void SetSpeed(float newSpeed)
        {
            speed = Mathf.Max(0f, newSpeed);
            ApplyVelocity();
        }

        public void SetDirection(Vector2 newDirection)
        {
            direction = newDirection;
            ApplyVelocity();
        }

        private void ApplyVelocity()
        {
            if (body != null)
            {
                body.linearVelocity = direction.normalized * speed;
            }
        }

        private void OnValidate()
        {
            if (Application.isPlaying)
            {
                ApplyVelocity();
            }
        }
    }
}
