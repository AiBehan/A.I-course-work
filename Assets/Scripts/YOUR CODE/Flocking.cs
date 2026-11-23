using UnityEngine;

// Keeps the squad spaced out while moving together as one coordinated group.
public class Flocking : MonoBehaviour
{
    private float neighborRadius = 6.0f;    // Radar range to detect nearby teammates for Alignment.
    private float separationRadius = 4.0f;  // Minimum personal-space gap soldiers keep between each other.
    private float maxGroupRadius = 5.5f;    // Outer leash distance before Cohesion pulls stragglers back.
    private float separationWeight = 2.0f;  // Strength of the push keeping soldiers apart inside separationRadius.
    private float alignmentWeight = 0.5f;   // Strength of matching nearby teammates' walking direction and speed.
    private float cohesionWeight = 0.8f;    // Strength of the pull bringing straying soldiers back toward the group.

    public Vector3 Separation { get; private set; }
    public Vector3 SquadCenter { get; private set; }
    public Vector3 TotalForce => Separation + alignment + cohesion;

    private Vector3 alignment;
    private Vector3 cohesion;

    // Calculates separation, alignment, cohesion, and the average position of all living allies.
    public void CalculateFlocking(SteeringAgent self)
    {
        if (GameData.Instance == null)
        {
            Separation = alignment = cohesion = Vector3.zero;
            SquadCenter = transform.position;
            return;
        }

        Vector3 sep = Vector3.zero;
        Vector3 avgVel = Vector3.zero;
        Vector3 centerSum = Vector3.zero;
        int neighborCount = 0;
        int aliveCount = 0;

        foreach (var ally in GameData.Instance.allies)
        {
            if (ally.Health > 0f)
            {
                centerSum += ally.transform.position;
                aliveCount++;

                if (ally != self)
                {
                    Vector3 diff = transform.position - ally.transform.position;
                    float dist = diff.magnitude;

                    // Pushes away from teammates that enter the personal-space bubble.
                    if (dist > 0f && dist < separationRadius)
                    {
                        sep += (diff.normalized / dist) * separationWeight;
                    }

                    // Collects velocities from nearby teammates for alignment.
                    if (dist > 0f && dist < neighborRadius)
                    {
                        avgVel += ally.CurrentVelocity;
                        neighborCount++;
                    }
                }
            }
        }

        Separation = sep;

        // Matches the average walking direction of nearby teammates.
        if (neighborCount > 0)
        {
            avgVel /= neighborCount;
            alignment = (avgVel.sqrMagnitude > 0.01f) ? avgVel.normalized * alignmentWeight : Vector3.zero;
        }
        else
        {
            alignment = Vector3.zero;
        }

        // Pulls the soldier back toward the squad center if it drifts too far away.
        if (aliveCount > 0)
        {
            SquadCenter = centerSum / aliveCount;
            Vector3 toCenter = SquadCenter - transform.position;
            cohesion = (toCenter.magnitude > maxGroupRadius) ? toCenter.normalized * cohesionWeight : Vector3.zero;
        }
        else
        {
            SquadCenter = transform.position;
            cohesion = Vector3.zero;
        }
    }
}
