using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AI_Deployment_Controller : MonoBehaviour
{
    private Deployment_Manager deploymentManager;
    private Battle_Board_Behavior board;


    public void Begin_AI_Deployment(Deployment_Manager manager)
    {
        deploymentManager = manager;
        board = FindAnyObjectByType<Battle_Board_Behavior>();

        StartCoroutine(Deploy_Army_Routine());
    }

    private IEnumerator Deploy_Army_Routine()
    {
        Debug.Log("[AI] Thinking about deployment...");
        // Wait a moment so the player sees the turn transition
        yield return new WaitForSeconds(1.5f);

        Vector2Int spawnPos = new Vector2Int(Random.Range(6, 8), Random.Range(0, 8));
        Debug.Log($"[AI] Placing Spawn Point at {spawnPos}...");
        deploymentManager.Try_Place_At(spawnPos);

        yield return new WaitForSeconds(1.0f);

        Debug.Log("[AI] Placing Units...");
        List<Model_Type> roster = deploymentManager.Get_Roster_For_Team(2);
        List<Vector2Int> availableTiles = deploymentManager.Build_Placement_Tiles(2);

        if (roster == null || roster.Count == 0)
        {
            Debug.LogWarning("[AI] AI Roster is empty. Skipping placement.");
            deploymentManager.Advance_Phase();
            yield break;
        }

        // Sort so we place Husks first, and the Deathhead last
        roster.Sort((a, b) => {
            if (a == Model_Type.Chaff && b != Model_Type.Chaff) return -1;
            if (b == Model_Type.Chaff && a != Model_Type.Chaff) return 1;
            if (a == Model_Type.DeathHead) return 1;
            if (b == Model_Type.DeathHead) return -1;
            return 0;
        });

        foreach (var type in roster)
        {
            if (availableTiles.Count == 0) break;

            Vector2Int bestTile = Find_Best_Tile_For_Unit(type, availableTiles, spawnPos);
            Debug.Log($"[AI] Placing {type} at {bestTile}");

            deploymentManager.AI_Place_Unit_At(type, bestTile);
            availableTiles.Remove(bestTile);

            yield return new WaitForSeconds(0.5f);
        }

        // Finish deployment and start the game!
        yield return new WaitForSeconds(1.0f);
        Debug.Log("[AI] Deployment finished. Starting Gameplay.");
        deploymentManager.Advance_Phase();
    }

    private Vector2Int Find_Best_Tile_For_Unit(Model_Type type, List<Vector2Int> availableTiles, Vector2Int spawnPos)
    {
        Vector2Int bestTile = availableTiles[0];
        float bestScore = float.MinValue;

        foreach (var tile in availableTiles)
        {
            float score = 0;

            // Distance from spawn
            int distFromSpawn = Mathf.Abs(tile.x - spawnPos.x) + Mathf.Abs(tile.y - spawnPos.y);

            // Higher X is safer (Player 1 is on the left, X=0)
            int safetyValue = tile.x;

            if (type == Model_Type.Chaff)
            {
                // Husks want to be in front (lower X) to act as blockers
                score = -safetyValue * 10;
                score -= distFromSpawn * 2;
            }
            else if (type == Model_Type.DeathHead)
            {
                // Deathhead wants to be safe, far back (higher X)
                score = safetyValue * 20;
                score -= distFromSpawn * 5;

                // Bonus for corners (y=0 or y=7)
                if (tile.y == 0 || tile.y == 7) score += 10;
            }
            else
            {
                // Specialists want to be in the back (higher X)
                score = safetyValue * 10;
                score -= distFromSpawn * 2;

                // Bonus for cover
                if (board.Get_Tile_Type_At(tile.x, tile.y) == Board_Modifiers.Cover) score += 30;
            }

            if (score > bestScore)
            {
                bestScore = score;
                bestTile = tile;
            }
        }

        return bestTile;
    }
}