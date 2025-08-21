using UnityEngine;

public class HoopGoalTrigger : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Ball"))
        {
            BallAgent agent = other.GetComponent<BallAgent>();
            if (agent != null)
            {
                agent.OnScore();
            }
        }
    }
}
