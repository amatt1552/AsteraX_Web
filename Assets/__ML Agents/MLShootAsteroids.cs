using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Policies;
using UnityStandardAssets.CrossPlatformInput;
public class MLShootAsteroids : Agent 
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


    //for firerate
    [SerializeField]
    float fireCooldown = 0.5f;
    float fireCooldownTimestamp;

    //for survival rewards
    public float surviveCooldown = 1f;
    bool survivalTimerDone;

    //for reseting after time
    public float resetCooldown = 120f;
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
    protected override void OnEnable()
    {
        base.OnEnable();
        //adds listener to delegate event
        parentTrigger.inRangeOnce += ParentEntered;
        //adds listener to unity event
        AsteraX.AddLevelCompleteListener(WonLevel);
    }
    protected override void OnDisable()
    {
        base.OnDisable();
        parentTrigger.inRangeOnce -= ParentEntered;
        AsteraX.RemoveLevelCompleteListener(WonLevel);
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
    void Shoot(Vector3 fireDirection)
    {
        // Fire bullet
        Bullet bullet;
        Vector3 forward = Vector3.up;
        float angle = Vector3.SignedAngle(fireDirection, forward, Vector3.back);
        bullet = controller.Fire(angle);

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

        // triggers recording statitics for bullets fired.
        RegisterShot();

    }
    #endregion

    #region ------------------Default Behavior--------------------
    public override void OnEpisodeBegin()
    {
#if TESTING_AI
        Debug.Log("Episode Began..");
        controller.Reset(); 
#endif
        ResetTimers();
        ResetStatistics();
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        sensor.AddObservation(observedFireDirection);
    }

    /// <summary>
    /// Uses values from agent to aim and shoot asteroids.
    /// </summary>
    /// <param name="actions"></param>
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

    /// <summary>
    /// Used to teach AI if using imitation learning.
    /// Opted out of using.
    /// </summary>
    /// <param name="actionsOut"></param>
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


        // Sets firing angle based on direction.
        Vector3 direction = new Vector3(directionX, directionY);
        if (fire > 0)
        {
            Shoot(direction);
            //reset cooldown
            fireCooldownTimestamp = Time.time + fireCooldown;
        }
        
    }

    /// <summary>
    /// Picks the closest asteroid to fire at.
    /// Does not account for velocity.
    /// Opted out of using.
    /// </summary>
    /// <param name="continuousActions"></param>
    /// <param name="discreteActions"></param>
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

    #endregion

    #region -----------------------Rewards------------------------

    
    public void WonLevel()
    {
        if (enabled)
        {

#if TESTING_AI
            objectivesCompleted++;
            statsRecorder.Add("DestroyAsteroids/objectivesCompleted", objectivesCompleted);
            Debug.Log("Won Level.");
#endif
            AddReward(+1.0f);
            EndEpisode();
        }
    }
    void LostLevel()
    {
#if TESTING_AI
        objectivesFailed++;
        statsRecorder.Add("DestroyAsteroids/objectivesFailed", objectivesFailed);
        Debug.Log("Lost Level.");
        AsteraX._LevelReset(true, true);
#endif
        AddReward(-0.5f);
        EndEpisode();
    }

    void TimeUp() 
    {
#if TESTING_AI
        objectivesTimedOut++;
        statsRecorder.Add("DestroyAsteroids/objectivesTimedOut", objectivesTimedOut);
        Debug.Log("Ran out of time.");
        AddReward(-0.5f);
        AsteraX._LevelReset(true, true);
        EndEpisode();
#endif
    }

    void SurvivalUpdate()
    {
        AddReward(-0.1f);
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

    /// <summary>
    /// Only used for statistics.
    /// </summary>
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


