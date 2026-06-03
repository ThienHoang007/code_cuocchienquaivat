using UnityEngine.UI;
using TMPro;
using UnityEngine;
using System;
using DG.Tweening;

public class TableCharacterManager : BasePopupLevel
{
    [SerializeField] private DataSprite[] dataSprite = new DataSprite[11];
    [SerializeField] private Transform parentPerfab;
    [SerializeField] private TextMeshProUGUI damage, armor, hp, timeAttack;
    [SerializeField] private Sprite iconAdd;
    [SerializeField] private GameObject[] stars = new GameObject[3];
    [SerializeField] private UIItem[] uiItems = new UIItem[3];
    [SerializeField] private Button buttonUnequid;
    [SerializeField] private Canvas canvas;
    private GameObject sprite;
    private Vector3 originScale;
    private Vector3 originScaleButton;

    public Character currentCharacterShow { get; private set; } = null;

    [HideInInspector] public int idCharacterShow{ get; private set; }
    void Awake()
    {
        originScale = this.transform.localScale;
        originScaleButton = this.buttonUnequid.transform.localScale;
    }

    public void Show(Character character)
    {
        if (!PopupManager.Instance.isShowPopups) return;
        currentCharacterShow = character;

        Vector3 screenPos = Camera.main.WorldToScreenPoint(character.posTable.position);

        // B2: screen → local canvas
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvas.transform as RectTransform,
            screenPos,
            canvas.worldCamera,
            out Vector2 localPos);

        GameObject g = Instantiate(GetDataSpriteByCharacter(character), parentPerfab);
        g.GetComponent<RectTransform>().localPosition = Vector3.zero;
        g.transform.SetAsFirstSibling();

        if (sprite != null)
        {
            Destroy(sprite);
            sprite = g;
        }
        else sprite = g;

        this.transform.localPosition = localPos;

        UpdateStar(character.countStarCurrent);

        damage.text = character.Attack.ToString();
        armor.text = character.Defense.ToString();
        hp.text = character.HP.ToString();
        timeAttack.text = character.TimeAttack.ToString();

        HidenButtonUnequid();
        UpdateItem(character);

        this.gameObject.SetActive(true);

        // === Animation Scale ===
        this.transform.localScale = new Vector3(.2f, .2f, .2f); // nhỏ lại ban đầu
        this.transform.DOScale(originScale, 0.3f)
                      .SetEase(Ease.OutBack); // hiệu ứng bật mượt

        this.idCharacterShow = character.gameObject.GetInstanceID();

        PopupManager.Instance.Open(this);
    }
    public void UpdateInfoCharacter(Character character)
    {
        if (character != currentCharacterShow || this.gameObject.activeSelf == false) return;
        UpdateStar(character.countStarCurrent);

        damage.text = character.Attack.ToString();
        armor.text = character.Defense.ToString();
        hp.text = character.HP.ToString();
        timeAttack.text = character.TimeAttack.ToString();

        HidenButtonUnequid();
        UpdateItem(character);
    }
    private GameObject GetDataSpriteByCharacter(Character c)
    {
        foreach (var s in dataSprite)
        {
            if (s.data.id == c.DataCharacter.id)
            {
                return s.dataSprite;
            }
        }

        return null;
    }
    private void UpdateStar(int count)
    {
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].SetActive(false);

            if (i < count) stars[i].SetActive(true);
        }
    }
    private void UpdateItem(Character character)
    {
        for (int i = 0; i < uiItems.Length; i++)
        {
            if (i < character.equippedItems.Count)
            {
                int index = i; // copy ra biến mới
                var item = character.equippedItems[index];

                UIItem uI = uiItems[index];

                uI.SetItem(item.Key.icon, () => ShowButtonUnequid(uI, () =>
                {
                    character.UnequipItem(item);
                    uI.Reset(iconAdd);

                    InventoryManager.Instance.AddItem(item.Key);
                }));
            }
            else
            {
                uiItems[i].Reset(iconAdd);
            }
        }
    }
    private void ShowButtonUnequid(UIItem ui, Action action)
    {
        buttonUnequid.gameObject.SetActive(true);
        buttonUnequid.transform.localScale = new Vector3(.2f, .2f, .2f); // nhỏ lại ban đầu
        buttonUnequid.transform.DOScale(originScaleButton, 0.3f)
                      .SetEase(Ease.OutBack); // hiệu ứng bật mượt
        buttonUnequid.transform.SetParent(ui.parent.transform);

        RectTransform rect = buttonUnequid.GetComponent<RectTransform>();
        rect.localPosition = new Vector2(0, rect.localPosition.y);

        buttonUnequid.onClick.RemoveAllListeners();
        buttonUnequid.onClick.AddListener(() =>
        {
            action?.Invoke();
            HidenButtonUnequid();
        });
    }
    private void HidenButtonUnequid() {
        buttonUnequid.gameObject.SetActive(false);
    }

    public override void Hide()
    {
        this.gameObject.SetActive(false);
        idCharacterShow = 0;
        currentCharacterShow = null;
    }
}
[System.Serializable]
public class DataSprite
{
    public GameObject dataSprite;
    public CharacterStatsTable data;
}

[System.Serializable]
public class UIItem
{
    public GameObject parent;
    [SerializeField] private Button btn;
    [SerializeField] private Image icon;

    public void SetItem(Sprite sprite, Action aciton)
    {
        icon.sprite = sprite;

        Color c = icon.color;
        c.a = 1;
        icon.color = c;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => aciton?.Invoke());
    }
    public void Reset(Sprite iconReset)
    {
        icon.sprite = iconReset;

        Color c = icon.color;
        c.a = 180f / 255f;
        icon.color = c;

        btn.onClick.RemoveAllListeners();
    }
}

