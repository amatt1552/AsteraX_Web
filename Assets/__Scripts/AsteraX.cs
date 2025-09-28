using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider))]
public class AsteraX : MonoBehaviour
{
	private static AsteraX _S;
	public AsteroidScriptableObject asteroidInfo;
	public PlayerScriptableObject playerInfo;

	public AudioSource menuMusic;
	public AudioSource playingMusic;
	public AudioMixerGroup musicMixer;
	public AudioMixerGroup effectMixer;

	public static List<Asteroid> ASTEROIDS;
	private bool _pause;
	private bool _levelCompleteOneShot;
	private bool _useLevelCompleteWait;
	private int _currentLevel = 0;
	public const int MAX_LEVELS = 10;
	public UnityEvent onLevelComplete;
	private bool _gameStarted;

	private PlayerController _playerController;
	public static bool DEAD;
	public static bool JUMPING;

	//Values for testing
	public static bool AIMODE;
	public int testingIntensity;
	public bool testingMovement;
	private float _playTimeScale;
	private int _currentSpeedIndex = 0;
	private bool _reloadState;
	[SerializeField]
	private List<float> _gameSpeeds = new();

	//Event for when AI mode has started
	public delegate void OnStartAIMode();
	public static event OnStartAIMode onStartAIMode;
	//Event for when AI mode has ended
	public delegate void OnEndAIMode();
	public static event OnEndAIMode onEndAIMode;
    //Event for game started
    public delegate void OnGameStart();
    public static event OnGameStart onGameStart;

    private void Awake()
	{
#if TESTING_AI
        playTimeScale = Time.timeScale;
		AIMODE = true;
		asteroidInfo.SetLevelProgression(asteroidInfo.testingProgression0);
        Invoke("StartGame", 2);
#else
		_playTimeScale = _gameSpeeds[_currentSpeedIndex];
#endif
        if (_S == null)
		{
			_S = this;
		}
		if (onLevelComplete == null)
		{
			onLevelComplete = new UnityEvent();
		}
		ASTEROIDS = new List<Asteroid>();
	}


	void Start()
	{
		//#if !TESTING_AI
		//Allows me to update the behavior of asteroids without releasing a new version.
		RemoteSettings.Updated += RemoteSettingsUpdated;
		//#else
		//InvokeRepeating("Asteroid2ndCheck",2,2);
		//#endif
		if (gameObject.DoesTagExist("Player"))
		{
			_playerController = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerController>();
		}

	}
	private void Update()
	{
		DEAD = _playerController.dead;
		JUMPING = _playerController.jumping;

		if (DEAD && !AIMODE)
		{
			menuMusic.enabled = true;
			playingMusic.enabled = false;
		}
	}

	void Asteroid2ndCheck()
	{
		float asteroidDistance = NearestAsteroidF(Vector3.zero);
		Debug.Log("Loading level failed. Trying again.");
		_levelCompleteOneShot = false;
		AsteroidCheck();
	}

	void AsteroidCheck()
	{
		
		
		if (ASTEROIDS.Count <= 0 && _gameStarted && !DEAD && !_levelCompleteOneShot)
		{
            // Allows player to respawn before spawning asteroids if hit.
            if (JUMPING)
            {
                _levelCompleteOneShot = true;
                Invoke("Asteroid2ndCheck", 4);
				Debug.Log("The final asteroid and the player hit eachother. checking for asteroids again.");
                return;
            }
            // This is so that the first level starts immediately
            if (_useLevelCompleteWait)
			{
				StartCoroutine("LevelCompleteWait", 0.5f);
			}
			else
			{
				_useLevelCompleteWait = true;
				LevelComplete();
			}
			_levelCompleteOneShot = true; 
			Invoke("Asteroid2ndCheck", 2);
        }
	}

