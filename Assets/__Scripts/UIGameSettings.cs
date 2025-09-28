using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static TMPro.TMP_Dropdown;
using System;

public class UIGameSettings : MonoBehaviour
{
    bool visible;
    [SerializeField]
    CanvasGroup canvasGroup;

    [Header("Bottom bar UI elements")]
    [SerializeField]
    TMP_Dropdown levelSelection;
    [SerializeField]
    TMP_Dropdown gameSpeed;
    [SerializeField]
    Toggle reload;
    [SerializeField]
    Toggle muteMusic;
    [SerializeField]
    Toggle muteEffects; 
    [SerializeField]
    Button quit;

    [Header("Side bar UI elements")]
    [SerializeField]
    Button showHideStatistics;
    [SerializeField]
    GameObject statisticsPanel;
    [SerializeField]
    TMP_Text[] statisticsUI;

    // Values for statistics
    static float LEVEL_FIVE_REACHED;
    static float LEVEL_TEN_COMPLETED;
    static int GAMES_PLAYED;

    #region Enable and disable listeners
    private void OnEnable()
    {
        // Listeners used to activate and deactivate UI attached to this script.
        // Made seperate from other listeners as these always needs to be active.
        AsteraX.onStartAIMode += StartAIModeListener;
        AsteraX.onEndAIMode += EndAIModeListener;
        AsteraX.onGameStart += GameStartListener;
    }

    private void OnDisable()
    {
        // Turns off listeners on disable
        // This should not ever be disabled but this stops things from running if it does.
        AsteraX.onStartAIMode -= StartAIModeListener;
        AsteraX.onEndAIMode -= EndAIModeListener;
        AsteraX.onGameStart -= GameStartListener;

        // Disables other listeners if UI still visible
        if (visible) 
        {
            EndAIModeListener();
        }
    }

    // Listeners separated from on enable to better control when listeners are active.
    // Listener for AddLevelCompleteListener conflicts with levelSelection for example.
    private void EnableListeners()
    {
        // Listeners from AsteraX
        AsteraX.AddLevelCompleteListener(OnLevelComplete);
        AsteraX.AddLevelCompleteListener(UpdateStatisticsListener);

        // Listeners from UI
        levelSelection.onValueChanged.AddListener(OnLevelSelectListener);
        gameSpeed.onValueChanged.AddListener(OnSpeedSelectListener);
        reload.onValueChanged.AddListener(ReloadListener);
        muteMusic.onValueChanged.AddListener(MuteMusicListener);
        muteEffects.onValueChanged.AddListener(MuteEffectsListener);
        quit.onClick.AddListener(OnQuitListener);
        showHideStatistics.onClick.AddListener(ShowHideStatisticsListener);
    }

    private void DisableListeners()
    {
        // Listeners from AsteraX
        AsteraX.RemoveLevelCompleteListener(OnLevelComplete);
        AsteraX.RemoveLevelCompleteListener(UpdateStatisticsListener);

        // Listeners from UI
        levelSelection.onValueChanged.RemoveListener(OnLevelSelectListener);
        gameSpeed.onValueChanged.RemoveListener(OnSpeedSelectListener);
        reload.onValueChanged.RemoveListener(ReloadListener);
        muteMusic.onValueChanged.RemoveListener(MuteMusicListener);
        muteEffects.onValueChanged.RemoveListener(MuteEffectsListener);
        quit.onClick.RemoveListener(OnQuitListener);
    }
    #endregion Enable and disable listeners end

    #region Listeners from AsteraX script
    void OnLevelComplete()
    {
        // Listener removed to prevent this from being activated in a loop.
        levelSelection.onValueChanged.RemoveListener(OnLevelSelectListener);
        levelSelection.value = AsteraX.GetLevel() - 1;
        levelSelection.onValueChanged.AddListener(OnLevelSelectListener);
    }
    void StartAIModeListener() 
    {
        ShowMenu();
        EnableListeners();
    }

    void EndAIModeListener()
    {
        HideMenu();
        DisableListeners();
    }
    #endregion Listeners from AsteraX end

    #region Listeners for bottom bar 
    void OnLevelSelectListener(int index)
    {
        AsteraX.LoadLevel(index);
    }

