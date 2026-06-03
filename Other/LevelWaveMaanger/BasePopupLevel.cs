using UnityEngine;

public abstract class BasePopupLevel : MonoBehaviour
{
    public bool isOpen { get; private set; } = true;

    // Hàm này chỉ ẩn/hiện GameObject, không override ở các popup con
    public void SetActive(bool state)
    {
        gameObject.SetActive(state);
        isOpen = state;
    }

    // Các popup con override 2 hàm này tùy ý
    public abstract void Hide();
}
