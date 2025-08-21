using UnityEngine;

public class GroundPenaltyTrigger : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.CompareTag("Ball"))
        {
            BallAgent agent = collision.collider.GetComponent<BallAgent>();
            if (agent != null)
            {
                agent.OnGroundCollision();
            }
        }
    }
}
