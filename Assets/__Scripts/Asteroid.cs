using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(ScreenWrap))]
[RequireComponent(typeof(Rigidbody))]
public class Asteroid : MonoBehaviour
{
	private AsteroidScriptableObject _asteroidInfo;
	private Rigidbody _rb;
	public ScreenWrap wrap;
	public float size;
	AudioSource _explosionSound;
	private PlayerController playerController;
	[Tooltip("Add Compound Colliders of asteroid here.")]
	public GameObject[] compoundColliders;
#if TESTING_AI
	public bool followMode;
	const float _FOLLOW_FORCE = 3;
#endif

	//events
	//[Header("Happens right before asteroid is destroyed")]
	public delegate void OnDestroy();
    public static event OnDestroy asteroidDestroyed;
    void Start ()
	{
		_rb = GetComponent<Rigidbody>();
		_asteroidInfo = AsteroidScriptableObject.S;
		playerController = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerController>();
		

		if (_asteroidInfo != null)
		{
			wrap = GetComponent<ScreenWrap>();
			//checks if has an parent and set values accordingly
			if (transform.parent == null)
			{
				EnableRB();
				size = _asteroidInfo.size > 0 ? _asteroidInfo.size: 1;
				transform.localScale = Vector3.one * size;
                //_rb.mass = size;
#if TESTING_AI

                if (followMode) 
				{
                    wrap.stopWrap = true;
                    Vector3 playerPosition = GameObject.FindGameObjectWithTag("Player").transform.position;
					Vector3 targetDirection = playerPosition - transform.localPosition;
                    SetForce(targetDirection.normalized, Random.Range(_asteroidInfo.minVelocity, _asteroidInfo.maxVelocity) * _FOLLOW_FORCE);
                    AddAngularVelocity(Random.insideUnitSphere * _asteroidInfo.maxAngularVelocity);
                }
				else
				{
#endif
					AddForce(Random.onUnitSphere, Random.Range(_asteroidInfo.minVelocity, _asteroidInfo.maxVelocity));
                    AddAngularVelocity(Random.insideUnitSphere * _asteroidInfo.maxAngularVelocity);
#if TESTING_AI
                }
#endif

			}
			else
			{
				_rb.mass = size * 3;
				DisableRB();
			}

			AddChildren();
		}

		
	}

	private void OnTriggerEnter(Collider collision)
	{
		if (collision.tag.Equals("Bullet"))
		{
			if (_asteroidInfo != null && enabled && transform.parent == null)
			{
				AsteroidHit(collision);
			}
			else if (_asteroidInfo != null && enabled && transform.parent != null)
			{
				//this makes sure it hits even when it was a child that was hit.
				//print("Hit Child");
				Transform parent = transform.root;
				if (parent.GetComponent<Asteroid>())
					parent.GetComponent<Asteroid>().AsteroidHit(collision);
			}
		}

	}

	//should probably change so that it adds the score and such on Achievements or AsteraX
	/// <summary>
	/// Handles destruction of the Asteroid when its hit
	/// </summary>
	/// <param name="collision"></param>
	public void AsteroidHit(Collider collision)
	{
		int childCount = transform.childCount;
		//getting bullet position for adding force to asteroid
		Vector3 collisionPosition = collision.transform.position;
		//updates score
		if (collision.gameObject.tag.Equals("Bullet"))
		{
			if (!AsteraX.DEAD)
			{
				playerController.AddPoints((int)Mathf.Pow(2, _asteroidInfo.size - size) * 100);
				Achievements.AddAsteroidsHit(1);
                Achievements.AchievementCheck();
            }
			UIScript.UpdateScore(playerController.GetScore());
		}

		for (int i = 0; i < childCount; i++)
		{
			Transform child = transform.GetChild(0);
			child.SetParent(null, true);

			if (child.GetComponent<Asteroid>())
			{
				Asteroid asteroidComp = child.GetComponent<Asteroid>();
				asteroidComp.EnableRB();
				asteroidComp.AddForceFromPoint(collisionPosition, Random.Range(_asteroidInfo.minVelocity, _asteroidInfo.maxVelocity));
				asteroidComp.AddAngularVelocity(Random.insideUnitSphere * _asteroidInfo.maxAngularVelocity);

			}

		}

		AsteraX.RemoveAsteroid(this);
        //starts onDestroy Event
        asteroidDestroyed?.Invoke();
        AsteraX.ExplosionEffect(transform, size);
		
		GameObject boom = new GameObject("BOOM");
		_explosionSound = boom.AddComponent<AudioSource>();
		_explosionSound.clip = _asteroidInfo.explosionSound;
		_explosionSound.outputAudioMixerGroup = AsteraX.GetEffectMixer();
		Destroy(boom, 5);
		_explosionSound.Play();
		//destroys this asteroid
#if MOBILE_INPUT
		foreach (GameObject col in compoundColliders)
		{
			Destroy(col);
		}
#endif
		gameObject.SetActive(false);
		Destroy(gameObject,0.1f);
	}

