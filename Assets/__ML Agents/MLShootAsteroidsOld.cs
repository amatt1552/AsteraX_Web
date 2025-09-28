using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Policies;
using UnityStandardAssets.CrossPlatformInput;
public class MLShootAsteroidsOld : Agent 
{
    #region ----------------------Variables-----------------------
    [SerializeField]
    PlayerController controller;
    [SerializeField]
    BehaviorParameters behaviors; 
    [SerializeField]
    LayerMask mask;
    [SerializeField]
    ObjectInRange parentTrigger;

    //used to store information from firing bullets
    Dictionary<int, FiringInfo> firingInfo = new Dictionary<int, FiringInfo>();

    //for firerate
    [SerializeField]
    float fireCooldown = 0.5f;
    float fireCooldownTimestamp;

    //for survival rewards
    public float surviveCooldown = 1f;
    bool survivalTimerDone;

    //for reseting after time
    public float resetCooldown = 20f;
    bool resetTimerDone;

    bool fired;

    //for observations
    Vector3 observedFireDirection, firePosition, hitPosition, fireTarget, fireRotation;

    //for statistics
    //all statistics should be found in reward section
    StatsRecorder statsRecorder;
    float accuracy;
    float asteroidsHit;
    float asteroidsMissed;
    float asteroidsHitEpisode;
    float asteroidsMissedEpisode;
    float bulletsFired;
    float objectivesCompleted;
    float objectivesFailed;
    float objectivesTimedOut;

    #endregion

    #region -------------------Initialization---------------------
    private void Awake()
    {
        if (controller == null)
        {
            controller = GetComponent<PlayerController>();
        }
        if (behaviors == null)
        {
            behaviors = GetComponent<BehaviorParameters>();
        }
        
    }

    public override void Initialize()
    {
        enabled = controller != null;
        if (behaviors != null)
        {
            ResetTimers();
            AsteraX.AIMODE = !behaviors.IsInHeuristicMode();
            Debug.Log("AI-Mode enabled: " + AsteraX.AIMODE);
            statsRecorder = Academy.Instance.StatsRecorder;
        }
    }

    private void ResetTimers()
    {
        CancelInvoke(); 
        Invoke("SurvivalTimer", surviveCooldown);
        Invoke("ResetTimer", resetCooldown);
        fireCooldownTimestamp = 0;
       
    }

    private void ResetStatistics() 
    {
        asteroidsHitEpisode = 0;
        asteroidsMissedEpisode = 0;
    }
    #endregion

    #region -----------------------Timers-------------------------

    void SurvivalTimer() 
    {
        survivalTimerDone = true;
    }
    void ResetTimer()
    {
        resetTimerDone = true;
    }

    #endregion

    #region ------------------------Other-------------------------
    // Used if trying to teach manually
    //private void Update()
    //{
    //    if (!fired) 
    //    {
    //        fired = CrossPlatformInputManager.GetButtonDown("Fire1");
    //    }
    //}
    protected override void OnEnable()
    {
        base.OnEnable();
        //Asteroid.asteroidDestroyed += AsteroidDestroyed;
        parentTrigger.inRangeOnce += ParentEntered;
        //objectInRange.inRangeOnce += SomethingClose;
        //objectInRange.outOfRange += SomethingAvoided;
    }
    protected override void OnDisable()
    {
        base.OnDisable();
        //Asteroid.asteroidDestroyed -= AsteroidDestroyed;
        parentTrigger.inRangeOnce -= ParentEntered;
        //objectInRange.inRangeOnce -= SomethingClose;
        //objectInRange.outOfRange -= SomethingAvoided;
    }


    private void ParentEntered(Collider collision)
    {
        if (collision.tag.Equals("Asteroid") && enabled)
        {
            LostLevel();
        }
    }

    /// <summary>
    /// Shoots bullet based on a direction.
    /// </summary>
    /// <param name="fireDirection"></param>
    /// <param name="registerInfo"> Toggle recording extra information on firing. </param>
    void Shoot(Vector3 fireDirection, bool recordInfo = false)
    {
        // Fire bullet
        Bullet bullet;
        Vector3 forward = Vector3.up;
        float angle = Vector3.SignedAngle(fireDirection, forward, Vector3.back);
        bullet = controller.Fire(angle);


        // Record extra info
        if (recordInfo)
        {
            FiringInfo newInfo = new FiringInfo(bullet, fireDirection, controller.firingPoint.position, controller.firingPoint.eulerAngles);
            firingInfo.Add(bullet.currentID, newInfo);

            // Register bulletHit Event.
            bullet.bulletHit += BulletHitSometing;
            bullet.bulletMissed += BulletMissed;
        }

        // Use raycast to see if shot at an asteroid.
        Ray ray = new Ray();
        ray.direction = fireDirection;
        ray.origin = controller.firingPoint.position;
        RaycastHit hit;

        if (Physics.SphereCast(ray, 0.1f, out hit, 100, mask))
        {
            //Debug.Log("fired at something!");
            
            Debug.DrawLine(ray.origin, hit.point, Color.green, 1f);
            observedFireDirection = fireDirection;
            ShotInRightDirection();
        }
        else
        {
            //Debug.Log("fired at nothing!");
            Debug.DrawRay(ray.origin, fireDirection, Color.red, 1f);
            //observedFireDirection = fireDirection;
            ShotInWrongDirection();
        }

        // triggers recording statitics for bullets fired in tensorboard.
        RegisterShot();

    }
    #endregion

