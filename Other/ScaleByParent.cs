using UnityEngine;

[ExecuteAlways]
public class ScaledByParent : MonoBehaviour
{
private RectTransform rectParent;
    private Vector2 parentSizeInitial;
    private float[] childScaleRatio; // lưu tỉ lệ scale ban đầu giữa con và cha

    private void Awake()
    {
        rectParent = GetComponent<RectTransform>();
        CacheInitial();
    }

    private void CacheInitial()
    {
        if (rectParent == null) rectParent = GetComponent<RectTransform>();
        parentSizeInitial = rectParent.rect.size;

        int count = transform.childCount;
        childScaleRatio = new float[count];

        for (int i = 0; i < count; i++)
        {
            RectTransform child = transform.GetChild(i) as RectTransform;
            if (child == null) continue;

            // Tính tỉ lệ scale ban đầu của con so với cha
            float ratio = child.localScale.x; 
            childScaleRatio[i] = ratio; 
        }
    }

    private void OnRectTransformDimensionsChange()
    {
        if (rectParent == null || parentSizeInitial == Vector2.zero) return;

        Vector2 parentSizeNow = rectParent.rect.size;

        // Nếu cha không đổi kích thước thì bỏ qua
        if (Mathf.Approximately(parentSizeNow.x, parentSizeInitial.x) &&
            Mathf.Approximately(parentSizeNow.y, parentSizeInitial.y))
            return;

        // tính tỉ lệ thay đổi của cha
        float scaleX = parentSizeNow.x / parentSizeInitial.x;
        float scaleY = parentSizeNow.y / parentSizeInitial.y;
        float scale = Mathf.Min(scaleX, scaleY); // đồng nhất tỉ lệ

        // scale từng con dựa theo tỉ lệ ban đầu
        for (int i = 0; i < transform.childCount; i++)
        {
            RectTransform child = transform.GetChild(i) as RectTransform;
            if (child == null) continue;

            child.localScale = Vector3.one * (childScaleRatio[i] * scale);
        }
    }
}
