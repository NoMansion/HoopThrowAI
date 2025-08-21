using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;
using System.Collections;

public class BallAgent : Agent
{
    public Transform targetHoop;
    public Transform launchHoop;
    public Camera mainCamera;
    public UIManager uiManager;
    public float minLaunchForce = 8f;
    public float maxLaunchForce = 20f;

    private Rigidbody rb;
    private bool launched = false;
    private bool scored = false;
    private float launchTime;
    private Vector3 launchDirection;
    private float launchForce;
    private bool scoredThisEpisode = false;
    private int episodeCount = 0;

    // Flag to control the start of the first episode.
    private bool isReadyToBegin = false;

    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();
    }

    // Start is called once to trigger the initial delay.
    private void Start()
    {
        StartCoroutine(InitialDelay());
    }

    // This coroutine creates the 15-second pause.
    private IEnumerator InitialDelay()
    {
        Debug.Log("Starting initial 15-second countdown...");
        yield return new WaitForSeconds(15f);
        Debug.Log("Countdown finished. Starting the first episode.");
        isReadyToBegin = true;
        EndEpisode(); // Manually start the first episode after the delay.
    }


    public override void OnEpisodeBegin()
    {
        // Don't start episodes until the initial delay is over.
        if (!isReadyToBegin)
        {
            return;
        }

        episodeCount++;
        if (uiManager != null)
        {
            if (!scoredThisEpisode)
                uiManager.OnNewEpisode();
            else
                uiManager.MaintainStreak();
        }

        scoredThisEpisode = false;
        launched = false;
        scored = false;

        ResetHoops();
        ResetBall();
    }

    // --- NEW --- Helper function to get a valid hoop position using hard-coded world coordinates.
    private Vector3 GetRandomHoopPosition()
    {
        float x = Random.Range(-4f, 4f);
        float y = Random.Range(3f, 13f);
        float z = Random.Range(-4f, 4f);
        return new Vector3(x, y, z);
    }

    private void ResetHoops()
    {
        float minDistance = 8f;
        
        // Set position for the Launch Hoop
        launchHoop.position = GetRandomHoopPosition();

        // Set position for the Target Hoop
        int attempts = 0;
        bool valid = false;
        Vector3 newTargetPosition = Vector3.zero;
        while (!valid && attempts < 200)
        {
            newTargetPosition = GetRandomHoopPosition();
            if (Vector3.Distance(launchHoop.position, newTargetPosition) > minDistance)
            {
                valid = true;
            }
            attempts++;
        }

        if (!valid)
        {
            Debug.LogWarning("Could not find valid target hoop position. Using fallback.");
            newTargetPosition = launchHoop.position + new Vector3(0, 2f, 10f); 
        }
        targetHoop.position = newTargetPosition;

        launchHoop.LookAt(targetHoop);
        targetHoop.LookAt(launchHoop);
    }

    private void ResetBall()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.useGravity = false;
        transform.position = launchHoop.position;
        rb.position = transform.position;
        rb.rotation = Quaternion.identity;

        launched = false;
        scored = false;
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        sensor.AddObservation(transform.position);
        sensor.AddObservation(targetHoop.position);
        sensor.AddObservation(targetHoop.position - transform.position);
        sensor.AddObservation(rb.linearVelocity);
        Vector3 hoopRotation = targetHoop.rotation.eulerAngles / 360f;
        sensor.AddObservation(hoopRotation);
    }
    
    public override void OnActionReceived(ActionBuffers actions)
    {
        // Don't allow actions during the initial delay.
        if (!isReadyToBegin)
        {
            return;
        }

        if (!launched)
        {
            // Store the launch parameters from the agent's decision.
            launchDirection = new Vector3(
                actions.ContinuousActions[0],
                actions.ContinuousActions[1],
                actions.ContinuousActions[2]
            ).normalized;

            // --- REWARD LOGIC ---
            // Re-added the angle-based shaping reward.
            Vector3 idealDirection = (targetHoop.position - transform.position).normalized;
            float alignment = Vector3.Dot(launchDirection, idealDirection);
            AddReward(alignment);
            
            float force01 = Mathf.Clamp01(actions.ContinuousActions[3]);
            launchForce = Mathf.Lerp(minLaunchForce, maxLaunchForce, force01);
            
            launched = true; 
            launchTime = Time.time;

            StartCoroutine(LaunchWithDelay());
        }
    }

    private IEnumerator LaunchWithDelay()
    {
        yield return new WaitForSeconds(0.25f);
        
        rb.useGravity = true;
        rb.AddForce(launchDirection * launchForce, ForceMode.Impulse);

        Debug.Log($"Launched! Direction: {launchDirection}, Force: {launchForce:F2}");
    }

    public void OnScore()
    {
        Debug.Log("Scored!");

        AddReward(5f);

        scored = true;
        scoredThisEpisode = true;

        if (uiManager != null)
        {
            uiManager.OnScore();
        }

        // --- Reset for the next shot in the same episode ---
        // The new launch hoop will be where the target hoop was.
        launchHoop.position = targetHoop.position;

        float minDistance = 8f;
        
        // Set position for the new Target Hoop
        int attempts = 0;
        bool valid = false;
        Vector3 newTargetPosition = Vector3.zero;
        while (!valid && attempts < 200)
        {
            newTargetPosition = GetRandomHoopPosition();
            if (Vector3.Distance(launchHoop.position, newTargetPosition) > minDistance)
            {
                valid = true;
            }
            attempts++;
        }

        if (!valid)
        {
            Debug.LogWarning("Could not find valid target hoop position. Using fallback.");
            newTargetPosition = launchHoop.position + new Vector3(0, 2f, 10f);
        }
        targetHoop.position = newTargetPosition;

        launchHoop.LookAt(targetHoop);
        targetHoop.LookAt(launchHoop);

        ResetBall();

        // --- FIX ---
        // After scoring, immediately request a new decision from the agent.
        // This prompts it to find a new launch vector for the next shot.
        RequestDecision();
    }

    public void OnGroundCollision()
    {
        if (!scored)
        {
            Debug.Log("Ball hit the ground — penalty.");
            EndEpisode();
        }
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var act = actionsOut.ContinuousActions;
        
        Vector3 directionToHoop = (targetHoop.position - transform.position).normalized;
        act[0] = directionToHoop.x;
        act[1] = directionToHoop.y;
        act[2] = directionToHoop.z;
        act[3] = 0.5f; // Medium force
    }

    private void Update()
    {
        if (launched && !scored && Time.time - launchTime > 5f)
        {
            Debug.Log("Timeout — no score. Ending episode.");
            
            EndEpisode();
        }
    }
}
