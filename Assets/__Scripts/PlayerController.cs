
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityStandardAssets.CrossPlatformInput;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
[RequireComponent(typeof(HideObject))]
[RequireComponent(typeof(ShipParts))]
public class PlayerController : MonoBehaviour
{
	//bullet

	public GameObject bullet;
	public Transform firingPoint;
	[HideInInspector]
	public AudioSource blastSound;

	//movement

	public float speed = 1;
	public float maxTilt = 30;
	private Vector3 axis;
	public bool backwardsTilt;
	public bool moving;

	//death

	public int maxJumps = 3;
	private int _currentJumps;
	public bool jumping;
	const int _STARTJUMPS = 3;
	public int respawnTime = 2;
	public bool dead;
	[HideInInspector]
	public AudioSource explosionSound;

	//player
	
	const int _MAXSCORE = 100000000;
	int _score;
	private Rigidbody _rbPlayer;
	private CapsuleCollider _playerCollider;
	private ShipParts _shipParts;
	PlayerScriptableObject _playerInfo;
	bool inputEnabled = true;
	private HideObject _playerVisibility; 

	//effects

	public TrailRenderer trail;

	//events (I should have made these delagates but oh well)
	public UnityEvent OnJump;
	public UnityEvent OnDeath;
	public UnityEvent OnRespawn;

	//AI
	[SerializeField]
	private GameObject playerAI;

    private void Awake()
	{
		_shipParts = GetComponent<ShipParts>();
		_rbPlayer = GetComponent<Rigidbody>();
		_playerCollider = GetComponent<CapsuleCollider>();
        _playerVisibility = GetComponent<HideObject>();
		_currentJumps = _STARTJUMPS;
		playerAI.SetActive(false);
	}

    void Start()
	{
		//update UI
		UIScript.UpdateJumps(_currentJumps);
		UIScript.UpdateScore(_score);
		_playerInfo = AsteraX.GetPlayerInfo();

		//AsteraX.StaticSoundEffectCheck();//updates the values
		blastSound = gameObject.AddComponent<AudioSource>();
		blastSound.clip = _playerInfo.blasterSound;
		blastSound.outputAudioMixerGroup = AsteraX.GetEffectMixer();

		explosionSound = gameObject.AddComponent<AudioSource>();
		explosionSound.clip = _playerInfo.explosionSound;
        explosionSound.outputAudioMixerGroup = AsteraX.GetEffectMixer();
        //initializing events

        if (OnJump == null)
		{
			OnJump = new UnityEvent();
		}
		if (OnDeath == null)
		{
			OnDeath = new UnityEvent();
		}
		if (OnRespawn == null)
		{
			OnRespawn = new UnityEvent();
		}
	}

    private void OnEnable()
    {
		AsteraX.onStartAIMode += StartAIMode;
        AsteraX.onEndAIMode += EndAIMode;
    }

    private void OnDisable()
    {
        AsteraX.onStartAIMode -= StartAIMode;
        AsteraX.onEndAIMode -= EndAIMode;
    }
    //normally i'd do the updating in another script, but want to save some time.
    void Update()
	{
#if !TESTING_AI
		axis = new Vector2(CrossPlatformInputManager.GetAxis("Horizontal"), CrossPlatformInputManager.GetAxis("Vertical"));

		bool fire = CrossPlatformInputManager.GetButtonDown("Fire1");
		
		if (fire && inputEnabled)
		{
			Fire();
		}

#endif
    }

    private void FixedUpdate()
	{
#if !TESTING_AI
        if(inputEnabled)
		{
            SimpleMove(axis, speed);
		}
#endif
        
    }

	private void OnTriggerEnter(Collider collision)
	{
#if !TESTING_AI
		if (collision.tag.Equals("Asteroid"))
        {
            jumping = true;

			_rbPlayer.velocity = Vector3.zero;
			_rbPlayer.angularVelocity = Vector3.zero;
			//playerHit?.Invoke();
			StartCoroutine(TryJump());
		}
#endif
	}

	/// <summary>
	/// Moves without collision checking.
	/// </summary>
	public void SimpleMove(Vector3 axis, float speed)
	{
		if (!jumping && AsteraX.GetLevel() != 0)
		{
			_rbPlayer.velocity = axis * speed;
			TiltWithVelocity(axis);
		}
    }


    public Bullet Fire()
	{
		if (!jumping && AsteraX.GetLevel() != 0 && Time.timeScale > 0)
		{
			if (bullet != null && firingPoint != null)
			{
				blastSound.Stop();
				blastSound.Play();

				Achievements.AddBulletsFired(1);
				Achievements.AchievementCheck();
				Vector3 firingVector = firingPoint.position;
				firingVector.z = 0;
				return Instantiate(bullet, firingVector, firingPoint.rotation).GetComponent<Bullet>();
			}
		}
		return null;
	}
    public Bullet Fire(float rotation)
    {
		if (!jumping && AsteraX.GetLevel() != 0 && Time.timeScale > 0)
		{
			if (bullet != null && firingPoint != null)
			{
				blastSound.Stop();
				blastSound.Play();

				Achievements.AddBulletsFired(1);
				Achievements.AchievementCheck();
				firingPoint.parent.localRotation = Quaternion.Euler(0, 0, rotation);
				Vector3 firingVector = firingPoint.position;
				firingVector.z = 0;
				return Instantiate(bullet, firingVector, firingPoint.rotation).GetComponent<Bullet>();
			}
		}
		return null;
    }

