using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections.Generic;

public class InventoryManager : Singleton<InventoryManager>
{
    [SerializeField] private GameObject Inventory_Character, Inventory_Item;
    private bool isItem = false;

    //Item
    [HideInInspector] public SlotItem[] items = new SlotItem[8];
    [HideInInspector] public Item itemCuurent;
    [Space(10), SerializeField] private Transform parentItems;
    [SerializeField] private GameObject item_Perfab;

    //Character
    [HideInInspector] public List<slotCharacter> slotCharacters = new();    
    [HideInInspector] public CharacterItem characterItemCurrent;
    [Space(10), SerializeField] private Transform parentCharacterItem;
    [SerializeField] private GameObject[] characterUIs = new GameObject[11];

    [SerializeField] private Image rectB; // UI con (Image A)
    private readonly float childScaleRatio = 0.86f;
    private readonly float childScaleRatioItem = 0.7f;

    protected override void Awake()
    {
        base.Awake();
    }
    void Start()
    {
        InitCharacters(); InitItems();
    }
    #region Inventory
    public void ChangeInevntory()
    {
        Inventory_Character.SetActive(isItem);
        Inventory_Item.SetActive(!isItem);

        isItem = !isItem;

        SimpleAudio.Instance.PlaySFX(GameManager.Instance.Sound_Button);
    }
    #endregion
    #region Item
    public bool AddItem(DataItem data)
    {
        for (int i = 0; i < items.Length; i++)
        {
            if (items[i].item == null)
            {
                // === Spawn item prefab vào slot ===
                Item item = Instantiate(item_Perfab, items[i].slot.transform).GetComponent<Item>();

                items[i].item = item;
                item.SetDataItem(data);
                item.image.sprite = data.icon;

                // === Lấy rect transform của item & slot ===
                RectTransform rectItem = item.GetComponent<RectTransform>();
                RectTransform rectSlot = items[i].slot.GetComponent<RectTransform>();

                // Reset vị trí giữa slot
                rectItem.anchoredPosition = Vector2.zero;
                rectItem.localRotation = Quaternion.identity;

                // === Scale theo kích thước slot & tỉ lệ chuẩn ===
                float scaleX = (rectSlot.rect.width / 100f) * childScaleRatioItem;
                float scaleY = (rectSlot.rect.height / 100f) * childScaleRatioItem;

                // Bắt đầu từ 0
                rectItem.localScale = Vector3.zero;

                // Animate scale lên chuẩn
                rectItem.DOScale(new Vector3(scaleX, scaleY, 1f), 0.25f)
                        .SetEase(Ease.OutBack);

                return true;
            }
        }
        return false;
    }
    public void RemoveItem(Item targetItem)
    {
        for (int i = 0; i < items.Length; i++)
        {
            if (items[i].item == targetItem)
            {
                items[i].item = null;
                break;
            }
        }
    }
    public void InitItems()
    {
        for (int i = 0; i < items.Length; i++)
        {
            SlotItem slot = new SlotItem();

            slot.slot = parentItems.GetChild(i).gameObject;
            slot.item = null;

            items[i] = slot;
        }
    }
    #endregion

    #region Character
    public bool AddCharacter(CharacterStatsTable data, int countStar = 1)
    {
        for (int i = 0; i < slotCharacters.Count; i++)
        {
            if (slotCharacters[i].character == null)
            {
                // === Spawn character prefab vào slot ===
                CharacterItem character = Instantiate(GetCharacterItem(data), slotCharacters[i].slot.transform)
                                            .GetComponent<CharacterItem>();

                slotCharacters[i].character = character;
                character.image.sprite = data.sprite;

                // === Lấy rect của slot và character ===
                RectTransform rectChar = character.GetComponent<RectTransform>();
                RectTransform rectSlot = slotCharacters[i].slot.GetComponent<RectTransform>();

                // Reset vị trí giữa slot
                rectChar.anchoredPosition = Vector2.zero;
                rectChar.localRotation = Quaternion.identity;

                // === Scale theo kích thước slot & tỉ lệ chuẩn ===
                float scaleX = (rectSlot.rect.width / 100f) * childScaleRatio;
                float scaleY = (rectSlot.rect.height / 100f) * childScaleRatio;
                rectChar.localScale = Vector3.zero; // bắt đầu từ 0

                // Animate scale
                rectChar.DOScale(new Vector3(scaleX, scaleY, 1f), 0.25f)
                        .SetEase(Ease.OutBack);

                // Gọi hàm spawn star
                character.IntantiateStar(countStar);

                return true;
            }
        }
        return false;
    }
    private GameObject GetCharacterItem(CharacterStatsTable data)
    {
        foreach (var character in characterUIs)
        {
            if (character.GetComponent<CharacterItem>().data.id == data.id)
            {
                return character;
            }
        }

        Debug.LogError("data is error");
        return null;
    }
    public void RemoveCharacter(CharacterItem targetCharacter)
    {
        foreach (var s in slotCharacters)
        {
            if (s.character == targetCharacter)
            {
                s.character = null;
                break;
            }
        }
    }

    public void InitCharacters()
    {
        for (int i = 0; i < parentCharacterItem.transform.childCount; i++)
        {
            slotCharacter s = new slotCharacter();
            s.slot = parentCharacterItem.transform.GetChild(i).gameObject;
            s.character = null;
            slotCharacters.Add(s);
        }
    }
    public CharacterItem CheckDrop(CharacterItem characterItem)
    {
        foreach (var s in slotCharacters)
        {
            if (s.character == null || s.character == characterItem) continue;
            if (RectTransformUtility.RectangleContainsScreenPoint(s.character.GetComponent<RectTransform>(), Input.mousePosition, Camera.main))
            {
                return s.character;
            } 
        }
        return null;
    }
    #endregion
    public bool IsInside(RectTransform rectA, Camera cam = null)
    {
        Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(cam, rectA.position);
        return RectTransformUtility.RectangleContainsScreenPoint(rectB.rectTransform, screenPos, cam);
    }
}
[System.Serializable]
public class SlotItem
{
    public GameObject slot;
    public Item item;
}
[System.Serializable]
public class slotCharacter
{
    public GameObject slot;
    public CharacterItem character;
}
