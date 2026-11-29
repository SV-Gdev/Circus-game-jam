using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Main Panel Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Settings Panel")]
    [SerializeField] private Button backButton;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider brightnessSlider;

    [Header("References")]
    [SerializeField] private AudioSource musicSource;      // The AudioSource playing your music
    [SerializeField] private Image brightnessOverlay;      // Full-screen black Image (alpha controls brightness)

    [Header("Game")]
    [SerializeField] private string gameSceneName = "GameScene";

    private const string MusicKey = "MusicVolume";
    private const string BrightnessKey = "Brightness";
    private const float MinBrightness = 0.2f;              // Prevents the screen from going fully black

    private void Awake()
    {
        // Button listeners
        playButton.onClick.AddListener(OnPlay);
        settingsButton.onClick.AddListener(OpenSettings);
        quitButton.onClick.AddListener(OnQuit);
        backButton.onClick.AddListener(CloseSettings);

        // Slider listeners
        musicSlider.onValueChanged.AddListener(SetMusicVolume);
        brightnessSlider.onValueChanged.AddListener(SetBrightness);

        // Slider ranges
        musicSlider.minValue = 0f;
        musicSlider.maxValue = 1f;
        brightnessSlider.minValue = MinBrightness;
        brightnessSlider.maxValue = 1f;
    }

    private void Start()
    {
        // Load saved values (defaults: music 0.75, brightness 1)
        float music = PlayerPrefs.GetFloat(MusicKey, 0.75f);
        float brightness = PlayerPrefs.GetFloat(BrightnessKey, 1f);

        musicSlider.SetValueWithoutNotify(music);
        brightnessSlider.SetValueWithoutNotify(brightness);

        SetMusicVolume(music);
        SetBrightness(brightness);

        ShowMain();
    }

    // ---------- Panel navigation ----------

    private void ShowMain()
    {
        mainPanel.SetActive(true);
        settingsPanel.SetActive(false);
    }

    public void OpenSettings()
    {
        mainPanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        PlayerPrefs.Save();
        ShowMain();
    }

    // ---------- Main buttons ----------

    public void OnPlay()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    public void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------- Settings ----------

    public void SetMusicVolume(float value)
    {
        if (musicSource != null)
            musicSource.volume = value;

        PlayerPrefs.SetFloat(MusicKey, value);
    }

    public void SetBrightness(float value)
    {
        if (brightnessOverlay != null)
        {
            Color c = brightnessOverlay.color;
            c.a = 1f - value;                 // brightness 1 = clear, lower = darker
            brightnessOverlay.color = c;
        }

        PlayerPrefs.SetFloat(BrightnessKey, value);
    }
}