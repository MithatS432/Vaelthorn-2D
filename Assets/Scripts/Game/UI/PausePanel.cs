using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Vaelthorn.Game.UI
{
    public sealed class PausePanel : MonoBehaviour
    {
        const float ClickVolume = 0.45f;
        const float TickVolume = 0.35f;
        const float TickInterval = 0.1f;

        static readonly Vector2 ClosedOffset = new(0f, -40f);
        static readonly Vector2 PageOffset = new(60f, 0f);

        [Header("Layout")]
        [SerializeField] UiMotion backdrop;
        [SerializeField] UiMotion window;
        [SerializeField] TMP_Text title;

        [Header("Menu")]
        [SerializeField] UiMotion menuPage;
        [SerializeField] Button continueButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button quitButton;

        [Header("Settings")]
        [SerializeField] UiMotion settingsPage;
        [SerializeField] Button backButton;

        [Header("Volume")]
        [SerializeField] Slider masterSlider;
        [SerializeField] TMP_Text masterValue;
        [SerializeField] Slider soundSlider;
        [SerializeField] TMP_Text soundValue;

        [Header("Visual Effects")]
        [SerializeField] Button effectsButton;
        [SerializeField] TMP_Text effectsLabel;
        [SerializeField] Sprite effectsOnSprite;
        [SerializeField] Sprite effectsOffSprite;

        [Header("Sound")]
        [SerializeField] AudioSource sound;
        [SerializeField] AudioClip clickSound;
        [Tooltip("Played while a slider is dragged, so the player hears the new volume.")]
        [SerializeField] AudioClip tickSound;

        bool open;
        bool inSettings;
        float nextTickAt;

        void Start()
        {
            continueButton.onClick.AddListener(Close);
            settingsButton.onClick.AddListener(() => ShowSettings(true));
            backButton.onClick.AddListener(() => ShowSettings(false));
            quitButton.onClick.AddListener(Quit);
            masterSlider.onValueChanged.AddListener(OnMasterChanged);
            soundSlider.onValueChanged.AddListener(OnSoundChanged);
            effectsButton.onClick.AddListener(ToggleEffects);

            backdrop.Snap(Vector2.zero, 1f, 0f);
            window.Snap(ClosedOffset, 0.94f, 0f);
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
                return;

            if (inSettings)
                ShowSettings(false);
            else if (open)
                Close();
            else if (SceneTakesInput())
                Open();
        }

        void OnDisable()
        {
            if (open)
                Time.timeScale = 1f;
        }

        static bool SceneTakesInput()
        {
            BaseInputModule module = EventSystem.current != null ? EventSystem.current.currentInputModule : null;
            return module != null && module.isActiveAndEnabled;
        }

        void Open()
        {
            open = true;
            Time.timeScale = 0f;

            RefreshSettings();
            title.text = "Paused";
            menuPage.Snap(Vector2.zero, 1f, 1f);
            settingsPage.Snap(PageOffset, 1f, 0f);
            backdrop.To(Vector2.zero, 1f, 1f, 0.25f);
            window.To(Vector2.zero, 1f, 1f, 0.35f, 0f, Ease.OutBack);
            sound.PlayOneShot(clickSound, ClickVolume);
        }

        void Close()
        {
            open = false;
            Time.timeScale = 1f;

            backdrop.To(Vector2.zero, 1f, 0f, 0.25f);
            window.To(ClosedOffset, 0.94f, 0f, 0.2f);
            sound.PlayOneShot(clickSound, ClickVolume);
        }

        void ShowSettings(bool shown)
        {
            inSettings = shown;
            title.text = shown ? "Settings" : "Paused";
            menuPage.To(shown ? -PageOffset : Vector2.zero, 1f, shown ? 0f : 1f, 0.25f);
            settingsPage.To(shown ? Vector2.zero : PageOffset, 1f, shown ? 1f : 0f, 0.25f);
            sound.PlayOneShot(clickSound, ClickVolume);

            if (!shown)
                GameSettings.Save();
        }

        void OnMasterChanged(float value)
        {
            GameSettings.SetMasterVolume(value);
            RefreshSettings();
            Tick();
        }

        void OnSoundChanged(float value)
        {
            GameSettings.SetSoundVolume(value);
            RefreshSettings();
            Tick();
        }

        void ToggleEffects()
        {
            GameSettings.SetVisualEffects(!GameSettings.VisualEffects);
            RefreshSettings();
            sound.PlayOneShot(clickSound, ClickVolume);
        }

        void RefreshSettings()
        {
            masterSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            soundSlider.SetValueWithoutNotify(GameSettings.SoundVolume);
            masterValue.text = Percent(GameSettings.MasterVolume);
            soundValue.text = Percent(GameSettings.SoundVolume);
            effectsButton.image.sprite = GameSettings.VisualEffects ? effectsOnSprite : effectsOffSprite;
            effectsLabel.text = GameSettings.VisualEffects ? "On" : "Off";
        }

        static string Percent(float value) => $"{Mathf.RoundToInt(value * 100f)}%";

        void Tick()
        {
            if (Time.unscaledTime < nextTickAt)
                return;

            nextTickAt = Time.unscaledTime + TickInterval;
            sound.PlayOneShot(tickSound, TickVolume);
        }

        static void Quit()
        {
            GameSettings.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