    #region ------------------Default Behavior--------------------
    public override void OnEpisodeBegin()
    {
        Debug.Log("Episode Began..");
        firingInfo.Clear();
        controller.Reset(); 
        ResetTimers();
        ResetStatistics();
    }
    public override void CollectObservations(VectorSensor sensor)
    {
        //sensor.AddObservation(Vector3.Distance(transform.position, fireTarget));
        sensor.AddObservation(observedFireDirection);
        //sensor.AddObservation(firePosition);
        //sensor.AddObservation(fireTarget);
        //sensor.AddObservation(fireRotation);

    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        if (AsteraX.AIMODE)
        {
            
            float directionX = actions.ContinuousActions[0];
            float directionY = actions.ContinuousActions[1];
            float fire = actions.DiscreteActions[0];
            
            // Gives points for surviving
            if (survivalTimerDone && AsteraX.GetLevel() > 0)
            {
                Invoke("SurvivalTimer",surviveCooldown);
                SurvivalUpdate();
                survivalTimerDone = false;
            }

            // Resets if level takes too long
            if (resetTimerDone && AsteraX.GetLevel() > 0)
            {
                Invoke("ResetTimer", resetCooldown);
                TimeUp();
                resetTimerDone = false;
            }

            // Prevents from shooting if on cooldown
            if (Time.time < fireCooldownTimestamp || AsteraX.GetLevel() < 1)
            {
                return;
            }

            // Makes it only shoot in specific angles.
            //float fireAxis = actions.DiscreteActions[1];
            //Debug.Log("fireAxis:" + fireAxis);
            // Divided by 2 to simulate negative values.
            //float maxAngles = simplePerception.segments / 2;
            //fireAxis = fireAxis - maxAngles != 0 ? (fireAxis - maxAngles) / maxAngles : 0;

            Vector3 direction = new Vector3(directionX, directionY);

            if (fire > 0)
            {
                Shoot(direction);
                //reset cooldown
                fireCooldownTimestamp = Time.time + fireCooldown;
                Debug.DrawLine(transform.position, transform.position + (direction * 100), Color.blue, 1);
            }
        }
    }
    #endregion

    #region ----------------------Heuristic-----------------------
    public override void Heuristic(in ActionBuffers actionsOut)
    {

        ActionSegment<int> discreteActions = actionsOut.DiscreteActions;
        ActionSegment<float> continuousActions = actionsOut.ContinuousActions;
        SetTarget(continuousActions, discreteActions);

        // Gives points for surviving
        if (survivalTimerDone && AsteraX.GetLevel() > 0)
        {
            Invoke("SurvivalTimer", surviveCooldown);
            SurvivalUpdate();
            survivalTimerDone = false;
        }

        // Resets if level takes too long
        if (resetTimerDone && AsteraX.GetLevel() > 0)
        {
            Invoke("ResetTimer", resetCooldown);
            TimeUp();
            resetTimerDone = false;
        }


        float directionX = continuousActions[0];
        float directionY = continuousActions[1];
        float fire = discreteActions[0];

        // Prevents from firing if on cooldown.
        if (Time.time < fireCooldownTimestamp || AsteraX.GetLevel() < 1)
        {
            return;
        }

        // Making it only shoot in angles related to what it can percieve.
        //float fireAxis = actions.DiscreteActions[1];
        //Debug.Log("fireAxis:" + fireAxis);

        // Divided by 2 to simulate negative values.
        //float maxAngles = simplePerception.segments / 2;
        //fireAxis = fireAxis - maxAngles != 0 ? (fireAxis - maxAngles) / maxAngles : 0;

        // Sets firing angle based on direction.
        Vector3 direction = new Vector3(directionX, directionY);
        if (fire > 0)
        {
            Shoot(direction);
            //reset cooldown
            fireCooldownTimestamp = Time.time + fireCooldown;
        }
        
    }

    void SetTarget(ActionSegment<float> continuousActions, ActionSegment<int> discreteActions) 
    {
        
        Vector3 closestEnemy = AsteraX.NearestAsteroid(transform.localPosition);
        if (closestEnemy != Vector3.zero)
        {
            Vector3 direction = closestEnemy - transform.localPosition;
            direction.z = 0f;
            direction.Normalize();
            
            continuousActions[0] = direction.x;
            continuousActions[1] = direction.y;

            discreteActions[0] = 1;

        }
        else
        {
            discreteActions[0] = 0;
        }
    }

