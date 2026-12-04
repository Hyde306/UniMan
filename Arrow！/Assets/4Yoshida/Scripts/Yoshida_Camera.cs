using UnityEngine;

// プレイヤーを縦方向に追いかけるカメラ。カメラに付けて target を設定する（未設定なら Player タグを探す）。
[DisallowMultipleComponent]
public sealed class Yoshida_Camera : MonoBehaviour
{
    [Tooltip("追いかける対象。未設定なら Player タグのオブジェクトを自動で探す")]
    [SerializeField] private Transform target;

    [Tooltip("対象からどれだけ上を映すか")]
    [SerializeField] private float verticalOffset = 3f;

    [SerializeField, Min(0.01f)] private float smoothTime = 0.15f;

    [Tooltip("ON にするとカメラは下に戻らない")]
    [SerializeField] private bool neverMoveDown = true;

    private float yVelocity;
    private float minimumY;

    public Transform Target
    {
        get => target;
        set => target = value;
    }

    private void Awake()
    {
        minimumY = transform.position.y;

        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                target = player.transform;
            }
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        float desiredY = target.position.y + verticalOffset;
        if (neverMoveDown)
        {
            desiredY = Mathf.Max(minimumY, desiredY);
        }

        Vector3 position = transform.position;
        position.y = Mathf.SmoothDamp(position.y, desiredY, ref yVelocity, smoothTime);
        transform.position = position;

        if (neverMoveDown)
        {
            minimumY = Mathf.Max(minimumY, position.y);
        }
    }

    /// <summary>カメラ位置を今の対象位置へ即座に合わせる（リスポーン時など）。</summary>
    public void SnapToTarget()
    {
        if (target == null)
        {
            return;
        }

        Vector3 position = transform.position;
        position.y = target.position.y + verticalOffset;
        transform.position = position;
        minimumY = position.y;
        yVelocity = 0f;
    }
}
