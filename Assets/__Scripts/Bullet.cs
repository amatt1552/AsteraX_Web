using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[RequireComponent(typeof(Rigidbody))]
public class Bullet : MonoBehaviour
{
	public float bulletSpeed = 20;
	public float lifetime = 2;
	private Rigidbody _rbBullet;
	public TrailRenderer trail;
	public bool bulletWrapped;
	bool hitSomething;
    bool missed;
    [SerializeField]
	Collider bulletCollider;
    [SerializeField]
    MeshRenderer bulletMesh;
    private IEnumerator coroutine;
    static int BULLET_ID_COUNT;
	public int currentID;

	//Event for when the bullet hits something.
    public delegate void BulletHit(int bulletID, Vector3 positionOnHit);
    public event BulletHit bulletHit;
    
	//Event for when the bullet hits nothing.
    public delegate void BulletMissed(int bulletID, Vector3 positionOnHit);
    public event BulletMissed bulletMissed;

    private void Awake()
    {
        _rbBullet = GetComponent<Rigidbody>();
        BULLET_ID_COUNT++;
		currentID = BULLET_ID_COUNT;
        coroutine = DestroySafe(lifetime);
        StartCoroutine(coroutine);
    }

    void Start ()
	{
		_rbBullet.AddForce(transform.forward * bulletSpeed, ForceMode.Impulse);
	}

    private void OnTriggerEnter(Collider collision)
    {
        if (collision.tag.Equals("Asteroid") && !missed)
        {
            StopCoroutine(coroutine);
            hitSomething = true;
            _rbBullet.velocity = Vector3.zero;
            bulletCollider.enabled = false;
            bulletMesh.enabled = false;
            bulletHit?.Invoke(currentID, transform.root.position);
            if (bulletWrapped)
            {
                Achievements.AddBulletWrap(1);
                Achievements.AchievementCheck();
            }
            //Debug.Log("Destroyed bullet " + name);
            Destroy(gameObject, 0.1f);
        }

    }

    IEnumerator DestroySafe(float time)
    {
        yield return new WaitForSeconds(time);
        if (!hitSomething) 
        { 
            missed = true;

            bulletCollider.enabled = false;
            bulletMesh.enabled = false;
            bulletMissed?.Invoke(currentID, transform.position);

            yield return new WaitForSeconds(0.1f);
            //Debug.Log("Destroyed bullet " + name);
            Destroy(gameObject);
        }
    }

    public void SetBulletWraped()
    {
        bulletWrapped = true;
    }
}