    void TiltWithVelocity(Vector3 axis)
	{
		axis = new Vector3(axis.y, -axis.x, 0);
		if (_shipParts.bodyParent != null)
		{
			_shipParts.bodyParent.transform.rotation = Quaternion.AngleAxis(maxTilt * axis.magnitude, axis);
		}
	}

	public IEnumerator TryJump()
	{
		Debug.Log("Player tried to jump!");
		if (_currentJumps > 0)
		{
			OnJump.Invoke();
			_playerCollider.enabled = false;
			yield return new WaitForSeconds(respawnTime);
			Vector3 randomPosition = ScreenBounds.RANDOM_ON_SCREEN_LOC_HALF;
			List<Asteroid> asteroids = AsteraX.ASTEROIDS;
			int infLoopSave = 0;
			int distance = 5;
			for (int i = 0; i < asteroids.Count;)
			{
				infLoopSave++;
				if (Vector3.Distance(randomPosition, asteroids[i].transform.position) > distance)
				{
					i++;
				}
				else
				{
					//one was in the way so trying again
					i = 0;
					randomPosition = ScreenBounds.RANDOM_ON_SCREEN_LOC_HALF;
					
				}

				//in case it doesn't work I reduce the distance so it will spawn eventually.

				if (infLoopSave > asteroids.Count * 100)
				{
					distance = distance >= 1 ? distance / 2 : 0;
					Debug.Log("Distance set too high, reduced to: " + distance);
					infLoopSave = 0;
				}
			}
			RemoveJumps(1);
			UIScript.UpdateJumps(_currentJumps);
			transform.position = randomPosition;
			OnRespawn.Invoke();
			_playerCollider.enabled = true;
			jumping = false;
		}
		else
		{
			explosionSound.Stop();
			explosionSound.Play();
			dead = true;
			_playerCollider.enabled = false;
			SaveGameManager.CheckHighScore(_score);
			UIScript.SetFinalScore(_score, AsteraX.GetLevel());
			CustomAnalytics.SendGameOver();
			CustomAnalytics.SendFinalShipPartChoice();
			OnDeath.Invoke();
		}
	}
	
	//get and setters

	public void AddJumps(int amount)
	{
		_currentJumps = _currentJumps + amount < maxJumps ? _currentJumps + amount : maxJumps;
		
	}
	public void RemoveJumps(int amount)
	{
		_currentJumps = _currentJumps - amount > 0 ? _currentJumps - amount : 0;
	}
	public int GetJumps()
	{
		return _currentJumps;
	}

	public void AddPoints(int amount)
	{
		_score = _score + amount < _MAXSCORE ? _score + amount : _MAXSCORE;
		Achievements.SetScore(_score);
		Achievements.AchievementCheck();
	}
	public void RemovePoints(int amount)
	{
		_score = _score - amount > 0 ? _score - amount : 0;
        Achievements.SetScore(_score);
        Achievements.AchievementCheck();
	}
	public int GetScore()
	{
		return _score;
	}

	//jump Effect
	public void InitJumpEffect()
	{
		ParticleSystem particle = Instantiate(PlayerScriptableObject.GetRandomJumpEffect(), transform.position, transform.rotation);

		particle.Play();
		Destroy(particle.gameObject, 4);
	}


	public void SetAxis(float x, float y)
    {
#if TESTING_AI
		x = Mathf.Clamp(x, -1, 1);
        y = Mathf.Clamp(y, -1, 1);
        axis = new Vector3(x, y);
#endif
    }


	public void Reset()
    {
		if (AsteraX.AIMODE)
		{
			transform.position = Vector3.zero;
			_rbPlayer.velocity = Vector3.zero;
            dead = false;
			jumping = false;
			_score = 0;
			_currentJumps = 3;
            _playerCollider.enabled = true;
            UIScript.UpdateJumps(_currentJumps);
            Debug.Log("Player values resetting..");
			OnRespawn.Invoke();
		}
    }

	/// <summary>
	/// Start using the AI created with MLAgents
	/// </summary>
	/// <param name="aiMode"></param>
	void StartAIMode() 
	{
        playerAI.SetActive(true);
        SetControlState(false);
	}

    /// <summary>
    /// End using the AI created with MLAgents
    /// </summary>
    /// <param name="aiMode"></param>
    void EndAIMode()
    {
        playerAI.SetActive(false);
        SetControlState(true);
    }

    /// <summary>
    /// Determines if controls should disabled or enabled
    /// </summary>
    void SetControlState(bool state)
    {
        inputEnabled = state;
    }

	private void HidePlayer() 
	{
		_playerVisibility.Hide();

    }
    private void ShowPlayer()
    {
        _playerVisibility.Show();

    }

}
