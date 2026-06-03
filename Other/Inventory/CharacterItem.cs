using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.UI;
using Unity.VisualScripting;

public class CharacterItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public CharacterStatsTable data;
    [HideInInspector] public Vector3 posStartDrag;
    public int countStarCurrent { get; private set; } = 0;

    [SerializeField] private Transform layoutStar;
    [SerializeField] private CanvasGroup canvasGroup;
    private Canvas canvas;
    public Image image;
    [SerializeField] private Image imageParent;
    private GameObject[] stars = new GameObject[3];
    private Slot SlotInto;

    private float sizeImageStart;
    private const string CANVA = "Canva";
    private bool isChangeImge = false;
    void Awake()
    {
        for (int i = 0; i < layoutStar.childCount; i++)
        {
            stars[i] = layoutStar.GetChild(i).gameObject;
            stars[i].gameObject.SetActive(false);
        }
        this.IntantiateStar(1);
    }
    void Start()
    {
        sizeImageStart = this.image.GetComponent<RectTransform>().rect.width;
    }
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (InventoryManager.Instance.itemCuurent != null)
        {
            return;
        }

        canvas = this.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingLayerName = CANVA;
        canvas.sortingOrder = 1000;

        canvasGroup.blocksRaycasts = false;
        posStartDrag = this.transform.position;
        InventoryManager.Instance.characterItemCurrent = this;

        if (CharacterManager.Instance.GetCountCharacter() < PlayerProgress.Instance.unit) SlotManager.Instance.SetActiveSlot();
        else SlotInto = null;

        if(!GameManager.Instance.isPlaying)
        {
            foreach (var c in CharacterManager.Instance.characters)
            {
                if (c != null)
                {
                    c.ShowIconCharacter(this.data.id);
                }
            }
        }
        
        SimpleAudio.Instance.PlaySFX(GameManager.Instance.Sound_Button);
    }

    public void OnDrag(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            transform.parent as RectTransform,   // parent hiện tại (Panel hoặc Grid)
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localPoint
        );

        (transform as RectTransform).localPosition = localPoint;
        
        CharacterItem characterItem = InventoryManager.Instance.CheckDrop(this);

        if (CharacterManager.Instance.GetCountCharacter() < PlayerProgress.Instance.unit) SlotInto = SlotManager.Instance.HighlightSlotUnderPointer();

        if (!InventoryManager.Instance.IsInside(imageParent.rectTransform, Camera.main))
        {
            ChangeImage();
        }
        else
        {
            if (isChangeImge)
            {
                ResetImage();
            }
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        InventoryManager.Instance.itemCuurent = null;
        if (canvas != null) Destroy(canvas);
        if (isChangeImge) ResetImage();

        canvasGroup.blocksRaycasts = true;

        foreach (var c in CharacterManager.Instance.characters)
        {
            if (c != null)
            {
                c.HideIconCharacter();
            }
        }

        if (CheckDropCharacterToSlot()) return;
        SlotManager.Instance.SetDeactiveSlot();

        CharacterItem characterItem = InventoryManager.Instance.CheckDrop(this);

        if (characterItem != null && CheckDropCharacterItem2D(characterItem)) return;

        if (CheckDropCharacter2D()) return;

        this.transform.position = posStartDrag;
    }
    private bool CheckDropCharacter2D()
    {
        if (GameManager.Instance.isPlaying)
        {
            return false;
        }
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 mousePos2D = new Vector2(mouseWorldPos.x, mouseWorldPos.y);

        RaycastHit2D hit = Physics2D.Raycast(mousePos2D, Vector2.zero);
        if (hit.collider != null)
        {
            Character c = hit.collider.GetComponent<Character>();

            if (c != null && c.Merga(this))
            {
                InventoryManager.Instance.RemoveCharacter(this);
                SimpleAudio.Instance.PlaySFX(GameManager.Instance.Sound_CharacterActive);
                Destroy(this.gameObject); return true;
            }
            else
            {
                SlotInto = SlotManager.Instance.FindSlotByCharacter(c);
                CheckDropCharacterToSlot();

                InventoryManager.Instance.AddCharacter(c.DataCharacter, c.countStarCurrent); Destroy(c.gameObject);
            }
        }

        return false;
    }
    private bool CheckDropCharacterItem2D(CharacterItem characterItemMerga)
    {
        if (characterItemMerga.data.id != this.data.id || characterItemMerga.countStarCurrent != this.countStarCurrent
        || this.countStarCurrent == 3 || characterItemMerga.countStarCurrent == 3) return false;

        if(!GoldManager.Instance.SpendGoldMerga(characterItemMerga.countStarCurrent, Vector3.zero)) return false;

        characterItemMerga.IntantiateStar(characterItemMerga.countStarCurrent + 1); InventoryManager.Instance.RemoveCharacter(this);

        SimpleAudio.Instance.PlaySFX(GameManager.Instance.Sound_Button); Destroy(this.gameObject);
        return true;
    }
    private bool CheckDropCharacterToSlot()
    {
        if (GameManager.Instance.isPlaying)
        {
            return false;
        }
        if (SlotInto != null)
        {
            Character character = Instantiate(data.character).GetComponent<Character>();

            SlotInto.character = character;
            character.transform.position = SlotInto.slotTransform.position;
            character.CharacterToStar(this.countStarCurrent);
            GameUtils.GetFromPool(GameManager.Instance.effectLevelUp, GameManager.Instance.effectLevelUps, character.transform.position, Quaternion.identity, (g) =>
            {
                ParticleSystem p = g.GetComponent<ParticleSystem>();

                p.Clear(true);
                p.Play(true);
            });
            SimpleAudio.Instance.PlaySFX(GameManager.Instance.Sound_CharacterActive);
            CharacterManager.Instance.characters.Add(character);
            PlayerProgress.Instance.OnUpdateTextunit();

            SlotInto = null;
            SlotManager.Instance.SetDeactiveSlot();
            Destroy(this.gameObject); return true;
        }

        return false;
    }
    public void IntantiateStar(int countStar)
    {
        for (int i = this.countStarCurrent; i < countStar; i++)
        {
            if (stars[i] == null) return;
            stars[i].SetActive(true);
            this.countStarCurrent++;
        }
    }
    private void ChangeImage()
    {
        image.maskable = false;

        Color c = image.color;
        c.a = 190f / 255f; // ~0.745
        image.color = c;
        layoutStar.gameObject.SetActive(false);

        isChangeImge = true; 
    }
    private void ResetImage()
    {
        image.maskable = true;

        Color c = image.color;
        c.a = 1;
        image.color = c;
        layoutStar.gameObject.SetActive(true);

        isChangeImge = false;
    }
}
