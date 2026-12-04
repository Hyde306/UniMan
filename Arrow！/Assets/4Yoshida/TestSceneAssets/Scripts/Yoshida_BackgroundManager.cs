using System.Collections.Generic;
using UnityEngine;

namespace Yoshida.TestScene
{
    /// <summary>
    /// 上から下へ流れるステージ区間を、自動で「作る → スクロール → 画面外に出たら消す」。
    /// 空のオブジェクトに付けて、背景と障害物のプレハブを設定するだけで動く。
    /// 基準カメラを設定しなければ MainCamera を使う。区間はこのオブジェクトの位置から上へ並ぶ。
    /// </summary>
    public class Yoshida_BackgroundManager : MonoBehaviour
    {
        [Header("プレハブ")]
        [Tooltip("区間の背景（任意）。blockHeight 倍に拡大して敷く")]
        [SerializeField] private GameObject blankField;

        [Tooltip("ランダムに置く障害物。ルートに SpriteRenderer か BoxCollider2D / CircleCollider2D が必要")]
        [SerializeField] private GameObject[] obstaclePrefabs;

        [Header("障害物を置ける横幅")]
        [Tooltip("左の壁（任意）。設定すると壁の内側にだけ置く")]
        [SerializeField] private BoxCollider2D leftWall;

        [Tooltip("右の壁（任意）")]
        [SerializeField] private BoxCollider2D rightWall;

        [Tooltip("壁を設定しないときの、中心から左右への幅")]
        [SerializeField, Min(0f)] private float halfWidthWithoutWalls = 8f;

        [Tooltip("壁（または端）から空けるすき間")]
        [SerializeField, Min(0f)] private float wallGap = 2f;

        [Header("区間")]
        [Tooltip("1 区間の高さ")]
        [SerializeField, Min(1f)] private float blockHeight = 10f;

        [Tooltip("下に流れる速さ。再生中に変えても反映される")]
        [SerializeField, Min(0f)] private float scrollSpeed = 5f;

        [Tooltip("開始時に作る区間の数")]
        [SerializeField, Min(1)] private int initialSectionCount = 2;

        [Tooltip("最初の何区間を障害物なしにするか")]
        [SerializeField, Min(0)] private int emptySectionsAtStart = 1;

        [Header("障害物の数と間隔")]
        [SerializeField, Min(0)] private int minObstacles;
        [SerializeField, Min(0)] private int maxObstacles = 3;

        [Tooltip("障害物どうし・区間の境目から空ける距離")]
        [SerializeField, Min(0f)] private float obstacleGap = 1.5f;

        [Header("基準カメラ")]
        [Tooltip("この画面の上に区間を作り、下に出たら消す。未設定なら MainCamera")]
        [SerializeField] private UnityEngine.Camera viewCamera;

        private const int MaxPlacementAttempts = 24;
        private const int MaxSpawnPerStep = 32;

        private readonly List<Yoshida_AutoScroll> sections = new List<Yoshida_AutoScroll>();
        private readonly List<Rect> occupied = new List<Rect>();
        private float nextCenterY;
        private float appliedSpeed;
        private bool started;

        public float BlockHeight => blockHeight;
        public int SectionCount => sections.Count;

        public float ScrollSpeed
        {
            get => scrollSpeed;
            set => SetScrollSpeed(value);
        }

        public UnityEngine.Camera ViewCamera
        {
            get => viewCamera;
            set => viewCamera = value;
        }

        private void Start()
        {
            if (viewCamera == null)
            {
                viewCamera = UnityEngine.Camera.main;
            }

            ResetSections();
        }

        private void FixedUpdate()
        {
            if (!started)
            {
                return;
            }

            if (!Mathf.Approximately(appliedSpeed, scrollSpeed))
            {
                SetScrollSpeed(scrollSpeed);
            }

            RemoveMissingSections();
            if (sections.Count > 0)
            {
                // 区間は同じ速さで動くので、一番下の区間から次に作る位置を計算し直す。
                nextCenterY = sections[0].CenterY + sections.Count * blockHeight;
            }

            GetViewRange(out float viewBottom, out float viewTop);
            float halfBlock = blockHeight * 0.5f;

            int spawned = 0;
            while (nextCenterY - halfBlock <= viewTop + blockHeight && spawned < MaxSpawnPerStep)
            {
                SpawnSection(false);
                spawned++;
            }

            while (sections.Count > 1 && sections[0].CenterY + halfBlock < viewBottom - blockHeight)
            {
                RemoveOldestSection();
            }
        }