	public void EnableRB()
	{
		_rb.isKinematic = false;
		wrap.enabled = true;
		wrap.InBoundsCheck();
	}

	public void DisableRB()
	{
		_rb.isKinematic = true;
		wrap.enabled = false;
	}

	public void AddForce(Vector3 direction, float force)
	{
        _rb.velocity += direction * force / size;
	}
    public void SetForce(Vector3 direction, float force)
    {
        size = _asteroidInfo.size > 0 ? _asteroidInfo.size : 1;
        _rb.velocity = direction * force / size;
    }


    /// <summary>
    /// Like an explosion effect.
    /// </summary>
    /// <param name="forcePosition"></param>
    /// <param name="force"></param>
    public void AddForceFromPoint(Vector3 forcePosition, float force)
	{
		//_rb.velocity = Vector3.zero;
		Vector3 direction = Vector3.Normalize(_rb.transform.position - forcePosition);
		_rb.velocity += direction * force / size;
	}

	public void AddAngularVelocity(Vector3 angularVelocity)
	{
		_rb.angularVelocity = angularVelocity;
	}

	void AddChildren()
	{
		if (size > 1)
		{
			
			//maybe rename to asteroidComponent later
			Asteroid ast;
			for (int i = 0; i < _asteroidInfo.targetChildCount; i++)
			{
				GameObject asteroid = Instantiate(_asteroidInfo.GetRandomAsteroidPrefab());

				//in case my teamates forget to add the asteroid script
				if (asteroid.GetComponent<Asteroid>())
				{
					ast = asteroid.GetComponent<Asteroid>();
				}
				else
				{
					Debug.LogError("ASTEROID SCRIPT NOT IS ON THE " + asteroid.name + " ASSET! fix it.");
					ast = asteroid.AddComponent<Asteroid>();

				}
				
				ast.size = size - 1;
				AsteraX.AddAsteroid(asteroid.GetComponent<Asteroid>());

				Vector3 relPos = Random.onUnitSphere / 2;
				asteroid.transform.parent = transform;
				asteroid.transform.rotation = Random.rotation;
				asteroid.transform.localPosition = relPos;
				asteroid.transform.localScale = Vector3.one * _asteroidInfo.scaleOffset;
				asteroid.name = gameObject.name + "_" + i.ToString("00");
			}
		}
	}

#if TESTING_AI
	public void TeleportOnWrap() 
	{
        if (followMode && wrap != null)
		{
			wrap.stopWrap = true;
			Vector3 playerPosition = GameObject.FindGameObjectWithTag("Player").transform.position;
			transform.position = ScreenBounds.RANDOM_OFF_SCREEN_LOC;
            Vector3 targetDirection = playerPosition - transform.localPosition;
            SetForce(targetDirection.normalized, Random.Range(_asteroidInfo.minVelocity, _asteroidInfo.maxVelocity) * _FOLLOW_FORCE);
            AddAngularVelocity(Random.insideUnitSphere * _asteroidInfo.maxAngularVelocity);
        }
	}
#endif
}
