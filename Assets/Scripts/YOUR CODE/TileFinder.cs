using UnityEngine;

// Finds the best tiles on the map grid for soldiers to stand on.
public class TileFinder : MonoBehaviour
{
    // Checks if two or more living enemies are standing close enough to be hit by one explosion.
    public bool IsEnemyClustered(SteeringAgent targetEnemy)
    {
        int count = 0;
        foreach (var enemy in GameData.Instance.enemies)
        {
            if (enemy.Health > 0f && Vector3.Distance(targetEnemy.transform.position, enemy.transform.position) <= Attack.ExplosionData.radius)
            {
                count++;
            }
        }
        return count >= 2;
    }

    // Finds a safe tile behind a wall at grenade-throwing distance on either the left or right flank.
    public int FindOppositeWallGrenadeTile(Map grid, Vector3 squadOrigin, Vector3 enemyPos, int flankSign)
    {
        float grenadeRange = Attack.AllyGrenadeData.range;
        int searchRadius = Mathf.CeilToInt(grenadeRange + 2f);
        int enemyX = (int)enemyPos.x;
        int enemyY = (int)enemyPos.y;

        // Calculates the left or right direction perpendicular to the enemy.
        Vector3 toEnemy = (enemyPos - squadOrigin).normalized;
        if (toEnemy.sqrMagnitude < 0.001f) toEnemy = Vector3.up;
        Vector3 sideAxis = new Vector3(-toEnemy.y, toEnemy.x, 0f) * flankSign;

        int bestTile = -1;
        float bestScore = float.MaxValue;

        // Loops through nearby grid tiles around the enemy to find a valid cover spot.
        for (int dx = -searchRadius; dx <= searchRadius; dx++)
        {
            for (int dy = -searchRadius; dy <= searchRadius; dy++)
            {
                int checkX = enemyX + dx;
                int checkY = enemyY + dy;

                // Skips tiles that soldiers cannot walk on.
                if (!grid.IsNavigatable(checkX, checkY))
                {
                    continue;
                }

                Vector3 tileCenter = new Vector3(checkX + 0.5f, checkY + 0.5f, 0f);
                float distToEnemy = Vector3.Distance(tileCenter, enemyPos);

                // Keeps only tiles around 10 units away that have a wall blocking the enemy's view.
                if (Mathf.Abs(distToEnemy - grenadeRange) > 1.0f || GunAttack.HasLineOfSight(tileCenter, enemyPos))
                {
                    continue;
                }

                // Makes sure the tile sits on this soldier's assigned left or right flank.
                Vector3 fromEnemyToTile = (tileCenter - enemyPos).normalized;
                float sideAlignment = Vector3.Dot(fromEnemyToTile, sideAxis);
                if (sideAlignment <= 0.25f)
                {
                    continue;
                }

                // Picks the closest tile that aligns well with the chosen flank.
                float score = Vector3.Distance(transform.position, tileCenter) - (sideAlignment * 4.0f);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestTile = grid.MapIndex(checkX, checkY);
                }
            }
        }

        return bestTile;
    }

    // Searches outward ring by ring to find the closest walkable tile near an unwalkable target.
    public int GetNearestWalkableTile(Map grid, int centerX, int centerY)
    {
        for (int radius = 0; radius <= 15; radius++)
        {
            int bestTile = -1;
            float bestDistSq = float.MaxValue;

            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    int checkX = centerX + dx;
                    int checkY = centerY + dy;
                    if (grid.IsNavigatable(checkX, checkY))
                    {
                        float distSq = dx * dx + dy * dy;
                        if (distSq < bestDistSq)
                        {
                            bestDistSq = distSq;
                            bestTile = grid.MapIndex(checkX, checkY);
                        }
                    }
                }
            }

            if (bestTile != -1)
            {
                return bestTile;
            }
        }
        return -1;
    }
}
