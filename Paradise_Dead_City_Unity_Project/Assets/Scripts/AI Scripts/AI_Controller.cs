using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum AI_Difficulty { Easy, Normal, Hard }

public class AI_Controller : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Match_Flow_Manager MatchFlow;
    [SerializeField] private Battle_Board_Behavior Board;
    [SerializeField] private Movement_Execution_Engine MovementEngine;
    [SerializeField] private Combat_Manager CombatManager;
    [SerializeField] private Board_Highlight_Renderer Highlighter; // Added Highlighter

    [Header("Settings")]
    public AI_Difficulty Current_Difficulty = AI_Difficulty.Normal;

    private void Start()
    {
        MatchFlow.OnTurnStarted += Handle_Turn_Started;
    }

    private void OnDestroy()
    {
        MatchFlow.OnTurnStarted -= Handle_Turn_Started;
    }

    private void Handle_Turn_Started(Model_Standard_Behavior activeModel)
    {
        if (activeModel.Team == 2)
        {
            StartCoroutine(Execute_AI_Turn(activeModel));
        }
    }

    private IEnumerator Execute_AI_Turn(Model_Standard_Behavior aiUnit)
    {
        Debug.Log($"[AI] {aiUnit.Stats.Model_Name} is thinking...");
        yield return new WaitForSeconds(0.5f);

        // 1. Try to use an Ability
        if (aiUnit.Ability != null)
        {
            bool abilityUsed = aiUnit.Ability.AI_Try_Activate(aiUnit, Board);
            if (abilityUsed)
            {
                Debug.Log($"[AI] Used ability: {aiUnit.Ability.Ability_Name}");
                yield return new WaitForSeconds(1.5f); // Wait for visuals/effects

                // If the ability ended their turn (like Souljack), stop here
                if (aiUnit.Has_Ended_Turn)
                {
                    MatchFlow.End_Turn();
                    yield break;
                }
            }
        }

        // 2. Find target and move/attack
        Model_Standard_Behavior target = Find_Best_Target(aiUnit);

        if (target != null)
        {
            Debug.Log($"[AI] Found target: {target.Stats.Model_Name}");
            int dist = Mathf.Abs(aiUnit.Current_X - target.Current_X) + Mathf.Abs(aiUnit.Current_Y - target.Current_Y);

            if (dist <= aiUnit.Stats.Attack_Range)
            {
                Debug.Log($"[AI] Target in range, attacking!");
                CombatManager.AI_Attempt_Attack(aiUnit, target);
                yield return new WaitForSeconds(1.5f);
            }
            else
            {
                Debug.Log($"[AI] Target out of range, moving closer.");

                if (dist > aiUnit.Movement_Remaining_This_Turn && !aiUnit.Is_Sprinting_This_Turn)
                {
                    MovementEngine.Begin_Sprint(aiUnit);
                    Debug.Log($"[AI] Sprinting to close the distance!");
                    yield return new WaitForSeconds(0.5f);
                }

                if (Highlighter != null) Highlighter.Display_Movement_Range(aiUnit);
                yield return new WaitForSeconds(1.0f);

                yield return StartCoroutine(Move_Towards_Target(aiUnit, target));

                if (Highlighter != null) Highlighter.Clear_Movement_Range_Highlights();

                int newDist = Mathf.Abs(aiUnit.Current_X - target.Current_X) + Mathf.Abs(aiUnit.Current_Y - target.Current_Y);
                if (newDist <= aiUnit.Stats.Attack_Range)
                {
                    Debug.Log($"[AI] Target now in range after moving, attacking!");
                    CombatManager.AI_Attempt_Attack(aiUnit, target);
                    yield return new WaitForSeconds(1.5f);
                }
            }
        }
        else
        {
            Debug.Log("[AI] No targets found.");
        }

        yield return new WaitForSeconds(0.5f);
        Debug.Log("[AI] Ending turn.");
        MatchFlow.End_Turn();
    }

    private Model_Standard_Behavior Find_Best_Target(Model_Standard_Behavior aiUnit)
    {
        Model_Standard_Behavior bestTarget = null;
        float bestScore = float.MinValue;

        for (int x = 0; x < Board.Get_Tile_Count_X(); x++)
        {
            for (int y = 0; y < Board.Get_Tile_Count_Y(); y++)
            {
                var potentialTarget = Board.Get_Model_At(x, y);
                if (potentialTarget != null && potentialTarget.Team == 1)
                {
                    float score = Calculate_Target_Score(aiUnit, potentialTarget);
                    if (Current_Difficulty == AI_Difficulty.Easy) score += Random.Range(-50f, 50f);
                    if (Current_Difficulty == AI_Difficulty.Hard) score += 50f;

                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestTarget = potentialTarget;
                    }
                }
            }
        }
        return bestTarget;
    }

    private float Calculate_Target_Score(Model_Standard_Behavior aiUnit, Model_Standard_Behavior target)
    {
        float score = 100f;
        int distance = Mathf.Abs(aiUnit.Current_X - target.Current_X) + Mathf.Abs(aiUnit.Current_Y - target.Current_Y);
        score -= distance * 5f;

        if (Current_Difficulty != AI_Difficulty.Easy)
        {
            float healthPercent = (float)target.Current_Health / target.Stats.Health;
            score += (1f - healthPercent) * 100f;
        }

        if (Board.Is_Tile_Elevated(aiUnit.Current_X, aiUnit.Current_Y) && !Board.Is_Tile_Elevated(target.Current_X, target.Current_Y)) score += 30f;
        if (Has_Cover_Between(aiUnit, target)) score -= 40f;

        return score;
    }

    private IEnumerator Move_Towards_Target(Model_Standard_Behavior aiUnit, Model_Standard_Behavior target)
    {
        var pathfinder = FindAnyObjectByType<Board_Pathfinder>();
        Vector2Int start = new Vector2Int(aiUnit.Current_X, aiUnit.Current_Y);
        Vector2Int targetPos = new Vector2Int(target.Current_X, target.Current_Y);

        // Find the closest empty tile next to the target
        Vector2Int destinationPos = pathfinder.Get_Closest_Adjacent_Tile(start, targetPos, aiUnit.Team);

        // --- FIX: Get the full path ignoring movement limit (99) ---
        var fullPath = pathfinder.Find_Shortest_Path(start, destinationPos, 99, aiUnit.Team, false);

        if (fullPath != null && fullPath.Count > 1)
        {
            // Truncate the path based on how far the AI can actually move
            int maxSteps = Mathf.Min(aiUnit.Movement_Remaining_This_Turn, fullPath.Count - 1);
            Vector2Int destination = fullPath[maxSteps];

            // Create the sub-path
            List<Vector2Int> movementPath = fullPath.GetRange(0, maxSteps + 1);

            Debug.Log($"[AI DEBUG] Attempting to move from {start} to {destination} (Target is at {targetPos}). Steps: {maxSteps}.");

            bool success = MovementEngine.Try_Move_Model(aiUnit, destination.x, destination.y, movementPath, true);

            Debug.Log($"[AI DEBUG] Move result: {success}");
            yield return new WaitForSeconds(1.0f);
        }
        else
        {
            Debug.Log($"[AI DEBUG] Path to adjacent tile {destinationPos} failed. Start: {start}. Path is null or too short.");
        }
    }

    private bool Has_Cover_Between(Model_Standard_Behavior Attacker, Model_Standard_Behavior Defender)
    {
        Vector2Int From = new Vector2Int(Attacker.Current_X, Attacker.Current_Y);
        Vector2Int To = new Vector2Int(Defender.Current_X, Defender.Current_Y);

        if (From.x == To.x)
        {
            int step = To.y > From.y ? 1 : -1;
            for (int y = From.y + step; y != To.y; y += step)
                if (Board.Get_Tile_Type_At(From.x, y) == Board_Modifiers.Cover) return true;
        }
        else if (From.y == To.y)
        {
            int step = To.x > From.x ? 1 : -1;
            for (int x = From.x + step; x != To.x; x += step)
                if (Board.Get_Tile_Type_At(x, From.y) == Board_Modifiers.Cover) return true;
        }
        return false;
    }
}