	/// <summary>
	/// creates Asteroids based on info from AsteroidScriptableObject. Best to be called only once per level or on event.
	/// </summary>
	public void CreateAsteroids()
	{

		if (asteroidInfo != null && asteroidInfo.asteroidList != null)
		{
			for (int i = 0; i < asteroidInfo.targetAsteroidCount;)
			{
				//gets a random position within the bounds
				Vector3 randomPosition = Vector3.zero;
#if TESTING_AI
				if (testingMovement)
				{
                    randomPosition = ScreenBounds.RANDOM_OFF_SCREEN_LOC;
                }
				else 
				{
					randomPosition = ScreenBounds.RANDOM_ON_SCREEN_LOC; 
				}
#else
				randomPosition = ScreenBounds.RANDOM_ON_SCREEN_LOC;
#endif
				//gets a random rotation
				Quaternion randomRotation = Random.rotation;

				if (Vector3.Distance(randomPosition, _playerController.transform.position) > asteroidInfo.spawnDeadZone)
				{
					GameObject asteroid = Instantiate(asteroidInfo.GetRandomAsteroidPrefab(), randomPosition, randomRotation);
					//in case we forget to add the asteroid script
					if (asteroid.GetComponent<Asteroid>())
					{
#if TESTING_AI
						asteroid.GetComponent<Asteroid>().followMode = testingMovement && _currentLevel < 1;
#endif
						AddAsteroid(asteroid.GetComponent<Asteroid>());
					}
					else
					{
						Debug.LogError("ASTEROID SCRIPT NOT IS ON THE " + asteroid.name + " PREFAB! fix it.");
					}
					i++;
				}
			}
		}
	}

	public static void AddAsteroid(Asteroid asteroid)
	{
		if (ASTEROIDS.IndexOf(asteroid) == -1)
		{
			ASTEROIDS.Add(asteroid);
		}
	}
	public static void RemoveAsteroid(Asteroid asteroid)
	{
		if (ASTEROIDS.IndexOf(asteroid) != -1)
		{
			ASTEROIDS.Remove(asteroid);
			_S.AsteroidCheck();
		}
	}
	public static int GetLevel()
	{
		return _S._currentLevel;
	}

	public void RestartAfterTime(float time)
	{
		StartCoroutine("_RestartAfterTime", time);
	}
	IEnumerator _RestartAfterTime(float time)
	{
		yield return new WaitForSecondsRealtime(time);
		// Prevents game from going to main menu on defeat or game completion
		Debug.Log("restarting game");
		if (AIMODE)
		{
			UIScript.SetGameOver(false);
			// Handles level selection while reloading the levels.
			int level = _reloadState ? GetLevel() - 1 : 0;
			LoadLevel(level);
			_S._playerController.Reset();
            onGameStart.Invoke();
        }
		else
		{
			SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
		}
	}
	public void Quit(float time)
	{
		SaveGameManager.Save();
		SetPause(false);
		StartCoroutine("_RestartAfterTime", time);

	}

	public void StartGame()
	{
		_gameStarted = true;
		onGameStart?.Invoke();
        AsteroidCheck();
		UIScript.SetQuitActive(true);
#if TESTING_AI
		UIScript._HideMenu();
#endif

        menuMusic.enabled = false;
		playingMusic.enabled = true;
	}



	//Used for AI. 
	public static void _LevelReset(bool reload, bool forceReload = false)
	{
		_S.LevelComplete(reload, forceReload);
		_S._playerController.AddJumps(1);
	}