    /* Something I got from somewhere..
    private void HeuristicAimbot(ActionSegment<float> continuousActions, ActionSegment<int> discreteActions)
    {
        if (_enemySpawnerManager == null)
        {
            Debug.LogWarning("This agent has no EnemySpawnerManager reference to aimbot. Are you in a training environment?");
            discreteActions[0] = 0;
            return;
        }

        Vector3 closestEnemy = _enemySpawnerManager.GetClosestEnemyPositionFromPlayer();
        if (closestEnemy != Vector3.zero)
        {
            Vector3 direction = closestEnemy - transform.localPosition;
            direction.y = 0f;
            direction.Normalize();

            continuousActions[2] = direction.x;
            continuousActions[3] = direction.z;

            discreteActions[0] = 1;

            discreteActions[0] = 1;
        }
        else
        {
            discreteActions[0] = 0;
        }
    }

    private void HeuristicAim(ActionSegment<float> continuousActions, ActionSegment<int> discreteActions)
    {
        Ray camRay = Camera.main.ScreenPointToRay(Input.mousePosition);
        Vector3 playerToMouse = Vector3.zero;
        RaycastHit floorHit;

        if (Physics.Raycast(camRay, out floorHit, 100f, _floorMask))
        {
            playerToMouse = floorHit.point - transform.localPosition;
            playerToMouse.y = 0f;
            playerToMouse.Normalize();
        }

        continuousActions[2] = playerToMouse.x;
        continuousActions[3] = playerToMouse.z;

        discreteActions[0] = _playerInputs.IsShooting ? 1 : 0;
    }*/

    #endregion

    #region -----------------------Rewards------------------------

    /// <summary>
    /// Called from a Unity Event in AsteraX.
    /// </summary>
    public void WonLevel()
    {
        if (enabled)
        { 
            objectivesCompleted++;
            statsRecorder.Add("DestroyAsteroids/objectivesCompleted", objectivesCompleted);
            Debug.Log("Won Level.");
            AddReward(+1.0f);
            EndEpisode();
        }
    }
    void LostLevel()
    {
        objectivesFailed++;
        statsRecorder.Add("DestroyAsteroids/objectivesFailed", objectivesFailed);
        Debug.Log("Lost Level.");
        AddReward(-0.5f);
        AsteraX._LevelReset(true, true);
        EndEpisode();
    }

    void TimeUp() 
    {
        objectivesTimedOut++;
        statsRecorder.Add("DestroyAsteroids/objectivesTimedOut", objectivesTimedOut);
        Debug.Log("Ran out of time.");
        AddReward(-0.5f);
        AsteraX._LevelReset(true, true);
        EndEpisode();
    }

    void SurvivalUpdate()
    {
        AddReward(-0.1f);
    }

    void BulletHitSometing(int id, Vector3 position)
    {
        try 
        {
            //Get info
            FiringInfo info = firingInfo[id];
            //fireDirection = info.fireDirection;
            //firePosition = info.firePosition;
            //hitPosition = position;
            //Remove from list
            info.bullet.bulletHit -= BulletHitSometing;
            info.bullet.bulletMissed -= BulletMissed;
            //firingInfo.Remove(id);

            //AddReward(+0.5f);
        }
        catch(KeyNotFoundException e) 
        {
            Debug.LogError("Hit Reward error: Bullet already removed from dictionary. " + e);
        }
    }

    void BulletMissed(int id, Vector3 position)
    {
        try
        {
            //Get info
            FiringInfo info = firingInfo[id];
            //fireDirection = info.fireDirection;
            //firePosition = info.startPosition;
            //hitPosition = position;
            //Remove from list
            info.bullet.bulletHit -= BulletHitSometing;
            info.bullet.bulletMissed -= BulletMissed;
            //firingInfo.Remove(id);
            //AddReward(-0.1f);
        }
        catch(KeyNotFoundException e) 
        {
            Debug.LogError("Missed Reward error: Bullet already removed from dictionary. " + e);
        }

    }

    void ShotInRightDirection() 
    {
        asteroidsHit++;
        asteroidsHitEpisode++;
        statsRecorder.Add("DestroyAsteroids/asteroidsHit", asteroidsHit);
        AddReward(1f);
    }
    void ShotInWrongDirection() 
    {
        asteroidsMissed++;
        asteroidsMissedEpisode++;
        statsRecorder.Add("DestroyAsteroids/asteroidsMissed", asteroidsMissed);
        AddReward(-0.05f);
    }

    void RegisterShot() 
    {
        bulletsFired++;
        float bulletsFiredEpisode = asteroidsMissedEpisode + asteroidsHitEpisode;
        accuracy = bulletsFiredEpisode != 0 ? asteroidsHitEpisode / bulletsFiredEpisode : 0;
        statsRecorder.Add("DestroyAsteroids/bulletsFired", bulletsFired);
        statsRecorder.Add("DestroyAsteroids/Accuracy Per Episode", accuracy);
    }
    
    #endregion
}

/// More detailed information on results for firing a bullet.
public class FiringInfo 
{
    public Bullet bullet;
    public Vector3 fireDirection, firePosition, fireRotation;

    public FiringInfo(Bullet newBullet, Vector3 newFireDirection, Vector3 newStartPosition, Vector3 newRotation) 
    {
        bullet = newBullet;
        fireDirection = newFireDirection;
        firePosition = newStartPosition;
        fireRotation = newRotation;
    }
}
