using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LevelCell : MonoBehaviour
{
    public TextMeshProUGUI levelText; // text hiển thị số level
    public Image lockIcon;            // icon khóa
    public Button button;             // button để chọn level

    /// <summary>
    /// Cập nhật trạng thái cell
    /// </summary>
    public void Setup(int level, int currentLevel, System.Action<int> onClick)
    {
        bool played = level < currentLevel;          // level đã chơi
        bool current = level == currentLevel;    // level kế tiếp có thể chơi
        bool locked = level > currentLevel + 1;       // còn lại => khóa

        if (played || current)
        {
            if (levelText != null)
            {
                levelText.gameObject.SetActive(true);
                levelText.text = level.ToString();
            }
            if (lockIcon != null) lockIcon.gameObject.SetActive(false);
        }
        else if (locked)
        {
            if (levelText != null) levelText.gameObject.SetActive(false);
            if (lockIcon != null) lockIcon.gameObject.SetActive(true);
        }

        // Reset sự kiện nút
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.interactable = current || played;
            button.onClick.AddListener(() =>
            {
                onClick?.Invoke(level);
                SimpleAudio.Instance.PlaySFX(UIManager.Instance.UI_Button);
            });
        }
    }
}
