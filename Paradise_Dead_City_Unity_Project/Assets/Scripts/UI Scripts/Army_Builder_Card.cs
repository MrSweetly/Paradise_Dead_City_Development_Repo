using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using System;

public class Army_Builder_Card : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    [SerializeField] private Image Portrait_Image;
    [SerializeField] private TextMeshProUGUI Name_Text;
    [SerializeField] private TextMeshProUGUI Cost_Text;

    public Model_Stats_SO Stats { get; private set; }
    public bool Is_Roster_Card { get; private set; }
    public int Army_Index { get; private set; }

    private Action<Army_Builder_Card> On_Left_Click;
    private Action<Army_Builder_Card> On_Double_Click;
    private Action On_Right_Click;
    private Action<int, int> On_Swap_Requested;

    private CanvasGroup canvasGroup;
    private GameObject dragGhost;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void Setup(Model_Stats_SO stats, int cost, bool isRoster, int armyIndex, Action<Army_Builder_Card> onLeftClick, Action<Army_Builder_Card> onDoubleClick, Action onRightClick, Action<int, int> onSwapRequested)
    {
        Stats = stats;
        Is_Roster_Card = isRoster;
        Army_Index = armyIndex;
        On_Left_Click = onLeftClick;
        On_Double_Click = onDoubleClick;
        On_Right_Click = onRightClick;
        On_Swap_Requested = onSwapRequested;

        Name_Text.text = stats.Model_Name;
        if (Cost_Text != null) Cost_Text.text = cost.ToString();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            On_Right_Click?.Invoke();
            return;
        }

        if (eventData.button == PointerEventData.InputButton.Left)
        {
            if (eventData.clickCount == 2) On_Double_Click?.Invoke(this);
            else if (eventData.clickCount == 1) On_Left_Click?.Invoke(this);
        }
    }

    // --- DRAG AND DROP LOGIC ---

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (Is_Roster_Card) return;

        dragGhost = Instantiate(gameObject, transform.root);
        dragGhost.transform.SetAsLastSibling();

        Destroy(dragGhost.GetComponent<Army_Builder_Card>());

        CanvasGroup ghostCG = dragGhost.GetComponent<CanvasGroup>();
        if (ghostCG == null) ghostCG = dragGhost.AddComponent<CanvasGroup>();
        ghostCG.blocksRaycasts = false;
        ghostCG.alpha = 0.7f;

        canvasGroup.alpha = 0.3f;
        canvasGroup.blocksRaycasts = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (dragGhost != null)
        {
            dragGhost.transform.position = eventData.position;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        // This will run if the drop was invalid (e.g., dropped on empty space)
        Cleanup_Ghost();
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (Is_Roster_Card) return;

        GameObject draggedObj = eventData.pointerDrag;
        if (draggedObj != null)
        {
            Army_Builder_Card draggedCard = draggedObj.GetComponent<Army_Builder_Card>();

            if (draggedCard != null && draggedCard != this && !draggedCard.Is_Roster_Card)
            {
                // --- FIX: Clean up the ghost immediately before the UI rebuilds ---
                draggedCard.Cleanup_Ghost();
                // -------------------------------------------------------------------

                On_Swap_Requested?.Invoke(draggedCard.Army_Index, this.Army_Index);
            }
        }
    }

    public void Cleanup_Ghost()
    {
        if (dragGhost != null)
        {
            Destroy(dragGhost);
            dragGhost = null;
        }

        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;
    }
}