        /// <summary>今ある区間を全部消して、最初から作り直す。</summary>
        public void ResetSections()
        {
            ClearSections();
            nextCenterY = transform.position.y;

            for (int i = 0; i < initialSectionCount; i++)
            {
                SpawnSection(i < emptySectionsAtStart);
            }

            started = true;
        }

        /// <summary>スクロール速度を変える（今流れている区間にもすぐ反映）。</summary>
        public void SetScrollSpeed(float speed)
        {
            scrollSpeed = Mathf.Max(0f, speed);
            appliedSpeed = scrollSpeed;
            foreach (Yoshida_AutoScroll section in sections)
            {
                if (section != null)
                {
                    section.SetSpeed(scrollSpeed);
                }
            }
        }

        /// <summary>一番上に区間を 1 つ追加する。</summary>
        public GameObject SpawnSection(bool withoutObstacles)
        {
            GameObject section = new GameObject("Stage Section");
            section.transform.SetParent(transform);
            section.transform.position = new Vector3(transform.position.x, nextCenterY, transform.position.z);

            if (blankField != null)
            {
                GameObject field = Instantiate(blankField, section.transform);
                field.transform.localPosition = Vector3.zero;
                field.transform.localScale = Vector3.Scale(field.transform.localScale, new Vector3(blockHeight, blockHeight, 1f));
            }

            Yoshida_AutoScroll scroll = section.AddComponent<Yoshida_AutoScroll>();
            scroll.SetSpeed(scrollSpeed);
            appliedSpeed = scrollSpeed;

            if (!withoutObstacles)
            {
                PlaceObstacles(section.transform);
            }

            sections.Add(scroll);
            nextCenterY += blockHeight;
            return section;
        }

        /// <summary>一番下（古い）区間を消す。</summary>
        public void RemoveOldestSection()
        {
            if (sections.Count == 0)
            {
                return;
            }

            Yoshida_AutoScroll oldest = sections[0];
            sections.RemoveAt(0);
            if (oldest != null)
            {
                // 同じフレーム中に当たり判定が残らないよう、先に無効化してから消す。
                oldest.gameObject.SetActive(false);
                Destroy(oldest.gameObject);
            }
        }

        private void ClearSections()
        {
            while (sections.Count > 0)
            {
                RemoveOldestSection();
            }
        }

        private void RemoveMissingSections()
        {
            sections.RemoveAll(section => section == null);
        }

        private void GetViewRange(out float bottom, out float top)
        {
            if (viewCamera == null)
            {
                viewCamera = UnityEngine.Camera.main;
            }

            if (viewCamera == null)
            {
                float y = transform.position.y;
                bottom = y - blockHeight;
                top = y + blockHeight;
                return;
            }

            float halfHeight = viewCamera.orthographic
                ? viewCamera.orthographicSize
                : Mathf.Abs(viewCamera.transform.position.z - transform.position.z) *
                  Mathf.Tan(viewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float centerY = viewCamera.transform.position.y;
            bottom = centerY - halfHeight;
            top = centerY + halfHeight;
        }

        private void GetHorizontalRange(out float left, out float right)
        {
            float centerX = transform.position.x;
            left = leftWall != null && leftWall.isActiveAndEnabled
                ? leftWall.bounds.max.x
                : centerX - halfWidthWithoutWalls;
            right = rightWall != null && rightWall.isActiveAndEnabled
                ? rightWall.bounds.min.x
                : centerX + halfWidthWithoutWalls;
            left += wallGap;
            right -= wallGap;
        }

        private void PlaceObstacles(Transform section)
        {
            if (obstaclePrefabs == null || obstaclePrefabs.Length == 0 || maxObstacles <= 0)
            {
                return;
            }

            occupied.Clear();
            GetHorizontalRange(out float left, out float right);
            left -= section.position.x;
            right -= section.position.x;
            float verticalEdge = (blockHeight - obstacleGap) * 0.5f;
            int count = Random.Range(Mathf.Min(minObstacles, maxObstacles), maxObstacles + 1);

            for (int i = 0; i < count; i++)
            {
                GameObject prefab = obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)];
                if (prefab == null || !TryGetFootprint(prefab, out Rect footprint))
                {
                    continue;
                }

                if (TryPickPosition(footprint, left, right, verticalEdge, out Vector2 position))
                {
                    GameObject obstacle = Instantiate(prefab, section);
                    obstacle.transform.localPosition = position;
                    obstacle.transform.localRotation = Quaternion.identity;
                }
            }
        }