	string _currentHint; //ensures you don't get the same hint 
	public void LevelComplete(bool reload = false, bool forceReload = false)
    {
#if TESTING_AI
		bool oldReload = reload;
		if (_currentLevel > 0)
		{
			if (testingMovement) 
			{
                switch (testingIntensity)
                {

                    case 0:
                        reload = false;
                        asteroidInfo.SetLevelProgression(asteroidInfo.testingProgression1);
                        break;
                    case 1:
                        reload = false;
                        asteroidInfo.SetLevelProgression(asteroidInfo.testingProgression2);
                        break;
                    case 2:
                        reload = false;
                        break;
                }
            }
			else
			{
				switch (testingIntensity)
				{

					case 0:
						reload = true;
						break;
					case 1:
						reload = true;
						asteroidInfo.SetLevelProgression(asteroidInfo.testingProgression1);
						break;
					case 2:
						reload = false;
						asteroidInfo.SetLevelProgression(asteroidInfo.testingProgression2);
						break;
				}
			}
        }

		if (forceReload)
			reload = oldReload;
#endif
        if (AIMODE)
			reload = _reloadState;
			
		_currentLevel = reload ? _currentLevel : _currentLevel + 1;

		Achievements.AchievementCheck();

		if (_currentLevel == 1)
		{
			UIScript.SetLevelSettings(playerInfo.hint.hints[0]);
			_currentHint = playerInfo.hint.hints[0];
		}
		else if (_currentLevel > 10)
		{
			if (!AIMODE)
			{
				UIScript.SetLevelSettings("Congratulations! You won AsteraX!");
			}
			else
			{
				UIScript.SetLevelSettings("Congratulations! Cheater.");
            }
            onLevelComplete.Invoke();
            RestartAfterTime(4);
			return;
		}
		else
		{
			string tempHint = playerInfo.hint.GetRandomHint();
			while (tempHint.Equals(_currentHint))
			{
				tempHint = playerInfo.hint.GetRandomHint();
			}
			_currentHint = tempHint;
			UIScript.SetLevelSettings(_currentHint);
		}

		asteroidInfo.SetCurrentAsteroidCount();

		CustomAnalytics.SendLevelStart(_currentLevel);
		onLevelComplete.Invoke();

		//Destroys all bullets that exist
		string tag = "Bullet";
		foreach (GameObject bullet in GameObject.FindGameObjectsWithTag(tag))
		{
			Destroy(bullet);
		}
		//Destroys all asteroids that exist
		tag = "Asteroid";
		if (AIMODE)
		{
			foreach (GameObject asteroid in GameObject.FindGameObjectsWithTag(tag))
			{
				Destroy(asteroid);
			}
		}
		ASTEROIDS.Clear();
		//Adds asteroids to level
		CreateAsteroids();

		_levelCompleteOneShot = false;
		CancelInvoke();
	}
	/// <summary>
	/// waits for a time before considered being complete
	/// </summary>
	/// <param name="time"></param>
	/// <returns></returns>
	IEnumerator LevelCompleteWait(float time)
	{
		yield return new WaitForSeconds(time);
		LevelComplete();
	}

	//effects

	//maybe make explosion effect script
	public static void ExplosionEffect(Transform startTransform, float scale)
	{
		ParticleSystem particle = Instantiate(_S.asteroidInfo.GetRandomAsteroidExplosion(), startTransform.position, startTransform.rotation);

		particle.transform.localScale = Vector3.one * scale;
		particle.Play();
		Destroy(particle.gameObject, 1);
	}

	//pause
	public void SetPause()
	{
		_pause = UIScript.Paused();
		if (_pause)
		{
			Time.timeScale = 0;
			Achievements.AchievementCheck();
			UIScript.ShowPause(true);
		}
		else
		{
			Time.timeScale = _playTimeScale;
			UIScript.ShowPause(false);
		}

	}
	public void SetPause(bool pause)
	{

		if (pause)
		{
			Time.timeScale = 0;
			Achievements.AchievementCheck();
			UIScript.ShowPause(true);
		}
		else
		{
			Time.timeScale = _playTimeScale;
			UIScript.ShowPause(false);
		}

	}

	public bool GetPause()
	{
		return _pause;
	}

	//remote Settings
	void RemoteSettingsUpdated()
	{
		string newLevelProgression = RemoteSettings.GetString("levelProgression", "");
		if (newLevelProgression != "")
		{
			asteroidInfo.SetLevelProgression(newLevelProgression);
			Debug.Log("Remote Setting mission complete.");
		}
		else
		{
			Debug.Log("Remote Setting mission failed. we'll get them next time..");
		}
	}

	// Sounds

	public static AudioMixerGroup GetMusicMixer()
	{
		return _S.musicMixer;
	}

	public static AudioMixerGroup GetEffectMixer()
	{
		return _S.effectMixer;
	}

	public static bool IsMusicMuted()
	{
		GetMusicMixer().audioMixer.GetFloat("MusicVolume", out float value);
		return value <= -80f;
	}

	public static bool IsSoundEffectsMuted()
	{
		GetEffectMixer().audioMixer.GetFloat("EffectsVolume", out float value);
		return value <= -80f;
	}

	/// <summary>
	/// Sets music volume to 0 (on) or -80 (off).
	/// </summary>
	/// <param name="muted"></param>
	public static void MuteMusic(bool muted)
	{
		if (muted)
		{
			GetMusicMixer().audioMixer.SetFloat("MusicVolume", -80f);
		}
		else
		{
			GetMusicMixer().audioMixer.SetFloat("MusicVolume", 0f);
		}
	}

