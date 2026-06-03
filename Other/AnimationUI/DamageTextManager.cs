using UnityEngine;
using System.Collections.Generic;

public class DamageTextManager : MonoBehaviour
{
    [SerializeField] private GameObject damageTextPrefab;
    [SerializeField] private Transform uiCanvas;
    [SerializeField] private Canvas canvas;

    private static DamageTextManager instance;
    private List<GameObject> pool = new List<GameObject>();

    void Awake()
    {
        instance = this;
    }

    public static void Show(Vector3 worldPosition, int value, Vector3 dir, DamageText.DamageType type = DamageText.DamageType.Normal)
    {
        if (instance == null)
        {
            Debug.LogError("DamageTextManager chưa được gắn trong scene!");
            return;
        }

        // World -> Screen -> Local trong Canvas
        Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPosition);

        if (screenPos.z < 0)
        {
            // Nếu object nằm phía sau camera, bỏ qua không spawn
            return;
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            instance.canvas.transform as RectTransform,
            screenPos,
            instance.canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : Camera.main,
            out Vector2 localPos
        );

        // Lấy từ pool hoặc tạo mới
        GameObject obj = GameUtils.GetFromPool(
            instance.damageTextPrefab,
            instance.pool,
            Vector3.zero, // vị trí world không quan trọng vì ta sẽ set local sau
            Quaternion.identity,
            (o) =>
            {
                o.transform.SetParent(instance.uiCanvas, false);
                o.GetComponent<DamageText>().Play(value, type, localPos, dir);
            },
            instance.uiCanvas
        );
    }

}
