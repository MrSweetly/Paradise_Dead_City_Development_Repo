using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class Faction_Card_UI : MonoBehaviour
{
    [SerializeField] private Image Faction_Image;
    [SerializeField] private TextMeshProUGUI Faction_Name;
    [SerializeField] private TextMeshProUGUI Faction_Description;
    [SerializeField] private Button Select_Button;

    private Faction_Data_SO Current_Faction;
    private Action<Faction_Data_SO> On_Selected;

    public void Setup(Faction_Data_SO faction, Action<Faction_Data_SO> onSelected)
    {
        Current_Faction = faction;
        On_Selected = onSelected;

        Faction_Name.text = faction.Faction_Name;
        Faction_Description.text = "The Cyborgs are relentless machines... (Your custom description here)";
        Faction_Image.sprite = faction.Faction_Icon;

        Select_Button.onClick.RemoveAllListeners();
        Select_Button.onClick.AddListener(() => On_Selected?.Invoke(Current_Faction));
    }
}