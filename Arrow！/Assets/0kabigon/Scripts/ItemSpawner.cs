
using System.Collections.Generic;
using UnityEngine;

public class ItemSpawner : MonoBehaviour
{
    [Header("ê∂ê¨ê›íË")]
    [SerializeField] private GameObject itemPrefab;
    [SerializeField] private List<ItemData> itemPool;

    private void Start()
    {
        SpawnItem();
    }

    public void SpawnItem()
    {
        ItemData selectedItem = SelectRandomItem();

        if (selectedItem == null)
            return;

        GameObject obj = Instantiate(
            itemPrefab,
            transform.position,
            Quaternion.identity
        );

        FieldItem fieldItem = obj.GetComponent<FieldItem>();

        if (fieldItem != null)
        {
            fieldItem.Initialize(selectedItem);
        }
    }

    private ItemData SelectRandomItem()
    {
        int totalWeight = 0;

        foreach (ItemData item in itemPool)
        {
            if (item != null)
                totalWeight += item.SpawnWeight;
        }

        if (totalWeight <= 0)
            return null;

        int randomValue = Random.Range(0, totalWeight);

        foreach (ItemData item in itemPool)
        {
            if (item == null || item.SpawnWeight <= 0)
                continue;

            randomValue -= item.SpawnWeight;

            if (randomValue < 0)
                return item;
        }

        return null;
    }
}