    void OnSpeedSelectListener(int index)
    {
        AsteraX.SetGameSpeed(index);
    }
    void ReloadListener(bool value)
    {
        AsteraX.SetReloadState(reload.isOn);
    }

    void MuteMusicListener(bool value) 
    {
        AsteraX.MuteMusic(value);
    }

    void MuteEffectsListener(bool value)
    {
        AsteraX.MuteSoundEffects(value);
    }

    void OnQuitListener() 
    {
        AsteraX.EndAIMode();
    }
    #endregion Listeners from bottom bar end

    #region Listeners for side bar
    void UpdateStatisticsListener() 
    {
        // Update values based on current level
        if (AsteraX.GetLevel() == 5) 
        {
            LEVEL_FIVE_REACHED++;
            UpdateStatistics();
        }
        if (AsteraX.GetLevel() > 10)
        {
            LEVEL_TEN_COMPLETED++;
            UpdateStatistics();
        }
    }

    void ShowHideStatisticsListener() 
    {
        ToggleStatiticsVisiblity();
    }

    void GameStartListener() 
    {
        // Added due to needing to add onGameStart to OnEnable.
        // Listener would fire in play mode without this.
        if (AsteraX.AIMODE)
        {
            GAMES_PLAYED++;
            UpdateStatistics();
        }
    }

    #endregion Listeners for side bar end

    #region Menu visibility
    /// <summary>
    /// Used to hide this UI.
    /// Activated when AIMODE disabled.
    /// </summary>
    void HideMenu() 
    {
        canvasGroup.alpha = 0;
        canvasGroup.interactable = false; 
        canvasGroup.blocksRaycasts = false;
        visible = false;
    }

    /// <summary>
    /// Used to show this UI.
    /// Activated on AIMODE enabled.
    /// </summary>
    void ShowMenu() 
    {
        InitSounds();
        InitLevelSelection();
        InitGameSpeed();
        canvasGroup.alpha = 1;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
        visible = true;
    }
    #endregion Visibility end

    #region Side bar functions
    // Want to update this to make it less manual later.
    void UpdateStatistics() 
    {
        if (statisticsUI.Length >= 3) 
        {
            float levelFivePercent = LEVEL_FIVE_REACHED / GAMES_PLAYED * 100;
            float levelTenPercent = LEVEL_TEN_COMPLETED / GAMES_PLAYED * 100;

            statisticsUI[0].text = "Level 5 Reached:\n" + LEVEL_FIVE_REACHED + " (" + string.Format("{0:0.0}", levelFivePercent) + "%)";
            statisticsUI[1].text = "Level 10 Completed:\n" + LEVEL_TEN_COMPLETED + " (" + string.Format("{0:0.0}", levelTenPercent) + "%)";
            statisticsUI[2].text = "Games Played:\n" + GAMES_PLAYED;
        }
    }

    void ToggleStatiticsVisiblity() 
    {
        statisticsPanel.SetActive(!statisticsPanel.activeSelf);
    }
    #endregion Side bar functions end

    #region Bottom bar functions
    /// <summary>
    /// Called to initialize values in UI for level Selection 
    /// </summary>
    void InitLevelSelection() 
    {
        int maxLevels = AsteraX.MAX_LEVELS;
        levelSelection.ClearOptions();
        List<OptionData> optionData = new();
        for(int i = 0; i < maxLevels; i++) 
        {
            OptionData option = new();
            option.text = $"Level {i + 1}";
            optionData.Add(option);

        }
        levelSelection.options = optionData;
    }

    /// <summary>
    /// Called to initialize values in UI for game speed 
    /// </summary>
    void InitGameSpeed() 
    {
        List<float> speeds = AsteraX.GetGameSpeeds();
        gameSpeed.ClearOptions();
        List<OptionData> optionData = new();
        for (int i = 0; i < speeds.Count; i++)
        {
            OptionData option = new();
            option.text = string.Format("{0:0.0}", speeds[i]) + "x";
            optionData.Add(option);

        }
        gameSpeed.options = optionData;
    }

    /// <summary>
    /// Called to initialize values for music and sound effects
    /// </summary>
    void InitSounds() 
    {
        muteEffects.isOn = AsteraX.IsSoundEffectsMuted();
        muteMusic.isOn = AsteraX.IsMusicMuted();
    }
    #endregion Bottom bar functions end
}