	/// <summary>
	/// Sets sound effect volume to 0 (on) or -80 (off).
	/// </summary>
	/// <param name="muted"></param>
	public static void MuteSoundEffects(bool muted)
	{
		if (muted)
		{
			GetEffectMixer().audioMixer.SetFloat("EffectsVolume", -80f);
		}
		else
		{
			GetEffectMixer().audioMixer.SetFloat("EffectsVolume", 0f);
		}
	}

	//get player info
	public static PlayerScriptableObject GetPlayerInfo()
	{
		return _S.playerInfo;
	}

	// Added methods for AI

	public static Vector3 NearestAsteroid(Vector3 playerPosition)
	{
		Vector3 targetAsteroid = Vector3.zero;
#if TESTING_AI
		float closest = Mathf.Infinity;
		foreach(Asteroid asteroid in ASTEROIDS) 
		{
			if (Vector3.Distance(asteroid.transform.position, playerPosition) < closest) 
			{
				targetAsteroid = asteroid.transform.position;
				closest = Vector3.Distance(asteroid.transform.position, playerPosition);

            }
		}
		//Debug.Log("targeted asteroid position: " + targetAsteroid);
		
#endif
		return targetAsteroid;
	}

	public static float NearestAsteroidF(Vector3 playerPosition)
	{
		float targetAsteroid = -1;
#if TESTING_AI

        float closest = Mathf.Infinity;
        foreach (Asteroid asteroid in ASTEROIDS)
        {
            if (Vector3.Distance(asteroid.transform.position, playerPosition) < closest)
            {
				targetAsteroid = Vector3.Distance(asteroid.transform.position, playerPosition);
                closest = targetAsteroid;

            }
        }
        //Debug.Log("targeted asteroid position: " + targetAsteroid);
#endif
		return targetAsteroid;

	}
	public static void AddLevelCompleteListener(UnityAction call)
	{
		_S.onLevelComplete.AddListener(call);
	}
	public static void RemoveLevelCompleteListener(UnityAction call)
	{
		_S.onLevelComplete.RemoveListener(call);
	}

	/// <summary>
	/// Starts demonstration of AI.
	/// </summary>
	public static void StartAIMode()
	{
		AIMODE = true;
		_S.StartGame();
		onStartAIMode.Invoke();
	}

	/// <summary>
	/// Exits demonstration of AI.
	/// </summary>
	public static void EndAIMode()
	{
		SetGameSpeed(0);
        AIMODE = false;
		_S.RestartAfterTime(0);
		onEndAIMode.Invoke();
	}

	/// <summary>
	/// Gets all preset speeds allowed in AI mode.
	/// </summary>
	public static List<float> GetGameSpeeds()
	{
		return _S._gameSpeeds;
	}

	/// <summary>
	/// Loads a specific level while in AIMODE
	/// </summary>
	public static void LoadLevel(int level)
	{
		if (AIMODE)
		{
            // Used to select right level while reloading
			level += _S._reloadState ? 1 : 0;
            _S._currentLevel = level;
			_S.LevelComplete();

        }
	}

	/// <summary>
	/// Needed for UIScript.. needs to be changed.
	/// </summary>
	public static float GetGameSpeed() 
	{
		return _S._gameSpeeds[_S._currentSpeedIndex];

    }

    /// <summary>
    /// Changes timescale of game while in AI mode.
    /// </summary>
    public static void SetGameSpeed(int index)
	{
        if (AIMODE)
        {
			_S._currentSpeedIndex = index;
			_S._playTimeScale = _S._gameSpeeds[index];
			Time.timeScale = _S._playTimeScale;
        }
    }

	/// <summary>
	/// reload a level after completing instead of progressing while in AI mode.
	/// </summary>
	/// <param name="value"></param>
	public static void SetReloadState(bool value) 
	{
        if (AIMODE)
        {
			_S._reloadState = value;
        }
    }
/// <summary>
/// Sets values using saved data 
/// </summary>
/// <param name="saveFile"></param>
public static void LoadDataFromSaveFile(SaveFile saveFile) 
	{
		MuteMusic(saveFile.muteMusic);
        MuteSoundEffects(saveFile.muteEffects);
    }
}
