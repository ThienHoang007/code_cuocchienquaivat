using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.UI;
using Unity.VisualScripting;

public class Item : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public DataItem item { get; private set; }
    private Vector3 posStartDrag;
    public Image image;
    private const string CANVA = "Canva";
    private Canvas canvas;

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

        posStartDrag = this.transform.position;
        InventoryManager.Instance.itemCuurent = this;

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
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        InventoryManager.Instance.itemCuurent = null;

        Character character = CheckDropCharacter2D();
        if (canvas != null)
        {
            Destroy(canvas);
        }

        if (character == null)
        {
            this.transform.position = posStartDrag;
        }
        else
        {
            if (character.EquipItem(this.item))
            {
                GameManager.Instance.tableCharacterManager.UpdateInfoCharacter(character);
                InventoryManager.Instance.RemoveItem(this);
                Destroy(this.gameObject);
            }
            else
            {
                this.transform.position = posStartDrag;
            }
        }
    }

    private Character CheckDropCharacter2D()
    {
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 mousePos2D = new Vector2(mouseWorldPos.x, mouseWorldPos.y);

        RaycastHit2D hit = Physics2D.Raycast(mousePos2D, Vector2.zero);
        if (hit.collider != null)
        {
            return hit.collider.GetComponent<Character>();
        }

        return null;
    }
    public void SetDataItem(DataItem data) => this.item = data; 
}
