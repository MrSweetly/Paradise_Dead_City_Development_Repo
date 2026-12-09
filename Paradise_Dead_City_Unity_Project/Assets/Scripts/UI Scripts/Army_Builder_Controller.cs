using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class Army_Builder_Controller : MonoBehaviour
{
    public enum Opponent_Type { AI, Online }

    [Header("Data (Player 1)")]
    [SerializeField] private Faction_Data_SO Player_1_Faction;

    [Header("Data (Player 2)")]
    [SerializeField] private Faction_Data_SO Player_2_Faction;
    private Opponent_Type Current_Opponent_Type = Opponent_Type.AI;

    [Header("UI References")]
    [SerializeField] private Transform Roster_Container;
    [SerializeField] private Transform Army_Container;
    [SerializeField] private GameObject Card_Prefab;
    [SerializeField] private GameObject Empty_Slot_Prefab;
    [SerializeField] private GameObject Lord_Slot_Prefab;
    [SerializeField] private GameObject Background_Click_Area;

    [Header("Faction & Resource UI")]
    [SerializeField] private TextMeshProUGUI Faction_Name_Text;
    [SerializeField] private TextMeshProUGUI Faction_Description_Text;
    [SerializeField] private TextMeshProUGUI Resource_Text;
    [SerializeField] private TextMeshProUGUI Current_Player_Label;

    [SerializeField] private Button Faction_Icon_Button;
    [SerializeField] private Button Opponent_Icon_Button;

    // --- NEW: Glow Borders ---
    [Header("Selection Glows")]
    [SerializeField] private GameObject Player_1_Faction_Glow;
    [SerializeField] private GameObject Player_2_Faction_Glow;
    // ---------------------------

    [Header("Opponent Setup UI")]
    [SerializeField] private Button Opponent_Player_Faction_Image_Button;
    [SerializeField] private GameObject Opponent_Type_Panel;
    [SerializeField] private Button AI_Button;
    [SerializeField] private Button Online_Button;
    [SerializeField] private Button Opponent_Panel_Back_Button;
    [SerializeField] private Button Swap_Perspective_Button;

    [Header("Army Rules")]
    [SerializeField] private int Max_Points = 1200;
    [SerializeField] private int Max_Army_Slots = 10;

    [Header("Match Setup")]
    [SerializeField] private Match_Config_SO Match_Config;
    [SerializeField] private string Game_Scene_Name = "Game";

    [Header("Faction Selection Reference")]
    [SerializeField] private Faction_Selection_UI Faction_Selection_Panel;

    // Data State
    private int Active_Player_Editing = 1;
    private List<Model_Stats_SO> Player_1_Army = new List<Model_Stats_SO>();
    private List<Model_Stats_SO> Player_2_Army = new List<Model_Stats_SO>();
    private List<Model_Stats_SO> Available_Units = new List<Model_Stats_SO>();

    private void Start()
    {
        if (Background_Click_Area != null)
        {
            var btn = Background_Click_Area.GetComponent<Button>();
            if (btn != null) btn.onClick.AddListener(Deselect_All);
        }

        if (Faction_Icon_Button != null && Faction_Selection_Panel != null)
            Faction_Icon_Button.onClick.AddListener(() => Faction_Selection_Panel.Open_Panel(this, 1));

        if (Opponent_Icon_Button != null && Faction_Selection_Panel != null)
            Opponent_Icon_Button.onClick.AddListener(() => Faction_Selection_Panel.Open_Panel(this, 2));

        if (Opponent_Player_Faction_Image_Button != null)
            Opponent_Player_Faction_Image_Button.onClick.AddListener(() => Opponent_Type_Panel.SetActive(true));

        if (AI_Button != null) AI_Button.onClick.AddListener(() => Set_Opponent_Type(Opponent_Type.AI));
        if (Online_Button != null) Online_Button.onClick.AddListener(() => Set_Opponent_Type(Opponent_Type.Online));

        if (Opponent_Panel_Back_Button != null)
            Opponent_Panel_Back_Button.onClick.AddListener(() => Opponent_Type_Panel.SetActive(false));

        if (Swap_Perspective_Button != null)
            Swap_Perspective_Button.onClick.AddListener(Swap_Perspective);

        Set_Opponent_Type(Opponent_Type.AI);
        Swap_To_Player(1);
    }

    private void Set_Opponent_Type(Opponent_Type type)
    {
        Current_Opponent_Type = type;
        Opponent_Type_Panel.SetActive(false);

        bool isAI = type == Opponent_Type.AI;

        Swap_Perspective_Button.gameObject.SetActive(isAI);
        Opponent_Icon_Button.gameObject.SetActive(isAI);

        if (!isAI && Active_Player_Editing == 2)
        {
            Swap_To_Player(1);
        }
        else
        {
            Update_Faction_Buttons_State();
        }
    }

    private void Swap_Perspective()
    {
        Active_Player_Editing = Active_Player_Editing == 1 ? 2 : 1;
        Swap_To_Player(Active_Player_Editing);
    }

    private void Swap_To_Player(int player)
    {
        Active_Player_Editing = player;
        if (Current_Player_Label != null)
            Current_Player_Label.text = $"Editing: Player {player}";

        Update_Faction_Buttons_State();
        Load_Faction_Data();
    }

    // --- NEW: Locks the inactive player's faction button and toggles the glow ---
    private void Update_Faction_Buttons_State()
    {
        bool isEditingP1 = Active_Player_Editing == 1;
        bool isAI = Current_Opponent_Type == Opponent_Type.AI;

        if (Faction_Icon_Button != null)
            Faction_Icon_Button.interactable = isEditingP1;

        if (Player_1_Faction_Glow != null)
            Player_1_Faction_Glow.SetActive(isEditingP1);

        if (Opponent_Icon_Button != null)
            Opponent_Icon_Button.interactable = !isEditingP1 && isAI;

        if (Player_2_Faction_Glow != null)
            Player_2_Faction_Glow.SetActive(!isEditingP1 && isAI);
    }
    // ---------------------------------------------------------------------------

    private Faction_Data_SO Get_Active_Faction() => Active_Player_Editing == 1 ? Player_1_Faction : Player_2_Faction;
    private List<Model_Stats_SO> Get_Active_Army() => Active_Player_Editing == 1 ? Player_1_Army : Player_2_Army;

    public void Change_Faction(Faction_Data_SO newFaction, int targetPlayer)
    {
        if (targetPlayer == 1)
        {
            if (Player_1_Faction == newFaction) return;
            Player_1_Faction = newFaction;
            Player_1_Army.Clear();
        }
        else
        {
            if (Player_2_Faction == newFaction) return;
            Player_2_Faction = newFaction;
            Player_2_Army.Clear();
        }

        if (Active_Player_Editing == targetPlayer)
            Load_Faction_Data();
    }

    private void Load_Faction_Data()
    {
        Faction_Data_SO activeFaction = Get_Active_Faction();

        if (activeFaction == null)
        {
            Debug.LogError($"Player {Active_Player_Editing}'s Faction is not assigned in the Inspector!");
            return;
        }

        Faction_Name_Text.text = activeFaction.Faction_Name;
        Faction_Description_Text.text = "Select a unit to view details.";

        Available_Units.Clear();
        if (activeFaction.Chaff_Stats != null) Available_Units.Add(activeFaction.Chaff_Stats);
        if (activeFaction.Specialist_A_Stats != null) Available_Units.Add(activeFaction.Specialist_A_Stats);
        if (activeFaction.Specialist_B_Stats != null) Available_Units.Add(activeFaction.Specialist_B_Stats);
        if (activeFaction.Axillary_Stats != null) Available_Units.Add(activeFaction.Axillary_Stats);
        if (activeFaction.Death_Head_Stats != null) Available_Units.Add(activeFaction.Death_Head_Stats);

        Available_Units.Sort((unitA, unitB) =>
        {
            if (unitA.Type == Model_Type.DeathHead && unitB.Type != Model_Type.DeathHead) return -1;
            if (unitB.Type == Model_Type.DeathHead && unitA.Type != Model_Type.DeathHead) return 1;
            return Get_Unit_Cost(unitA).CompareTo(Get_Unit_Cost(unitB));
        });

        Refresh_UI();
    }

    public void Refresh_UI()
    {
        foreach (Transform child in Roster_Container) Destroy(child.gameObject);
        foreach (Transform child in Army_Container) Destroy(child.gameObject);

        List<Model_Stats_SO> activeArmy = Get_Active_Army();

        if (Resource_Text != null)
        {
            int currentPoints = Get_Current_Points();
            Resource_Text.text = $"{currentPoints} / {Max_Points}";
            Resource_Text.color = currentPoints > Max_Points ? Color.red : Color.black;
        }

        foreach (var stats in Available_Units)
        {
            GameObject cardGO = Instantiate(Card_Prefab, Roster_Container);
            RectTransform rt = cardGO.GetComponent<RectTransform>();
            rt.localPosition = new Vector3(rt.localPosition.x, rt.localPosition.y, 0f);
            rt.localScale = Vector3.one;

            var cardScript = cardGO.GetComponent<Army_Builder_Card>();
            cardScript.Setup(stats, Get_Unit_Cost(stats), true, -1, On_Card_Left_Click, On_Card_Double_Click, Deselect_All, null);
        }

        Model_Stats_SO deathhead = activeArmy.Find(x => x.Type == Model_Type.DeathHead);
        if (deathhead != null)
        {
            activeArmy.Remove(deathhead);
            activeArmy.Insert(0, deathhead);
        }

        int visualSlotCount = 0;

        if (deathhead != null)
        {
            GameObject cardGO = Instantiate(Card_Prefab, Army_Container);
            RectTransform rt = cardGO.GetComponent<RectTransform>();
            rt.localPosition = new Vector3(rt.localPosition.x, rt.localPosition.y, 0f);
            rt.localScale = Vector3.one;
            cardGO.GetComponent<Army_Builder_Card>().Setup(deathhead, Get_Unit_Cost(deathhead), false, 0, On_Card_Left_Click, On_Card_Double_Click, Deselect_All, Swap_Cards);
        }
        else if (Lord_Slot_Prefab != null)
        {
            GameObject lordGO = Instantiate(Lord_Slot_Prefab, Army_Container);
            RectTransform rt = lordGO.GetComponent<RectTransform>();
            rt.localPosition = new Vector3(rt.localPosition.x, rt.localPosition.y, 0f);
            rt.localScale = Vector3.one;
        }
        visualSlotCount++;

        for (int i = 0; i < activeArmy.Count; i++)
        {
            if (deathhead != null && i == 0) continue;

            var stats = activeArmy[i];
            GameObject cardGO = Instantiate(Card_Prefab, Army_Container);
            RectTransform rt = cardGO.GetComponent<RectTransform>();
            rt.localPosition = new Vector3(rt.localPosition.x, rt.localPosition.y, 0f);
            rt.localScale = Vector3.one;
            cardGO.GetComponent<Army_Builder_Card>().Setup(stats, Get_Unit_Cost(stats), false, i, On_Card_Left_Click, On_Card_Double_Click, Deselect_All, Swap_Cards);
            visualSlotCount++;
        }

        while (visualSlotCount < Max_Army_Slots && Empty_Slot_Prefab != null)
        {
            GameObject emptyGO = Instantiate(Empty_Slot_Prefab, Army_Container);
            RectTransform rt = emptyGO.GetComponent<RectTransform>();
            rt.localPosition = new Vector3(rt.localPosition.x, rt.localPosition.y, 0f);
            rt.localScale = Vector3.one;
            visualSlotCount++;
        }
    }

    public void Swap_Cards(int indexA, int indexB)
    {
        List<Model_Stats_SO> activeArmy = Get_Active_Army();
        if (indexA < 0 || indexB < 0 || indexA >= activeArmy.Count || indexB >= activeArmy.Count) return;
        if (activeArmy[indexA].Type == Model_Type.DeathHead || activeArmy[indexB].Type == Model_Type.DeathHead) return;

        Model_Stats_SO temp = activeArmy[indexA];
        activeArmy[indexA] = activeArmy[indexB];
        activeArmy[indexB] = temp;

        Refresh_UI();
    }

    private void On_Card_Left_Click(Army_Builder_Card card) => Show_Unit_Stats(card.Stats);

    private void On_Card_Double_Click(Army_Builder_Card card)
    {
        List<Model_Stats_SO> activeArmy = Get_Active_Army();

        if (card.Is_Roster_Card)
        {
            if (Can_Add_Unit(card.Stats))
            {
                activeArmy.Add(card.Stats);
                Refresh_UI();
            }
            else Debug.Log("Not enough points to add this unit!");
        }
        else
        {
            activeArmy.Remove(card.Stats);
            Refresh_UI();
        }
    }

    private void Deselect_All() => Faction_Description_Text.text = "Select a unit to view details.";

    private void Show_Unit_Stats(Model_Stats_SO stats)
    {
        int cost = Get_Unit_Cost(stats);
        string description = $"<b>{stats.Model_Name}</b> (Cost: {cost})\n\n" +
                             $"Health: {stats.Health}\n" +
                             $"Movement: {stats.Movement_Range}\n" +
                             $"Attack Skill: {stats.Attack_Skill}+\n" +
                             $"Damage: {stats.Attack_Damage}\n";

        if (stats.Ability_Data != null)
            description += $"\n<b>Ability:</b> {stats.Ability_Data.Ability_Name}\n<i>{stats.Ability_Data.Description}</i>";

        Faction_Description_Text.text = description;
    }

    private bool Can_Add_Unit(Model_Stats_SO unit) => (Get_Current_Points() + Get_Unit_Cost(unit)) <= Max_Points;

    private int Get_Current_Points()
    {
        int total = 0;
        foreach (var unit in Get_Active_Army()) total += Get_Unit_Cost(unit);
        return total;
    }

    private int Get_Unit_Cost(Model_Stats_SO unit)
    {
        switch (unit.Type)
        {
            case Model_Type.Chaff: return 100;
            case Model_Type.Specialist_A: return 200;
            case Model_Type.Specialist_B: return 200;
            case Model_Type.Axillary: return 400;
            case Model_Type.DeathHead: return 300;
            default: return 100;
        }
    }

    public void On_Play_Button_Clicked()
    {
        if (Match_Config == null || Player_1_Army.Count == 0 || Player_2_Army.Count == 0)
        {
            Debug.LogWarning("Setup incomplete! Missing Match Config or Armies.");
            return;
        }

        Faction_Data_SO runtime_P1 = Instantiate(Player_1_Faction);
        runtime_P1.Army_Composition = Create_Runtime_Army(Player_1_Army, Player_1_Faction);
        Match_Config.Player_1_Faction = runtime_P1;

        Faction_Data_SO runtime_P2 = Instantiate(Player_2_Faction);
        runtime_P2.Army_Composition = Create_Runtime_Army(Player_2_Army, Player_2_Faction);
        Match_Config.Player_2_Faction = runtime_P2;

        SceneManager.LoadScene(Game_Scene_Name);
    }

    private Army_Composition_SO Create_Runtime_Army(List<Model_Stats_SO> armyList, Faction_Data_SO originalFaction)
    {
        Army_Composition_SO runtimeArmy = ScriptableObject.CreateInstance<Army_Composition_SO>();
        runtimeArmy.Composition_Name = $"{originalFaction.Faction_Name} Custom Army";

        if (originalFaction.Army_Composition != null)
            runtimeArmy.Spawn_Tile_Prefab = originalFaction.Army_Composition.Spawn_Tile_Prefab;

        foreach (var stats in armyList)
        {
            var entry = runtimeArmy.Army_Roster.Find(x => x.Type == stats.Type);
            if (entry != null) entry.Count++;
            else runtimeArmy.Army_Roster.Add(new Army_Composition_SO.Model_Entry { Type = stats.Type, Count = 1 });
        }
        return runtimeArmy;
    }
}