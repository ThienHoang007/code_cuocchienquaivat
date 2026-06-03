using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;

public class SlotManager : Singleton<SlotManager>
{
    [Header("Grid Settings")]
    [SerializeField] private GameObject slot_Perfab;
    [SerializeField] private int columns = 4;  // số cột
    [SerializeField] private int rows = 4;     // số hàng
    [SerializeField] private float spaceX = 2f; // khoảng cách giữa các cột
    [SerializeField] private float spaceY = 2f; // khoảng cách giữa các hàng
    [SerializeField] private Transform parentSlots; // cha chứa các slot

    [SerializeField] private Slot[,] slots;
    private Slot lastHighlighted;

    void Start()
    {
        CreateSlots();
    }

    // --- melee chọn slot theo thứ tự ---
    public Slot GetMeleeSlot()
    {
        for (int col = 0; col < columns; col++)
        {
            for (int row = 0; row < rows; row++)
            {
                if (slots[col, row].IsEmpty)
                {
                    return slots[col, row];
                }
            }
        }
        return null;
    }

    // --- ranged chọn slot theo quy tắc ---
    public Slot GetRangedSlot()
    {
        int meleeMaxCol = FindMeleeMaxColumn();

        // ranged bắt đầu từ cột meleeMaxCol + 2
        int startCol = Mathf.Min(meleeMaxCol + 2, 6); // index 0–6 (cột 1–columns)

        for (int col = startCol; col < columns; col++)
        {
            // tìm các hàng trống trong cột này
            List<int> freeRows = new List<int>();
            for (int row = 0; row < rows; row++)
            {
                if (slots[col, row].IsEmpty)
                    freeRows.Add(row);
            }

            if (freeRows.Count > 0)
            {
                int randomRow = freeRows[Random.Range(0, freeRows.Count)];
                return slots[col, randomRow];
            }
            // nếu cột full thì lùi tiếp
        }

        return null;
    }

    // tìm cột xa nhất có melee
    private int FindMeleeMaxColumn()
    {
        int maxCol = -1;
        for (int col = 0; col < columns; col++)
        {
            for (int row = 0; row < rows; row++)
            {
                if (slots[col, row].character != null && slots[col, row].character.DataCharacter.typeCharacter == TypeCharacter.Melle)
                {
                    maxCol = Mathf.Max(maxCol, col);
                }
            }
        }
        return Mathf.Max(0, maxCol); // nếu chưa có melee thì =0
    }
    private void CreateSlots()
    {
        slots = new Slot[columns, rows];

        // duyệt cột từ phải qua trái
        for (int col = 0; col < columns; col++)
        {
            // duyệt hàng từ trên xuống dưới
            for (int row = 0; row < rows; row++)
            {
                // tính vị trí slot
                Vector3 pos = new Vector3(-col * spaceX, -row * spaceY, 0f);

                // tạo empty slot
                GameObject slotObj = Instantiate(slot_Perfab, parentSlots);
                slotObj.transform.localPosition = pos;

                // khởi tạo slot
                Slot newSlot = new Slot();
                newSlot.slotTransform = slotObj.transform;
                newSlot.character = null; // chưa có nhân vật
                newSlot.perfab = slotObj.transform.GetChild(0).gameObject;
                newSlot.sprite = newSlot.perfab.GetComponent<SpriteRenderer>();

                newSlot.perfab.SetActive(false);
                slots[col, row] = newSlot;
            }
        }
    }

    public Slot[,] GetAllSlots() => slots;
    public Slot FindSlotByCharacter(Character character)
    {
        for (int col = 0; col < columns; col++)
        {
            for (int row = 0; row < rows; row++)
            {
                if (slots[col, row].character == character)
                {
                    return slots[col, row];
                }
            }
        }
        return null; // nếu không tìm thấy
    }

    // 🔹 2. Xóa character khỏi slot
    public void RemoveCharacter(Character character)
    {
        Slot slot = FindSlotByCharacter(character);
        if (slot != null)
        {
            slot.character = null; // giải phóng slot
        }
        else Debug.LogError("Don't fount slot by " + character.gameObject.ToString());
    }
    /// <summary>
    /// Kiểm tra slot đang nằm dưới con trỏ chuột, bật spriteRenderer chỉ cho ô đó,
    /// đổi màu (xanh nếu trống, đỏ nếu có character) và giữ nguyên alpha.
    /// Gọi hàm này mỗi frame khi đang kéo để cập nhật highlight.
    /// Trả về Slot đang trỏ tới hoặc null.
    /// </summary>
    public Slot HighlightSlotUnderPointer()
    {
        Camera cam = Camera.main;
        if (cam == null) return null;

        Vector3 screenPos = Input.mousePosition;
        float z = Mathf.Abs(cam.transform.position.z - (parentSlots != null ? parentSlots.position.z : 0f));
        screenPos.z = z;
        Vector3 worldPoint = cam.ScreenToWorldPoint(screenPos);

        Slot returnSlot = null;

        for (int col = 0; col < columns; col++)
        {
            for (int row = 0; row < rows; row++)
            {
                Slot s = slots[col, row];
                if (s == null || s.perfab == null || s.character != null) continue;

                if (s.sprite.GetComponent<SpriteRenderer>().bounds.Contains(worldPoint))
                {
                    returnSlot = s;
                }
            }
        }

        // xử lý highlight
        if (lastHighlighted != returnSlot)
        {
            if (lastHighlighted != null)
                lastHighlighted.Highlight(false);

            if (returnSlot != null)
                returnSlot.Highlight(true);

            lastHighlighted = returnSlot;
        }

        return returnSlot;
    }
    public void SetDeactiveSlot()
    {
        for (int col = 0; col < columns; col++)
        {
            for (int row = 0; row < rows; row++)
            {
                Slot s = slots[col, row];
                if (s.perfab.activeSelf)
                {
                    s.perfab.SetActive(false);
                }
            }
        }
    }
    public void SetActiveSlot() 
    {
        for (int col = 0; col < columns; col++)
        {
            for (int row = 0; row < rows; row++)
            {
                Slot s = slots[col, row];
                if (s.character == null)
                {
                    s.perfab.SetActive(true);
                }
            }
        }
    }
}
[System.Serializable]
public class Slot
{
    public Transform slotTransform;   // Vị trí hiển thị
    public Character character;       // Character hiện tại trong slot (null nếu trống)    
    public GameObject perfab;
    public SpriteRenderer sprite;
    public bool IsEmpty => character == null;

    private Tweener scaleTween;  // tween hiện tại
    private Vector3 originalScale = new Vector3(3.2f, 3.2f, 3.2f);
    public bool isHighlighted;

    public void Highlight(bool enable)
    {
        if (sprite == null) return;

        // kill tween cũ trước khi tạo tween mới
        scaleTween?.Kill();

        if (enable)
        {
            isHighlighted = true;
            scaleTween = sprite.transform.DOScale(originalScale * 1.2f, 0.35f)
                               .SetEase(Ease.OutBack);
        }
        else
        {
            isHighlighted = false;
            scaleTween = sprite.transform.DOScale(originalScale, 0.35f)
                               .SetEase(Ease.OutBack);
        }
    }
}
