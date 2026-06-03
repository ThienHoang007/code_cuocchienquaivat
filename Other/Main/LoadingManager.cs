using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public class LoadingManager : MonoBehaviour
{
    public static LoadingManager Instance;

    [Header("UI")]
    public GameObject loadingPanel;
    public Slider loadingBar;
    public TextMeshProUGUI loadingText;

    private float targetProgress = 0f;
    private AsyncOperation op;

    public int CountAds = 1;
    public int CountAdsCuurent = 0;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        if (loadingPanel != null)
            loadingPanel.SetActive(false);
    }

    public void LoadSceneAsync(string sceneName)
    {
        StartCoroutine(LoadSceneRoutine(sceneName));
    }

    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        if (loadingPanel != null)
            loadingPanel.SetActive(true);

        if (loadingBar != null) loadingBar.value = 0f;
        if (loadingText != null) loadingText.text = "Loading... 0%";

        // Nếu load lại scene hiện tại
        string current = SceneManager.GetActiveScene().name;
        if (sceneName == current)
        {
            // Dọn trước khi reload
            yield return new WaitForSeconds(0.1f);
        }

        op = SceneManager.LoadSceneAsync(sceneName);
        op.allowSceneActivation = false;

        while (!op.isDone)
        {
            // Tiến trình của Unity (0 → 0.9)
            float rawProgress = Mathf.Clamp01(op.progress / 0.9f);
            targetProgress = rawProgress;

            // Làm mượt thanh
            if (loadingBar != null)
                loadingBar.value = Mathf.Lerp(loadingBar.value, targetProgress, Time.deltaTime * 5f);

            if (loadingText != null)
                loadingText.text = "Loading... " + Mathf.RoundToInt(loadingBar.value * 100f) + "%";

            // Khi đạt 90% (chuẩn bị xong)
            if (rawProgress >= 1f - Mathf.Epsilon)
            {
                if (loadingText != null) loadingText.text = "Loading... 100%";
                yield return new WaitForSeconds(0.3f);
                op.allowSceneActivation = true;
            }

            yield return null;
        }

        // Giữ giao diện loading thêm chút để đảm bảo hiển thị mượt
        yield return new WaitForSeconds(0.2f);

        if (loadingPanel != null)
            loadingPanel.SetActive(false);
    }
}
