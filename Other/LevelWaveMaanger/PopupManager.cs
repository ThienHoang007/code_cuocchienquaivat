using UnityEngine;
using System.Collections.Generic;

public class PopupManager : MonoBehaviour
{
    public static PopupManager Instance;

    [Header("Danh sách popup trong game")]
    public List<BasePopupLevel> popups = new List<BasePopupLevel>();
    private BasePopupLevel basePopupLevelCurrent = null;

    [HideInInspector] public bool isShowPopups = true;

    private void Awake()
    {
        Instance = this;
    }

    /// <summary>
    /// Ẩn tất cả popup (kể cả đang mở)
    /// </summary>
    public void HideAll()
    {
        foreach (var popup in popups)
        {
            if (popup != null)
                popup.Hide();
        }

        basePopupLevelCurrent = null;
    }

    /// <summary>
    /// Mở popup chỉ định, tự động ẩn popup khác
    /// </summary>
    public void Open(BasePopupLevel p)
    {
        if (basePopupLevelCurrent != null && p != basePopupLevelCurrent)
        {
            basePopupLevelCurrent.Hide();
        }

        this.basePopupLevelCurrent = p;
    }
}
