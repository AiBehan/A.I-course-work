using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Steers the soldier along paths while avoiding walls and stopping in weapon range.
public class Movement : SteeringBehaviour
{
    private float weaponRange = Attack.AllyGunData.range - 1.5f;   // Stops slightly inside maximum gun range.
    private float slowingRadius = Attack.AllyGunData.range + 1.5f; // Begins slowing down before reaching weapon range.
    private int formationSpacing = 2;                              // Spaces formation target tiles two units apart.

    private PathFinding pathFinding;
    private Flocking flocking;
    private TileFinder tileFinder;
    private List<int> currentPath = new List<int>();

    // Grabs pathfinding and attaches the flocking and tile-finding helpers.
    private void Awake()
    {
        pathFinding = GetComponent<PathFinding>();
        flocking = gameObject.AddComponent<Flocking>();
        tileFinder = gameObject.AddComponent<TileFinder>();
    }

    // Calculates the steering force needed to move, flank, or hold position each frame.
    public override Vector3 UpdateBehaviour(SteeringAgent steeringAgent)
    {
        Map grid = GameData.Instance != null ? GameData.Instance.Map : null;
        if (grid == null || pathFinding == null)
        {
            return Vector3.zero;
        }

        flocking.CalculateFlocking(steeringAgent);
        Vector3 wallAvoidance = GetWallRepulsion(grid);

        SteeringAgent squadTarget = SteeringAgent.GetNearestAgent(flocking.SquadCenter, GameData.Instance.enemies);
        if (squadTarget == null)
        {
            currentPath.Clear();
            return (flocking.Separation + wallAvoidance) - steeringAgent.CurrentVelocity;
        }

        Vector3 enemyPos = squadTarget.transform.position;
        float distanceToEnemy = Vector3.Distance(transform.position, enemyPos);
        bool canSeeEnemy = GunAttack.HasLineOfSight(transform.position, enemyPos);

        List<SteeringAgent> aliveAllies = GameData.Instance.allies.Where(a => a.Health > 0f).ToList();
        int allyIndex = Mathf.Max(0, aliveAllies.IndexOf(steeringAgent));

        // Splits the squad onto opposite sides of a wall when grenades and clustered enemies are present.
        if (GameData.Instance.AllyGrenadesAvailable > 0 && tileFinder.IsEnemyClustered(squadTarget))
        {
            int flankSign = (allyIndex % 2 == 0) ? 1 : -1;
            int pincerTile = tileFinder.FindOppositeWallGrenadeTile(grid, flocking.SquadCenter, enemyPos, flankSign);

            if (pincerTile != -1)
            {
                Vector3 pincerPos = new Vector3(grid.MapIndexToX(pincerTile) + 0.5f, grid.MapIndexToY(pincerTile) + 0.5f, 0.0f);
                if (Vector3.Distance(transform.position, pincerPos) <= 0.8f)
                {
                    currentPath.Clear();
                    return (flocking.Separation + wallAvoidance) - steeringAgent.CurrentVelocity;
                }

                return SteerAlongPath(grid, pincerTile, flocking.Separation, wallAvoidance, 1.0f, steeringAgent);
            }
        }

        // Stops moving once inside gun range with a clear line of sight.
        if (canSeeEnemy && distanceToEnemy <= weaponRange)
        {
            currentPath.Clear();
            return (flocking.Separation + wallAvoidance) - steeringAgent.CurrentVelocity;
        }

        float speedScale = (canSeeEnemy && distanceToEnemy < slowingRadius)
            ? Mathf.Clamp01((distanceToEnemy - weaponRange) / (slowingRadius - weaponRange))
            : 1.0f;

        // Assigns each soldier a spread-out target tile around the shared enemy.
        int targetX = (int)enemyPos.x + (((allyIndex % 4) - 2) * formationSpacing);
        int targetY = (int)enemyPos.y + (((allyIndex / 4) - 2) * formationSpacing);

        if (!grid.IsNavigatable(targetX, targetY))
        {
            int fallbackTile = tileFinder.GetNearestWalkableTile(grid, (int)enemyPos.x, (int)enemyPos.y);
            if (fallbackTile == -1)
            {
                return (flocking.TotalForce + wallAvoidance) - steeringAgent.CurrentVelocity;
            }
            targetX = grid.MapIndexToX(fallbackTile);
            targetY = grid.MapIndexToY(fallbackTile);
        }

        return SteerAlongPath(grid, grid.MapIndex(targetX, targetY), flocking.TotalForce, wallAvoidance, speedScale, steeringAgent);
    }

    // Moves the soldier toward the next tile on its A* path while blending flocking and wall avoidance.
    private Vector3 SteerAlongPath(Map grid, int endNode, Vector3 groupForce, Vector3 wallAvoidance, float speedScale, SteeringAgent steeringAgent)
    {
        int startNode = grid.MapIndex((int)transform.position.x, (int)transform.position.y);
        currentPath = pathFinding.FindPath(startNode, endNode);
        if (currentPath.Count < 2)
        {
            return (groupForce + wallAvoidance) - steeringAgent.CurrentVelocity;
        }

        int nextTile = currentPath.Skip(1).First();
        Vector3 targetPos = new Vector3(grid.MapIndexToX(nextTile) + 0.5f, grid.MapIndexToY(nextTile) + 0.5f, 0.0f);

        // Lets A* pathfinding dominate when navigating around walls so teammates do not push each other into dead-end pockets.
        float groupScale = (currentPath.Count > 2) ? 0.35f : 1.0f;
        Vector3 moveDir = Vector3.Normalize(targetPos - transform.position) + (groupForce * groupScale) + wallAvoidance;

        desiredVelocity = moveDir.normalized * (SteeringAgent.MaxCurrentSpeed * speedScale);
        steeringVelocity = desiredVelocity - steeringAgent.CurrentVelocity;
        return steeringVelocity;
    }

    // Pushes soldiers gently off tree corners and out of narrow pockets so they never snag on walls.
    private Vector3 GetWallRepulsion(Map grid)
    {
        Vector3 repulsion = Vector3.zero;
        int cx = (int)transform.position.x;
        int cy = (int)transform.position.y;

        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;

                int checkX = cx + dx;
                int checkY = cy + dy;
                if (!grid.IsNavigatable(checkX, checkY))
                {
                    Vector3 wallCenter = new Vector3(checkX + 0.5f, checkY + 0.5f, 0f);
                    Vector3 awayFromWall = transform.position - wallCenter;
                    float dist = awayFromWall.magnitude;

                    if (dist > 0.001f && dist < 1.15f)
                    {
                        repulsion += awayFromWall.normalized * ((1.15f - dist) * 2.5f);
                    }
                }
            }
        }

        return repulsion;
    }

    // Draws the soldier's planned A* path in cyan when debug mode is enabled.
    private void Update()
    {
        if (!ShowDebugLines)
        {
            return;
        }

        Map grid = GameData.Instance != null ? GameData.Instance.Map : null;
        if (grid != null && currentPath != null && currentPath.Count > 1)
        {
            for (int i = 0; i < currentPath.Count - 1; i++)
            {
                Vector3 from = new Vector3(grid.MapIndexToX(currentPath[i]) + 0.5f, grid.MapIndexToY(currentPath[i]) + 0.5f, 0.0f);
                Vector3 to = new Vector3(grid.MapIndexToX(currentPath[i + 1]) + 0.5f, grid.MapIndexToY(currentPath[i + 1]) + 0.5f, 0.0f);
                Debug.DrawLine(from, to, Color.cyan);
            }
        }
    }
}
