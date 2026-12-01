
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventorySlotUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image itemIcon;
    [SerializeField] private TMP_Text quantityText;
    [SerializeField] private GameObject lockIcon;

    public void UpdateSlot(ItemData item, int quantity, bool unlocked)
    {
        lockIcon.SetActive(!unlocked);

        itemIcon.enabled = unlocked && item != null;

        if (unlocked && item != null)
        {
            itemIcon.sprite = item.icon;
            quantityText.text = quantity > 1 ? quantity.ToString() : "";
        }
        else
        {
            itemIcon.sprite = null;
            quantityText.text = "";
        }
    }

}