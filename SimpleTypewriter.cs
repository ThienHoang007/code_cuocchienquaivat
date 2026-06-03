using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class TutorialTypewriterOnceDW : MonoBehaviour,IInitializable
{
    [Header("UI refs")]
    public CanvasGroup canvasGroup;   // CanvasGroup của panel
    public RectTransform rect;        // RectTransform panel
    public Text textUI;               // Text thường (nếu dùng TMP thì đổi sang TextMeshProUGUI)

    [Header("Nội dung")]
    [TextArea(2, 4)]
    public string[] lines;

    [Header("Tốc độ gõ")]
    [Min(1f)] public float charsPerSecond = 40f;

    [Header("DOTween Show/Hide")]
    public float showDur = 0.35f;
    public float hideDur = 0.25f;
    public Ease showEase = Ease.OutBack;
    public Ease hideEase = Ease.InSine;
    public bool unscaledTime = true; // chạy được khi Time.timeScale = 0

    [Header("Chỉ hiện 1 lần")]
    public string prefsKey = "TUTORIAL_DONE_V1";

    // ====== runtime ======
    int _lineIndex = -1;
    bool _isTyping = false;
    bool _fastRevealRequested = false;
    bool _flowActive = false;
    Coroutine _typingCR;
    Sequence _seq;

    void Reset()
    {
        canvasGroup = GetComponentInChildren<CanvasGroup>(true);
        rect        = GetComponent<RectTransform>();
        textUI      = GetComponentInChildren<Text>(true);
    }

    public void Init()
    {
        // Nếu đã xem rồi -> phá hủy ngay
        if (PlayerPrefs.GetInt(prefsKey, 0) == 1)
        {
            Destroy(gameObject);
            return;
        }

        // Tự tìm refs nếu chưa gán
        if (!canvasGroup) canvasGroup = GetComponentInChildren<CanvasGroup>(true);
        if (!rect)        rect        = GetComponent<RectTransform>();
        if (!textUI)      textUI      = GetComponentInChildren<Text>(true);

        // Trạng thái ẩn ban đầu (để tween Show mượt)
        if (canvasGroup) canvasGroup.alpha = 0f;

        // Clear text ban đầu
        if (textUI) textUI.text = "";

        if (lines == null || lines.Length == 0)
        {
            MarkDoneAndDestroy();
            return;
        }
        StartCoroutine(ShowThenRun());
        if(CameraController.Instance) CameraController.Instance.isDrag = false;
    }

    void OnDisable()
    {
        if (_seq != null && _seq.IsActive()) _seq.Kill();
    }

    public void OnTap()
    {
        if (!_flowActive) return;

        if (_isTyping)
        {
            // Tap khi đang gõ -> hiện toàn bộ dòng hiện tại
            _fastRevealRequested = true;
        }
        else
        {
            // Tap khi đã gõ xong dòng -> chuyển dòng tiếp theo
            ShowNextLine();
        }
    }
    // ====== FLOW ======
    IEnumerator ShowThenRun()
    {
        gameObject.SetActive(true);
        _flowActive = true;

        // SHOW tween
        _seq = DOTween.Sequence().SetUpdate(unscaledTime);
        if (canvasGroup) _seq.Join(canvasGroup.DOFade(1f, showDur).SetEase(showEase));
        if (rect)        _seq.Join(rect.DOScale(new Vector3(.7f,.7f,.7f), showDur).SetEase(showEase));
        yield return _seq.WaitForCompletion();

        // Bắt đầu gõ dòng đầu tiên
        ShowNextLine();
    }

    void ShowNextLine()
    {
        _lineIndex++;
        if (_lineIndex >= (lines?.Length ?? 0))
        {
            // Hết nội dung -> Hide + Destroy + set Prefs
            StartCoroutine(HideAndFinish());
            return;
        }

        string line = lines[_lineIndex];
        if (_typingCR != null) StopCoroutine(_typingCR);
        _typingCR = StartCoroutine(TypeRoutine(line));
    }

    IEnumerator TypeRoutine(string line)
    {
        _isTyping = true;
        _fastRevealRequested = false;
        SetText("");

        float delay = 1f / Mathf.Max(1f, charsPerSecond);
        int i = 0;

        while (i < line.Length)
        {
            if (_fastRevealRequested)
            {
                SetText(line); // hiện toàn bộ dòng
                break;
            }

            // Giữ nguyên hỗ trợ rich-text: tag hiển thị ngay, không delay
            if (line[i] == '<')
            {
                int close = line.IndexOf('>', i);
                if (close != -1)
                {
                    Append(line.Substring(i, close - i + 1));
                    i = close + 1;
                    continue;
                }
            }

            Append(line[i].ToString());
            i++;

            if (unscaledTime) yield return new WaitForSecondsRealtime(delay);
            else              yield return new WaitForSeconds(delay);
        }

        _isTyping = false; // chờ tap tiếp theo để sang dòng mới
    }

    IEnumerator HideAndFinish()
    {
        _flowActive = false;

        // HIDE tween
        _seq = DOTween.Sequence().SetUpdate(unscaledTime);
        if (canvasGroup) _seq.Join(canvasGroup.DOFade(0f, hideDur).SetEase(hideEase));
        if (rect)        _seq.Join(rect.DOScale(Vector3.zero, hideDur).SetEase(hideEase));
        yield return _seq.WaitForCompletion();

        CameraController.Instance.isDrag = true;
        MarkDoneAndDestroy();
    }

    void MarkDoneAndDestroy()
    {
        PlayerPrefs.SetInt(prefsKey, 1);
        PlayerPrefs.Save();
        Destroy(gameObject);
    }

    // ====== TEXT HELPERS ======
    void SetText(string s)
    {
        if (textUI) textUI.text = s;
    }
    void Append(string s)
    {
        if (textUI) textUI.text += s;
    }
}
