using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Policies;
using UnityStandardAssets.CrossPlatformInput;
public class MLAvoidAsteroids : Agent
{
    [SerializeField]
    PlayerController controller;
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

    #region -------------------Initialization---------------------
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
            statsRecorder = Academy.Instance.StatsRecorder;
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        parentTrigger.inRangeOnce += ParentEntered;
        //objectInRange.inRangeOnce += SomethingClose;
        //objectInRange.outOfRange += SomethingAvoided;
    }
    protected override void OnDisable()
    {
        base.OnDisable();
        parentTrigger.inRangeOnce -= ParentEntered;
        //objectInRange.inRangeOnce -= SomethingClose;
        //objectInRange.outOfRange -= SomethingAvoided;
    }

    #endregion

    #region ------------------------Other------------------------- 
    private void ParentEntered(Collider collision)
    {
        if (collision.tag.Equals("Asteroid") && enabled)
        {
            LostLevel();
        }
    }
    #endregion

    #region ------------------Default Behaviour-------------------
    public override void OnEpisodeBegin()
    {
#if TESTING_AI
        Debug.Log("Episode Began..");
        controller.Reset(); 
#endif
        surviveCooldownTimestamp = Time.time + surviveCooldown;
        winCooldownTimestamp = Time.time + winCooldown;
        //fireCooldownTimestamp = Time.time + fireCooldown;
    }

    /// <summary>
    /// Used to give information to agent.
    /// </summary>
    /// <param name="sensor"></param>
    public override void CollectObservations(VectorSensor sensor)
    {
        
        sensor.AddObservation(transform.position);

    }

    /// <summary>
    /// Uses values from agent to move player.
    /// </summary>
    /// <param name="actions"></param>
    public override void OnActionReceived(ActionBuffers actions)
    {
        if (AsteraX.AIMODE)
        {
            // Something to check if player moves out of bounds
            //if (Vector3.Distance(transform.position, Vector3.zero) >= 30) 
            //{
            //    PlayerOutOfBounds();
            //    return;
            //}

            float moveX = Mathf.Round(actions.ContinuousActions[0]);
            float moveY = Mathf.Round(actions.ContinuousActions[1]);

            controller.SimpleMove(new Vector2(moveX, moveY), controller.speed);

            // Gives points for surviving
            if (Time.time >= surviveCooldownTimestamp && AsteraX.GetLevel() > 0)
            {
                AddReward(0.1f);
                surviveCooldownTimestamp = Time.time + surviveCooldown;
            }

            // Countdown for winning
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
    /// <summary>
    /// Used to teach AI if using imitation learning.
    /// Opted out of using.
    /// </summary>
    /// <param name="actionsOut"></param>
    public override void Heuristic(in ActionBuffers actionsOut)
    {

        ActionSegment<int> discreteActions = actionsOut.DiscreteActions;
        ActionSegment<float> continuousActions = actionsOut.ContinuousActions;
        Vector2 axis = new Vector2(CrossPlatformInputManager.GetAxis("Horizontal"), CrossPlatformInputManager.GetAxis("Vertical"));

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

    #endregion

    #region -----------------------Rewards------------------------

    public void WonLevel() 
    {

#if TESTING_AI
        Debug.Log("Won Level.");
        objectivesCompleted++;
        statsRecorder.Add("DodgeAsteroids/Objectives Completed", objectivesCompleted);
        AsteraX._LevelReset(false);
#endif
        AddReward(+1.0f);
        EndEpisode(); 
    }
    void LostLevel()
    {

#if TESTING_AI
        Debug.Log("Lost Level"); 
        objectivesFailed++;
        statsRecorder.Add("DodgeAsteroids/Objectives Failed", objectivesFailed);
        AsteraX._LevelReset(true, true);
#endif
        AddReward(-0.5f);
        EndEpisode();
    }

    // Functions below are ideas to encourage AI to stay around the center.
    // Decided against using them.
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


