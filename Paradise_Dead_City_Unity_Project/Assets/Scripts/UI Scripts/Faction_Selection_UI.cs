using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Faction_Selection_UI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Transform Faction_Container;
    [SerializeField] private GameObject Faction_Card_Prefab;
    [SerializeField] private Button Close_Button;

    [Header("Faction Database")]
    [SerializeField] private List<Faction_Data_SO> All_Factions = new List<Faction_Data_SO>();

    private Army_Builder_Controller Builder_Controller;
    private int Target_Player = 1;

    private void Awake()
    {
        gameObject.SetActive(false);
        if (Close_Button != null) Close_Button.onClick.AddListener(() => gameObject.SetActive(false));
    }

    public void Open_Panel(Army_Builder_Controller controller, int playerToEdit)
    {
        Builder_Controller = controller;
        Target_Player = playerToEdit;
        gameObject.SetActive(true);
        Refresh_List();
    }

    private void Refresh_List()
    {
        foreach (Transform child in Faction_Container) Destroy(child.gameObject);

        foreach (var faction in All_Factions)
        {
            GameObject cardGO = Instantiate(Faction_Card_Prefab, Faction_Container);
            var cardScript = cardGO.GetComponent<Faction_Card_UI>();
            if (cardScript != null)
            {
                // Pass the target player into the callback
                cardScript.Setup(faction, (selectedFaction) => On_Faction_Selected(selectedFaction));
            }
        }
    }

    private void On_Faction_Selected(Faction_Data_SO faction)
    {
        Builder_Controller.Change_Faction(faction, Target_Player);
        gameObject.SetActive(false);
    }
}