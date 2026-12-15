using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
 
public class PlayerInteractor : MonoBehaviour
{
    public FirstPersonMover mover;     // Player의 FirstPersonMover
 
    [SerializeField] private GameObject exhibitPrompt = null;

    private readonly List<Exhibit> exhibitsInRange = new();
    private Exhibit nearby;            // 지금 가까이 있는 작품
    private GameObject openPanel;      // 지금 열려 있는 패널
 
    private bool closingPanel;

    private void OnTriggerEnter(Collider other)
    {
        Exhibit exhibit = other.GetComponent<Exhibit>();
        if (exhibit == null || exhibitsInRange.Contains(exhibit)) return;

        exhibitsInRange.Add(exhibit);
        SetNearby(exhibit);
    }

    private void OnTriggerExit(Collider other)
    {
        Exhibit exhibit = other.GetComponent<Exhibit>();
        if (exhibit == null || !exhibitsInRange.Remove(exhibit) || exhibit != nearby) return;

        SetNearby(exhibitsInRange.Count > 0 ? exhibitsInRange[exhibitsInRange.Count - 1] : null);
    }

    private void SetNearby(Exhibit exhibit)
    {
        if (exhibitPrompt == null && nearby != null)
            nearby.ShowPrompt(false);

        nearby = exhibit;

        if (exhibitPrompt == null && nearby != null)
            nearby.ShowPrompt(true);
    }

    private void LateUpdate()
    {
        if (exhibitPrompt == null) return;

        bool showPrompt = nearby != null && nearby.panel != null && openPanel == null && mover.canMove;
        if (exhibitPrompt.activeSelf != showPrompt)
            exhibitPrompt.SetActive(showPrompt);
    }

    private void OnDisable()
    {
        if (exhibitPrompt != null)
            exhibitPrompt.SetActive(false);
    }

    public void OnInteract(InputValue value)
    {
        if (!value.isPressed) return;
        if (openPanel != null)             // 열려 있으면 닫기
        {
            if (closingPanel) return;
            closingPanel = true;
            var panelVideo = openPanel.GetComponentInChildren<PanelVideoPlayback>();
            if (panelVideo != null)
                panelVideo.PauseForClose();

            var transition = openPanel.GetComponentInChildren<ExhibitPowerOn>();
            if (transition == null || !transition.PlayClosingTransition(ClosePanel))
                ClosePanel();
            return;
        }
        if (nearby == null || nearby.panel == null || !mover.canMove) return;        // 가까운 작품이 없으면 무시
        openPanel = nearby.panel;
        openPanel.SetActive(true);
        mover.canMove = false;
    }

    private void ClosePanel()
    {
        GameObject panel = openPanel;
        openPanel = null;
        closingPanel = false;
        if (panel != null && panel.activeInHierarchy)
        {
            SceneFader.RevealFromBlack(0.25f);
            panel.SetActive(false);
        }
        mover.canMove = true;
    }
}
