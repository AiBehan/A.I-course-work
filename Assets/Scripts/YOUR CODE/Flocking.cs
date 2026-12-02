using UnityEngine;

public class Flocking : MonoBehaviour //keeps allies spaced out while moving together as a squad
{
    private float neighborRadius = 6.0f;//range to check nearby teammates for alignment
    private float separationRadius = 4.0f;//minimum personal space allies keep from each other
    private float maxGroupRadius = 5.5f;//distance before cohesion pulls straying allies back
    private float separationWeight = 2.0f;//strength of the push keeping allies apart
    private float alignmentWeight = 0.5f;//strength of matching nearby teammates direction
    private float cohesionWeight = 0.8f;//strength of the pull back toward the squad center

    public Vector3 Separation { get; private set; }//stores the push force away from close teammates
    public Vector3 SquadCenter { get; private set; }//stores the average position of all living allies
    public Vector3 TotalForce => Separation + alignment + cohesion;//combines all three flocking forces together

    private Vector3 alignment;//stores the force matching teammates movement direction
    private Vector3 cohesion;//stores the force pulling the ally back toward the group

    public void CalculateFlocking(SteeringAgent self)//calculates separation, alignment, cohesion, and squad center
    {
        if (GameData.Instance == null)//stops and resets forces if game data is missing
        {
            Separation = alignment = cohesion = Vector3.zero;
            SquadCenter = transform.position;
            return;
        }

        Vector3 sep = Vector3.zero;//tracks total separation push from close teammates
        Vector3 avgVel = Vector3.zero;//tracks combined velocity of nearby teammates
        Vector3 centerSum = Vector3.zero;//tracks combined positions of all living allies
        int neighborCount = 0;//counts teammates inside neighborRadius
        int aliveCount = 0;//counts how many allies are still alive

        foreach (var ally in GameData.Instance.allies)//loops through every ally in the squad
        {
            if (ally.Health > 0f)//only includes allies that are still alive
            {
                centerSum += ally.transform.position;//adds this ally position to calculate the squad center
                aliveCount++;//adds 1 to the living ally count

                if (ally != self)//skips comparing this soldier to itself
                {
                    Vector3 diff = transform.position - ally.transform.position;//gets vector pointing away from the teammate
                    float dist = diff.magnitude;//gets distance to that teammate

                    if (dist > 0f && dist < separationRadius)//pushes away if teammate is inside personal space
                    {
                        sep += (diff.normalized / dist) * separationWeight;
                    }

                    if (dist > 0f && dist < neighborRadius)//adds teammate velocity if inside alignment range
                    {
                        avgVel += ally.CurrentVelocity;
                        neighborCount++;
                    }
                }
            }
        }

        Separation = sep;//saves the final separation force

        if (neighborCount > 0)//averages nearby teammates velocities to align movement
        {
            avgVel /= neighborCount;
            alignment = (avgVel.sqrMagnitude > 0.01f) ? avgVel.normalized * alignmentWeight : Vector3.zero;
        }
        else//sets alignment to zero if no teammates are nearby
        {
            alignment = Vector3.zero;
        }

        if (aliveCount > 0)//finds the squad center and pulls the ally back if it drifts too far
        {
            SquadCenter = centerSum / aliveCount;
            Vector3 toCenter = SquadCenter - transform.position;
            cohesion = (toCenter.magnitude > maxGroupRadius) ? toCenter.normalized * cohesionWeight : Vector3.zero;
        }
        else//resets squad center and cohesion if no allies are alive
        {
            SquadCenter = transform.position;
            cohesion = Vector3.zero;
        }
    }
}
