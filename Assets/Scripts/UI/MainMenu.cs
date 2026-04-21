using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    private const int TotalRunLevels = 3;

    [Header("Scene UI")]
    [SerializeField] private Button level1Button;
    [SerializeField] private Button level2Button;
    [SerializeField] private Button level3Button;
    [SerializeField] private Button quitButton;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private TMP_Text level1Label;
    [SerializeField] private TMP_Text level2Label;
    [SerializeField] private TMP_Text level3Label;
    [SerializeField] private TMP_Text quitLabel;

    private void Awake()
    {
        CacheSceneReferences();
        ConfigureMenu();
    }

    public void StartGame()
    {
        StartLevel(1);
    }

    public void StartLevel(int levelIndex)
    {
        Time.timeScale = 1f;

        if (Assets.Scripts.Buffs.RunManager.Instance != null)
            Assets.Scripts.Buffs.RunManager.Instance.StartRunAtLevel(TotalRunLevels, levelIndex);

        string sceneName = levelIndex switch
        {
            2 => "Level2",
            3 => "Level3",
            _ => "Level1",
        };

        SceneManager.LoadScene(sceneName);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    private void CacheSceneReferences()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
        if (canvas == null)
            return;

        level1Button ??= FindButton(canvas.transform, "Play");
        level2Button ??= FindButton(canvas.transform, "Level2");
        level3Button ??= FindButton(canvas.transform, "Level3");
        quitButton ??= FindButton(canvas.transform, "Quit");

        titleText ??= FindText(canvas.transform, "Title");
        subtitleText ??= FindText(canvas.transform, "Subtitle");
        level1Label ??= FindText(level1Button != null ? level1Button.transform : null, "Text (TMP)");
        level2Label ??= FindText(level2Button != null ? level2Button.transform : null, "Text (TMP)");
        level3Label ??= FindText(level3Button != null ? level3Button.transform : null, "Text (TMP)");
        quitLabel ??= FindText(quitButton != null ? quitButton.transform : null, "Text (TMP)");
    }

    private void ConfigureMenu()
    {
        SetText(titleText, "The Dark Dungeon");
        SetText(subtitleText, "Choose a level");
        SetText(level1Label, "Level 1");
        SetText(level2Label, "Level 2");
        SetText(level3Label, "Level 3");
        SetText(quitLabel, "Quit");

        ConfigureButton(level1Button, true, StartGame);
        ConfigureButton(level2Button, true, () => StartLevel(2));
        ConfigureButton(level3Button, true, () => StartLevel(3));
        ConfigureButton(quitButton, true, QuitGame);
    }

    private static void ConfigureButton(Button button, bool interactable, UnityEngine.Events.UnityAction action)
    {
        if (button == null)
            return;

        button.onClick.RemoveAllListeners();
        if (action != null)
            button.onClick.AddListener(action);

        button.interactable = interactable;
    }

    private static Button FindButton(Transform parent, string objectName)
    {
        if (parent == null)
            return null;

        Transform target = parent.Find(objectName);
        return target != null ? target.GetComponent<Button>() : null;
    }

    private static TMP_Text FindText(Transform parent, string objectName)
    {
        if (parent == null)
            return null;

        Transform target = parent.Find(objectName);
        return target != null ? target.GetComponent<TMP_Text>() : null;
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null)
            text.text = value;
    }
}
