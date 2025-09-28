using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Policies;
using UnityStandardAssets.CrossPlatformInput;
public class MLAvoidAsteroidsOld : Agent
{
    [SerializeField]
    PlayerController controller;
    [SerializeField]
    SimpleRayPerception simplePerception;
    [SerializeField]
    BehaviorParameters behaviors;
    [SerializeField]
    ObjectInRange sensor;
    [SerializeField]
    ObjectInRange parentTrigger;
    [SerializeField]
    LayerMask mask;


    //for survival rewards
    public float surviveCooldown = 1f;
    float surviveCooldownTimestamp;

    //for winning after time
    public float winCooldown = 60f;
    float winCooldownTimestamp;

    //for statistics
    StatsRecorder statsRecorder;
    float objectivesCompleted;
    float objectivesFailed;

    private void Awake()
    {
        if (controller == null)
        {
            controller = GetComponent<PlayerController>();
        }

        surviveCooldownTimestamp = Time.time + surviveCooldown;
        winCooldownTimestamp = Time.time + winCooldown;

        if (behaviors == null)
        {
            behaviors = GetComponent<BehaviorParameters>();
        }
        
    }

    public override void Initialize()
    {
        if (behaviors != null)
        {
            surviveCooldownTimestamp = Time.time + surviveCooldown;
            winCooldownTimestamp = Time.time + winCooldown;
            AsteraX.AIMODE = !behaviors.IsInHeuristicMode();
            Debug.Log("AI-Mode enabled: " + AsteraX.AIMODE);
            statsRecorder = Academy.Instance.StatsRecorder;
        }
    }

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


    #region ------------------Default Behaviour-------------------
    public override void OnEpisodeBegin()
    {
        Debug.Log("Episode Began..");
        controller.Reset(); 
        surviveCooldownTimestamp = Time.time + surviveCooldown;
        winCooldownTimestamp = Time.time + winCooldown;
        //fireCooldownTimestamp = Time.time + fireCooldown;
    }
    public override void CollectObservations(VectorSensor sensor)
    {
        
        sensor.AddObservation(transform.position);
        //for (int i = 0; i < simplePerception.segments; i++)
        //{
        //    Vector3 asteroidParent = simplePerception.GetTarget(i);
        //    Vector3 asteroidDirection = simplePerception.GetPoint(i) - transform.position;
        //    sensor.AddObservation(asteroidParent);
        //    sensor.AddObservation(asteroidDirection.normalized);
        //}

        /*for (int i = 0; i < MAX_OBSERVATIONS - 2 && i < asteroids.Length; i++) 
        {
            
            if(asteroids[i] != null) 
            {
                sensor.AddObservation((asteroids[i].transform.position - transform.position).normalized);
            }
        }*/

    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        if (AsteraX.AIMODE)
        {
            //if (Vector3.Distance(transform.position, Vector3.zero) >= 30) 
            //{
            //    PlayerOutOfBounds();
            //    return;
            //}

            float moveX = Mathf.Round(actions.ContinuousActions[0]);
            float moveY = Mathf.Round(actions.ContinuousActions[1]);

            controller.SimpleMove(new Vector2(moveX, moveY), controller.speed);

            //gives points for surviving
            if (Time.time >= surviveCooldownTimestamp && AsteraX.GetLevel() > 0)
            {
                AddReward(0.1f);
                surviveCooldownTimestamp = Time.time + surviveCooldown;
            }

            //wins over time
            if (Time.time >= winCooldownTimestamp && AsteraX.GetLevel() > 0)
            {
                Debug.Log("You win! starting next Level..");
                winCooldownTimestamp = Time.time + winCooldown;
                WonLevel();
            }


        }
    }
    

    #endregion

    #region ----------------------Heuristic-----------------------
    public override void Heuristic(in ActionBuffers actionsOut)
    {

        ActionSegment<int> discreteActions = actionsOut.DiscreteActions;
        ActionSegment<float> continuousActions = actionsOut.ContinuousActions;
        Vector2 axis = new Vector2(CrossPlatformInputManager.GetAxis("Horizontal"), CrossPlatformInputManager.GetAxis("Vertical"));
        //SetTarget(continuousActions, discreteActions);

        continuousActions[0] = axis.x;
        continuousActions[1] = axis.y;
        controller.SimpleMove(new Vector2(continuousActions[0], continuousActions[1]), controller.speed); 

        //gives points for surviving
        if (Time.time >= surviveCooldownTimestamp && AsteraX.GetLevel() > 0)
        {
            AddReward(0.1f);
            surviveCooldownTimestamp = Time.time + surviveCooldown;
        }
        //wins if lasts long enough
        if (Time.time >= winCooldownTimestamp && AsteraX.GetLevel() > 0)
        {
            Debug.Log("You win! starting next Level..");
            winCooldownTimestamp = Time.time + winCooldown;
            WonLevel();
        }

    }

    //void SetTarget(ActionSegment<float> continuousActions, ActionSegment<int> discreteActions) 
    //{
        
    //    Vector3 closestEnemy = AsteraX.NearestAsteroid(transform.localPosition);
    //    if (closestEnemy != Vector3.zero)
    //    {
    //        Vector3 direction = closestEnemy - transform.localPosition;
    //        direction.z = 0f;
    //        direction.Normalize();
            
    //        continuousActions[0] = direction.x;
    //        continuousActions[1] = direction.y;

    //        discreteActions[0] = 1;

    //    }
    //    else
    //    {
    //        discreteActions[0] = 0;
    //    }
    //}

    #endregion

    #region -----------------------Rewards------------------------

    public void WonLevel() 
    {
        Debug.Log("Won Level.");
        objectivesCompleted++;
        statsRecorder.Add("DodgeAsteroids/Objectives Completed", objectivesCompleted);
        AddReward(+1.0f); 
        AsteraX._LevelReset(false);
        EndEpisode(); 
    }
    void LostLevel()
    {
        Debug.Log("Lost Level"); 
        objectivesFailed++;
        statsRecorder.Add("DodgeAsteroids/Objectives Failed", objectivesFailed);
        AddReward(-0.5f);
        AsteraX._LevelReset(true, true);
        EndEpisode();
    }

    private void SomethingClose(string tag)
    {
        if (tag.Equals("Asteroids"))
        {
            //AddReward(-0.5f);
        }
        else if (tag.Equals("AIBounds")) 
        {
            PlayerLeavingBounds();
        }
    }

    private void SomethingAvoided(string tag)
    {
        if (tag.Equals("Asteroids"))
        {
            //AddReward(1.0f);
        }
        else if (tag.Equals("AIBounds"))
        {
            PlayerInBounds();
        }
    }

    void PlayerLeavingBounds()
    {
        Debug.Log("Player trying to leave bounds!");
        AddReward(-0.2f);
    }


    void PlayerInBounds()
    {
        Debug.Log("Player is back in bounds!");
        AddReward(0.1f);
    }

    void PlayerOutOfBounds()
    {
        Debug.Log("Player escaped! Resetting.");
        AddReward(-0.3f);
        controller.Reset();
        AsteraX._LevelReset(true, true);
        EndEpisode();
    }
    #endregion
}


