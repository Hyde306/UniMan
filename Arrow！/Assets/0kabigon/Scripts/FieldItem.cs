
using UnityEngine;

public class FieldItem : MonoBehaviour
{
    private ItemData itemData;

    [SerializeField] private SpriteRenderer itemSprite;

    public void Initialize(ItemData data)
    {
        itemData = data;

        if (itemSprite != null)
        {
            itemSprite.sprite = data.Icon;
            itemSprite.color = data.Tint;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (itemData == null)
            return;

        PlayerItemEffects effects =
            other.GetComponentInParent<PlayerItemEffects>();

        if (effects == null)
            return;

        effects.ApplyItem(itemData);

        Destroy(gameObject);
    }
}
