using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// SettingsUI.cs - Game settings panel.
/// Sound, Music, Vibration toggles, language selection, etc.
/// </summary>
public class SettingsUI : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private GameObject settingsPanel;

    [Header("Audio")]
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private Toggle vibrationToggle;

    [Header("Buttons")]
    [SerializeField] private Button closeButton;
    [SerializeField] private Button rateUsButton;
    [SerializeField] private Button privacyButton;
    [SerializeField] private Button restoreButton;
    [SerializeField] private Button languageButton;

    [Header("Language")]
    [SerializeField] private TMP_Dropdown languageDropdown;

    private void Start()
    {
        if (closeButton != null)
            closeButton.onClick.AddListener(Close);

        if (musicVolumeSlider != null)
            musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);

        if (sfxVolumeSlider != null)
            sfxVolumeSlider.onValueChanged.AddListener(OnSFXVolumeChanged);

        if (vibrationToggle != null)
            vibrationToggle.onValueChanged.AddListener(OnVibrationChanged);

        if (rateUsButton != null)
            rateUsButton.onClick.AddListener(OnRateUsClicked);

        if (privacyButton != null)
            privacyButton.onClick.AddListener(OnPrivacyClicked);

        if (restoreButton != null)
            restoreButton.onClick.AddListener(OnRestoreClicked);

        LoadSettings();
    }

    /// <summary>
    /// Opens the settings panel.
    /// </summary>
    public void Open()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(true);

        LoadSettings();
    }

    /// <summary>
    /// Closes the settings panel.
    /// </summary>
    public void Close()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);
    }

    /// <summary>
    /// Loads saved settings.
    /// </summary>
    private void LoadSettings()
    {
        if (musicVolumeSlider != null && GameManager.Instance?.AudioManager != null)
            musicVolumeSlider.value = GameManager.Instance.AudioManager.MusicVolume;

        if (sfxVolumeSlider != null && GameManager.Instance?.AudioManager != null)
            sfxVolumeSlider.value = GameManager.Instance.AudioManager.SFXVolume;

        if (vibrationToggle != null)
            vibrationToggle.isOn = PlayerPrefs.GetInt("Vibration", 1) == 1;
    }

    private void OnMusicVolumeChanged(float value)
    {
        if (GameManager.Instance?.AudioManager != null)
            GameManager.Instance.AudioManager.MusicVolume = value;
    }

    private void OnSFXVolumeChanged(float value)
    {
        if (GameManager.Instance?.AudioManager != null)
            GameManager.Instance.AudioManager.SFXVolume = value;
    }

    private void OnVibrationChanged(bool enabled)
    {
        PlayerPrefs.SetInt("Vibration", enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void OnRateUsClicked()
    {
        // Open Google Play Store page
        Application.OpenURL("market://details?id=com.yourcompany.outletsrush");
    }

    private void OnPrivacyClicked()
    {
        Application.OpenURL("https://yourcompany.com/privacy");
    }

    private void OnRestoreClicked()
    {
        if (GameManager.Instance?.IAPManager != null)
            GameManager.Instance.IAPManager.RestorePurchases();
    }
}
