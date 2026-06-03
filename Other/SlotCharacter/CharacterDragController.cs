using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CharacterDragController : MonoBehaviour
{
    private Camera cam;
    private GameObject draggingObj;
    private Vector3 offset;
    private bool isDragging;
    private Vector3 posBeginDrag;
    private Slot slotInto = null;
    private TableCharacterManager tableCharacterManager;

    [SerializeField] private AudioClip Sound_Merga;

    private void Start()
    {
        cam = Camera.main;
    }

    private void Update()
    {
        if (GameManager.Instance.isPlaying) return;
        ChosseCharacter();
        HandleInput();
    }

    void HandleInput()
    {
        // --- BeginDrag ---
        if (Input.GetMouseButtonDown(0)) // Chuột trái
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            RaycastHit2D hit = Physics2D.GetRayIntersection(ray);

            if (hit.collider != null && hit.collider.CompareTag("Character"))
            {
                draggingObj = hit.collider.gameObject;
                hit.collider.enabled = false;
                posBeginDrag = draggingObj.transform.position;
                offset = draggingObj.transform.position - cam.ScreenToWorldPoint(Input.mousePosition);
                isDragging = true;

                draggingObj.GetComponent<SpriteRenderer>().sortingOrder = 10;

                SlotManager.Instance.SetActiveSlot();
            }
        }

        // --- Dragging ---
        if (isDragging && draggingObj != null && Input.GetMouseButton(0))
        {
            Vector3 mousePos = cam.ScreenToWorldPoint(Input.mousePosition);
            draggingObj.transform.position = mousePos + offset;

            if (Vector2.Distance(posBeginDrag, draggingObj.transform.position) > 1f)
            {
                if (tableCharacterManager.currentCharacterShow != null) tableCharacterManager.Hide();
            }

            slotInto = SlotManager.Instance.HighlightSlotUnderPointer();
        }

        // --- EndDrag ---
        if (Input.GetMouseButtonUp(0) && isDragging)
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            RaycastHit2D hit = Physics2D.GetRayIntersection(ray);

            if (hit.collider != null && hit.collider.CompareTag("Character"))
            {
                Character c = hit.collider.gameObject.GetComponent<Character>();
                Character characterDraging = draggingObj.GetComponent<Character>();
                //merga
                if (c.DataCharacter.id == characterDraging.DataCharacter.id && c.countStarCurrent == characterDraging.countStarCurrent && c.countStarCurrent <= 2 && characterDraging.countStarCurrent <= 2 && GoldManager.Instance.SpendGoldMerga(c.countStarCurrent, c.transform.position))
                {
                    c.CharacterLevelUp(c.countStarCurrent + 1);

                    foreach (var pair in characterDraging.equippedItems)
                    {
                        if (pair.Key != null)
                            InventoryManager.Instance.AddItem(pair.Key);
                    }
                    Destroy(characterDraging.gameObject);

                    GameUtils.GetFromPool(GameManager.Instance.effectLevelUp, GameManager.Instance.effectLevelUps, c.transform.position, Quaternion.identity, (g) =>
                    {
                        ParticleSystem p = g.GetComponent<ParticleSystem>();

                        p.Clear(true);
                        p.Play(true);
                    });
                    PlayerProgress.Instance.OnUpdateTextunit();
                    SimpleAudio.Instance.PlaySFX(this.Sound_Merga);
                }
                else //swap
                {
                    Vector3 posTemp = c.transform.position;
                    c.transform.position = posBeginDrag;
                    draggingObj.transform.position = posTemp;

                    draggingObj.GetComponent<Collider2D>().enabled = true;
                    draggingObj.GetComponent<SpriteRenderer>().sortingOrder = 0;

                    Slot slot_1 = SlotManager.Instance.FindSlotByCharacter(draggingObj.GetComponent<Character>());
                    Slot slot_2 = SlotManager.Instance.FindSlotByCharacter(c);

                    Character characterTemp = slot_1.character;
                    slot_1.character = slot_2.character;
                    slot_2.character = characterTemp;
                }

            }
            else if(slotInto != null)
            {
                Character c = draggingObj.GetComponent<Character>();

                if (c == null) return;

                Slot slotremove = SlotManager.Instance.FindSlotByCharacter(c);
                slotremove.character = null;

                slotInto.character = c;
                c.transform.position = slotInto.slotTransform.position;

                draggingObj.GetComponent<SpriteRenderer>().sortingOrder = 0;
                draggingObj.GetComponent<Collider2D>().enabled = true;
            }
            else
            {
                draggingObj.GetComponent<SpriteRenderer>().sortingOrder = 0;
                draggingObj.GetComponent<Collider2D>().enabled = true;
                draggingObj.transform.position = posBeginDrag;
            }

            draggingObj = null;
            isDragging = false;
            SlotManager.Instance.SetDeactiveSlot();
        }
    }
    void ChosseCharacter()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            RaycastHit2D hit = Physics2D.GetRayIntersection(ray);

            if (hit.collider != null && hit.collider.CompareTag("Character"))
            {
                Character c = hit.collider.GetComponent<Character>();
                if (tableCharacterManager != null)
                {
                    if (tableCharacterManager.idCharacterShow != c.gameObject.GetInstanceID()) tableCharacterManager.Show(c);
                    else tableCharacterManager.Hide();
                }
                else  this.tableCharacterManager = GameManager.Instance.tableCharacterManager;
            }
        }
    }
}
