using Google.Protobuf.WellKnownTypes;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Achievements : MonoBehaviour
{
	public string highScoreTitle;
	public string highScoreDescription;
	public AchievementSettings[] settings;
	private Progress _progress;
	private Queue<AchievementSettings> _settingsQueue;
	static int _ASTEROIDS_HIT;
	static int _BULLET_WRAP_COUNT;
	static int _BULLETS_FIRED;
	static int _SCORE;
	public static bool GOT_HIGH_SCORE;
	private bool _newHighScore;
	
	public float displayTime;

	private static Achievements _S;

	private void Start()
	{
		//stores the high score and all that.
		_progress = new Progress();
		if (_S == null)
			_S = this;
		_settingsQueue = new Queue<AchievementSettings>();
		_SCORE = 0;
		
		SaveGameManager.Load();
	}
	private void Update()
	{
        //queue for achievements.
        if (_settingsQueue.Count > 0)
		{
			if (UIScript.AchievementDone())
			{
				AchievementSettings setting = _settingsQueue.Peek();
				UIScript.DisplayAchievementForTime(displayTime, setting.title, setting.description.Replace("#", "" + setting.count));
				_settingsQueue.Dequeue();
			}
		}
	}

	//decided I'd try to only run this on an event(aka when the value changed) so after I add the value
	//I just call it on the script I added it from. plan on making methods later to make it simpler.
	/// <summary>
	/// make sure to call this after changing variables
	/// </summary>
	public static void AchievementCheck()
	{
		if (AsteraX.AIMODE) 
		{
			return;
		}
		if (SaveGameManager.CheckHighScore(_SCORE) && !_S._newHighScore)
		{
			_S._newHighScore = true;
			AchievementSettings highScoreSettings = new AchievementSettings();
			highScoreSettings.title = _S.highScoreTitle;
			highScoreSettings.description = _S.highScoreDescription;
			highScoreSettings.count = _SCORE;
			_S._settingsQueue.Enqueue(highScoreSettings);
			UIScript.SetGameOverText("HIGH SCORE!");
		}
		foreach (AchievementSettings setting in _S.settings)
		{

			switch ((int)setting.achievementType)
			{
				case 0://LuckyShot
					if (_BULLET_WRAP_COUNT >= setting.count && !setting.complete)
					{
						setting.complete = true;
						_S._settingsQueue.Enqueue(setting);
						CustomAnalytics.SendAchievementUnlocked(setting);
					}
					break;
				case 1://AsteroidHitCount
					if (_ASTEROIDS_HIT >= setting.count && !setting.complete)
					{
						setting.complete = true;
						_S._settingsQueue.Enqueue(setting);
						CustomAnalytics.SendAchievementUnlocked(setting);
					}
					break;
				case 2://BulletsFired
					if (_BULLETS_FIRED >= setting.count && !setting.complete)
					{
						setting.complete = true;
						_S._settingsQueue.Enqueue(setting);
						CustomAnalytics.SendAchievementUnlocked(setting);
					}
					break;
				case 3://Points
					if (_SCORE >= setting.count && !setting.complete)
					{
						setting.complete = true;
						_S._settingsQueue.Enqueue(setting);
						CustomAnalytics.SendAchievementUnlocked(setting);
					}
					break;
				case 4://LevelsComplete
					if (AsteraX.GetLevel() >= setting.count && !setting.complete)
					{
						setting.complete = true;
						_S._settingsQueue.Enqueue(setting);
						CustomAnalytics.SendAchievementUnlocked(setting);
					}
					break;
				default:
					break;

			}

			UIScript.UnlockToggleFromAchievement(setting);
		}
		SaveGameManager.Save();
		
	}
	void UpdateProgress()
	{
        

        if (_SCORE > _progress.highScore)
		{
			_progress.highScore = _SCORE;
			GOT_HIGH_SCORE = true;
		}
		_progress.asteroidsHit = _ASTEROIDS_HIT;
		_progress.bulletsFired = _BULLETS_FIRED;
		_progress.bulletWrapCount = _BULLET_WRAP_COUNT;
		_progress.currentBody = UIScript.GetActiveBodyIndex();
		_progress.currentTurret = UIScript.GetActiveTurretIndex();
	}
	public static void LoadDataFromSaveFile(SaveFile saveFile)
	{
        
        _S.settings = saveFile.achievements;
		_S._progress = saveFile.progress;
		_ASTEROIDS_HIT = _S._progress.asteroidsHit;
		_BULLETS_FIRED = _S._progress.bulletsFired;
		_BULLET_WRAP_COUNT = _S._progress.bulletWrapCount;
		UIScript.SetActiveBodyIndex(_S._progress.currentBody);
		UIScript.SetActiveTurretIndex(_S._progress.currentTurret);
		Debug.Log("current body: " +  UIScript.GetActiveBodyIndex());
	}
	public static AchievementSettings[] GetAchievements()
	{
        return _S.settings;
	}
	public static void ClearAchievements()
	{
        
        _S._progress = new Progress();
		UIScript.SetActiveBodyIndex(0);
		UIScript.SetActiveTurretIndex(0);
		_ASTEROIDS_HIT = 0;
		_BULLETS_FIRED = 0;
		_BULLET_WRAP_COUNT = 0;
		foreach (AchievementSettings setting in _S.settings)
		{
			setting.complete = false;
		}
		
	}
	public static Progress GetProgress()
	{
		
		_S.UpdateProgress();
		return _S._progress;
	}

    // add to achievements
    public static void AddAsteroidsHit(int value)
    {
		if (AsteraX.AIMODE) 
		{
			return;
		}
		_ASTEROIDS_HIT += value;
    }

    public static void AddBulletWrap(int value)
    {
        if (AsteraX.AIMODE)
        {
            return;
        }
        _BULLET_WRAP_COUNT += value;
    }
    public static void AddBulletsFired(int value)
    {
        if (AsteraX.AIMODE)
        {
            return;
        }
        _BULLETS_FIRED += value;
    }
    public static void SetScore(int value)
    {
        if (AsteraX.AIMODE)
        {
            return;
        }
        _SCORE = value;
    }

    public static int GetScore()
    {
        return _SCORE;
    }
}

[System.Serializable]
public class AchievementSettings
{
	public enum AchievementType
	{
		LuckyShot,
		AsteroidHitCount,
		BulletsFired,
		Points,
		LevelsComplete
	}
	public enum PartAwarded
	{
		Turret,
		Body
	}


	public AchievementType achievementType;
	public string title;
	[Tooltip("add a # where you want to display a value")]
	public string description;
	public int count;
	public PartAwarded partAwarded;
	public int indexOfPart;
	[SerializeField]
	private bool _complete;

	public bool complete
	{
		get { return _complete; }
		internal set { _complete = value; }
	}

}
