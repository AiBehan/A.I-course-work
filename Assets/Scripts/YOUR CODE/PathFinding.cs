using System.Collections.Generic;
using UnityEngine;

public class PathFinding : MonoBehaviour
{
    public Map Grid;

    public List<int> FindPath(int startNode, int endNode)
    {
        if (Grid == null && GameData.Instance != null)
        {
            Grid = GameData.Instance.Map;
        }

        if (Grid == null || startNode < 0 || startNode >= Map.MapSize || endNode < 0 || endNode >= Map.MapSize)
        {
            return new List<int>();
        }

        float[] gCost = new float[Map.MapSize];
        float[] fCost = new float[Map.MapSize];
        int[] parent = new int[Map.MapSize];
        bool[] closed = new bool[Map.MapSize];

        for (int i = 0; i < Map.MapSize; i++)
        {
            gCost[i] = float.MaxValue;
            fCost[i] = float.MaxValue;
            parent[i] = -1;
        }

        int endX = Grid.MapIndexToX(endNode);
        int endY = Grid.MapIndexToY(endNode);

        gCost[startNode] = 0f;
        fCost[startNode] = GetHeuristic(Grid.MapIndexToX(startNode), Grid.MapIndexToY(startNode), endX, endY);

        List<int> openList = new List<int> { startNode };

        int[] dx = { 1, -1, 0, 0 };
        int[] dy = { 0, 0, 1, -1 };

        while (openList.Count > 0)
        {
            // Pick the open tile with the lowest total estimated cost (fCost)
            int bestIndex = 0;
            for (int i = 1; i < openList.Count; i++)
            {
                if (fCost[openList[i]] < fCost[openList[bestIndex]])
                {
                    bestIndex = i;
                }
            }

            int currentNode = openList[bestIndex];
            openList.RemoveAt(bestIndex);

            if (currentNode == endNode)
            {
                return GetFoundPath(endNode, parent);
            }

            closed[currentNode] = true;

            int x = Grid.MapIndexToX(currentNode);
            int y = Grid.MapIndexToY(currentNode);

            for (int i = 0; i < 4; i++)
            {
                int nx = x + dx[i];
                int ny = y + dy[i];

                if (!Grid.IsNavigatable(nx, ny))
                {
                    continue;
                }

                int neighbour = Grid.MapIndex(nx, ny);
                if (closed[neighbour])
                {
                    continue;
                }

                float tentativeG = gCost[currentNode] + GetTerrainCost(nx, ny);
                if (tentativeG < gCost[neighbour])
                {
                    parent[neighbour] = currentNode;
                    gCost[neighbour] = tentativeG;
                    fCost[neighbour] = tentativeG + GetHeuristic(nx, ny, endX, endY);

                    if (!openList.Contains(neighbour))
                    {
                        openList.Add(neighbour);
                    }
                }
            }
        }

        return new List<int>();
    }

    // Exact travel-time cost based on SteeringAgent speed multipliers
    private float GetTerrainCost(int x, int y)
    {
        Map.Terrain terrain = Grid.GetTerrainAt(x, y);
        switch (terrain)
        {
            case Map.Terrain.Water:
                return 4.0f; // 0.25x speed -> 4x travel time
            case Map.Terrain.Mud:
                return 2.0f; // 0.5x speed -> 2x travel time
            default:
                return 1.0f; // Grass (1.0x speed -> 1x travel time)
        }
    }

    // Manhattan distance heuristic scaled by minimum terrain cost (1.0f) so A* stays optimal
    private float GetHeuristic(int x1, int y1, int x2, int y2)
    {
        return (Mathf.Abs(x1 - x2) + Mathf.Abs(y1 - y2)) * 1.0f;
    }

    private List<int> GetFoundPath(int endNode, int[] parent)
    {
        List<int> path = new List<int>();
        int current = endNode;

        while (current != -1)
        {
            path.Add(current);
            current = parent[current];
        }

        path.Reverse();
        return path;
    }
}