        /// <summary>プレハブが占める範囲（ピボット基準）を求める。</summary>
        private static bool TryGetFootprint(GameObject prefab, out Rect footprint)
        {
            Vector2 min;
            Vector2 max;

            if (prefab.TryGetComponent(out SpriteRenderer spriteRenderer) && spriteRenderer.sprite != null)
            {
                Sprite sprite = spriteRenderer.sprite;
                if (spriteRenderer.drawMode == SpriteDrawMode.Simple)
                {
                    min = sprite.bounds.min;
                    max = sprite.bounds.max;
                }
                else
                {
                    Vector2 pivot01 = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
                    min = -Vector2.Scale(pivot01, spriteRenderer.size);
                    max = min + spriteRenderer.size;
                }
            }
            else if (prefab.TryGetComponent(out BoxCollider2D box))
            {
                min = box.offset - box.size * 0.5f;
                max = box.offset + box.size * 0.5f;
            }
            else if (prefab.TryGetComponent(out CircleCollider2D circle))
            {
                min = circle.offset - Vector2.one * circle.radius;
                max = circle.offset + Vector2.one * circle.radius;
            }
            else
            {
                Debug.LogWarning($"[Yoshida] 障害物 {prefab.name} の大きさが分かりません。ルートに SpriteRenderer かコライダーを付けてください。", prefab);
                footprint = default;
                return false;
            }

            Vector2 scale = prefab.transform.localScale;
            Vector2 scaledA = Vector2.Scale(min, scale);
            Vector2 scaledB = Vector2.Scale(max, scale);
            min = Vector2.Min(scaledA, scaledB);
            max = Vector2.Max(scaledA, scaledB);

            if (prefab.TryGetComponent<Yoshida_InfiniteRotate>(out _))
            {
                // 回転するものは、どの角度でもはみ出さない円で考える。
                Vector2 extentsFromPivot = new Vector2(
                    Mathf.Max(Mathf.Abs(min.x), Mathf.Abs(max.x)),
                    Mathf.Max(Mathf.Abs(min.y), Mathf.Abs(max.y)));
                float radius = extentsFromPivot.magnitude;
                min = Vector2.one * -radius;
                max = Vector2.one * radius;
            }

            const float padding = 0.05f;
            footprint = Rect.MinMaxRect(min.x - padding, min.y - padding, max.x + padding, max.y + padding);
            return true;
        }

        private bool TryPickPosition(Rect footprint, float left, float right, float verticalEdge, out Vector2 position)
        {
            float minX = left - footprint.xMin;
            float maxX = right - footprint.xMax;
            float minY = -verticalEdge - footprint.yMin;
            float maxY = verticalEdge - footprint.yMax;
            position = Vector2.zero;
            if (minX > maxX || minY > maxY)
            {
                return false;
            }

            for (int attempt = 0; attempt < MaxPlacementAttempts; attempt++)
            {
                position = new Vector2(Random.Range(minX, maxX), Random.Range(minY, maxY));
                Rect placed = footprint;
                placed.position += position;
                Rect clearance = Rect.MinMaxRect(
                    placed.xMin - obstacleGap, placed.yMin - obstacleGap,
                    placed.xMax + obstacleGap, placed.yMax + obstacleGap);

                bool overlaps = false;
                foreach (Rect previous in occupied)
                {
                    if (clearance.Overlaps(previous))
                    {
                        overlaps = true;
                        break;
                    }
                }

                if (!overlaps)
                {
                    occupied.Add(placed);
                    return true;
                }
            }

            return false;
        }

        private void OnValidate()
        {
            minObstacles = Mathf.Min(minObstacles, maxObstacles);
            emptySectionsAtStart = Mathf.Max(0, emptySectionsAtStart);
        }
    }
}
