using System.Collections.Generic;
using UnityEngine;

// 区間プレハブ（Yoshida_StagePiece 付き）をランダムに上へつなげ、古い区間を自動で消す。
// 空のオブジェクトに付けてプレハブを登録すれば、どのシーンでも使える。
[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
public sealed class Yoshida_Stage : MonoBehaviour
{
    [Header("ステージプレハブ")]
    [Tooltip("最初の 1 区間だけに使うプレハブ（任意）")]
    [SerializeField] private GameObject startingStagePrefab;

    [Tooltip("ランダムに並べるプレハブ。ルートに Yoshida_StagePiece が必要")]
    [SerializeField] private GameObject[] stagePrefabs;

    [Tooltip("同じプレハブが連続しないようにする")]
    [SerializeField] private bool avoidImmediateRepeats = true;

    [Header("追従対象（未設定ならカメラ → 自分の位置の順に使う）")]
    [SerializeField] private Transform player;
    [SerializeField] private UnityEngine.Camera targetCamera;

    [Header("区間結合")]
    [Tooltip("最初の区間の下端の高さ")]
    [SerializeField] private float initialBottomY = -8.5f;

    [Tooltip("区間をつなげる間隔（usePieceHeight が OFF のとき）")]
    [SerializeField, Min(0.1f)] private float segmentLength = 17f;

    [Tooltip("ON にすると、各プレハブの Yoshida_StagePiece の高さでつなげる（高さの違う区間を混ぜられる）")]
    [SerializeField] private bool usePieceHeight;

    [SerializeField, Min(1)] private int initialSegmentCount = 3;
    [SerializeField, Min(1)] private int segmentsAheadOfPlayer = 3;
    [SerializeField, Min(0)] private int segmentsBehindPlayer = 3;

    private const int SafetyLimit = 128;

    private readonly Queue<Yoshida_StagePiece> activePieces = new Queue<Yoshida_StagePiece>();
    private float nextSpawnY;
    private int lastRandomIndex = -1;
    private bool startingStageSpawned;

    public int ActivePieceCount => activePieces.Count;

    private void Awake()
    {
        if (targetCamera == null)
        {
            targetCamera = UnityEngine.Camera.main;
        }

        nextSpawnY = initialBottomY;

        // 開始直後に足場が無くならないよう、最初の数区間を先に作る。
        for (int index = 0; index < initialSegmentCount; index++)
        {
            if (!SpawnNextPiece())
            {
                return;
            }
        }
    }

    private void Update()
    {
        GenerateAheadOfPlayer();
        RemoveOldPieces();
    }

    private void GenerateAheadOfPlayer()
    {
        float requiredTopY = GetReferenceY() + segmentLength * segmentsAheadOfPlayer;
        int safetyCounter = 0;

        while (nextSpawnY < requiredTopY && safetyCounter < SafetyLimit)
        {
            if (!SpawnNextPiece())
            {
                return;
            }

            safetyCounter++;
        }

        if (safetyCounter >= SafetyLimit)
        {
            Debug.LogError("[Yoshida] Yoshida_Stage: 生成処理の安全上限に達しました。区間の長さを確認してください。", this);
            enabled = false;
        }
    }

    private bool SpawnNextPiece()
    {
        GameObject prefab = SelectNextPrefab();
        if (prefab == null)
        {
            Debug.LogError("[Yoshida] Yoshida_Stage: 使えるステージプレハブが登録されていません。", this);
            enabled = false;
            return false;
        }

        return Spawn(prefab);
    }

    private GameObject SelectNextPrefab()
    {
        if (!startingStageSpawned)
        {
            startingStageSpawned = true;
            if (startingStagePrefab != null)
            {
                return startingStagePrefab;
            }
        }

        if (stagePrefabs == null || stagePrefabs.Length == 0)
        {
            return null;
        }

        int index = Random.Range(0, stagePrefabs.Length);
        if (avoidImmediateRepeats && stagePrefabs.Length > 1 && index == lastRandomIndex)
        {
            index = (index + Random.Range(1, stagePrefabs.Length)) % stagePrefabs.Length;
        }

        lastRandomIndex = index;
        return stagePrefabs[index];
    }

    private bool Spawn(GameObject prefab)
    {
        Vector3 spawnPosition = new Vector3(transform.position.x, nextSpawnY, transform.position.z);
        GameObject spawnedObject = Instantiate(prefab, spawnPosition, Quaternion.identity, transform);

        if (!spawnedObject.TryGetComponent(out Yoshida_StagePiece piece))
        {
            Debug.LogError($"[Yoshida] Yoshida_Stage: {prefab.name} のルートに Yoshida_StagePiece が付いていません。", prefab);
            Destroy(spawnedObject);
            enabled = false;
            return false;
        }

        spawnedObject.name = prefab.name;
        activePieces.Enqueue(piece);

        // すべての区間を決まった長さで接続し、隙間や重なりを防ぐ。
        nextSpawnY += usePieceHeight ? piece.Height : segmentLength;
        return true;
    }

    private void RemoveOldPieces()
    {
        float deleteBelowY = GetReferenceY() - segmentLength * segmentsBehindPlayer;

        while (activePieces.Count > 0)
        {
            Yoshida_StagePiece oldest = activePieces.Peek();
            if (oldest != null && oldest.TopY >= deleteBelowY)
            {
                break;
            }

            activePieces.Dequeue();
            if (oldest != null)
            {
                Destroy(oldest.gameObject);
            }
        }
    }

    private float GetReferenceY()
    {
        if (player != null)
        {
            return player.position.y;
        }

        if (targetCamera != null)
        {
            return targetCamera.transform.position.y;
        }

        return transform.position.y;
    }

    private void OnValidate()
    {
        segmentLength = Mathf.Max(0.1f, segmentLength);
        initialSegmentCount = Mathf.Max(1, initialSegmentCount);
        segmentsAheadOfPlayer = Mathf.Max(1, segmentsAheadOfPlayer);
        segmentsBehindPlayer = Mathf.Max(0, segmentsBehindPlayer);
    }
}
