using UnityEngine;

public class GunAttack : MonoBehaviour //handles rifle attacks and line of sight checks through walls
{
    private float Range => Attack.AllyGunData.range;//gets the maximum shooting range of the ally gun

    public bool TryAttack(SteeringAgent agent, SteeringAgent targetEnemy, bool hasClearSight)//fires the gun if in range and nothing blocks the shot
    {
        if (agent == null || targetEnemy == null || !hasClearSight)//stops if the soldier or enemy is missing or a wall is in the way
        {
            return false;
        }

        float distance = Vector3.Distance(transform.position, targetEnemy.transform.position);//measures distance to the target enemy
        if (distance <= Range && agent.CanAttack(Attack.AttackType.AllyGun))//checks if enemy is in gun range and weapon cooldown is ready
        {
            return agent.AttackWith(Attack.AttackType.AllyGun);//fires the gun and returns true
        }

        return false;//returns false if out of range or still on cooldown
    }

    public static bool HasLineOfSight(Vector3 startPos, Vector3 endPos)//checks if any solid wall sits along a straight line between two points
    {
        Map grid = GameData.Instance != null ? GameData.Instance.Map : null;//gets the map grid if game data exists
        if (grid == null)//assumes clear sight if the map is missing
        {
            return true;
        }

        float distance = Vector3.Distance(startPos, endPos);//measures total distance between start and end points
        int steps = Mathf.CeilToInt(distance * 4f);//splits the line into 4 sample checks per tile

        for (int i = 1; i < steps; i++)//steps along the straight line from start to end
        {
            float t = (float)i / steps;//calculates how far along the line this sample point sits
            Vector3 samplePoint = Vector3.Lerp(startPos, endPos, t);//finds the exact world position of the sample point
            if (!grid.IsNavigatable((int)samplePoint.x, (int)samplePoint.y))//returns false immediately if that tile is a solid wall
            {
                return false;
            }
        }
        return true;//returns true if every point along the line is clear
    }
}
