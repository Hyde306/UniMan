using UnityEngine;

public enum InstantEffectType
{
    Speed,    // 一定時間だけ移動速度倍率
    BodySize,   // 一定時間だけオブジェクトサイズ倍率
    Invincible, // 一定時間だけ無敵（Powerは使わない）
}

[CreateAssetMenu(fileName = "NewInstantItem", menuName = "Game/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("基本情報")]
    [SerializeField] private string id = "item_001";
    [SerializeField] private string displayName = "新しいアイテム";
    [SerializeField, TextArea] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField] private Color tint = Color.white; // フィールド上での見分け用

    [Header("効果")]
    [SerializeField] private InstantEffectType effectType = InstantEffectType.Speed;
    [Tooltip("SpeedUp・AttackUp=倍率（例:1.5） / Invincible=未使用")]
    [SerializeField] private float power = 10f;
    [Tooltip("効果時間（秒）")]
    [SerializeField, Min(0f)] private float duration = 0f;

    [Header("抽選")]
    [Tooltip("大きいほど出やすい。0で出現しない")]
    [SerializeField, Min(0)] private int spawnWeight = 10;

    public string Id => id;
    public string DisplayName => displayName;
    public string Description => description;
    public Sprite Icon => icon;
    public Color Tint => tint;
    public InstantEffectType EffectType => effectType;
    public float Power => power;
    public float Duration => duration;
    public int SpawnWeight => spawnWeight;
}