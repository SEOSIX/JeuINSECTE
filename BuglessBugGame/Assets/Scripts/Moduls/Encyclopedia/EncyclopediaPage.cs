using System;
using DG.Tweening;
using Moduls;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EncyclopediaPage : MonoBehaviour
{
    public const int MaxInsectsPerPage = 9;

    [Header("Grille")]
    [SerializeField] private GameObject cellsContainer;

    [Header("Panneau détail")]
    [SerializeField] private GameObject detailPanel;
    [SerializeField] private Image typeImage;
    [SerializeField] private TextMeshProUGUI detailName;
    [SerializeField] private TextMeshProUGUI detailDescription;
    [SerializeField] private Button closeButton;

    [Header("Animation")]
    [Tooltip("Optionnel : point vers lequel l'insecte se centre. Sinon, centre de la page.")]
    [SerializeField] private RectTransform zoomAnchor;
    [SerializeField] private float zoomScale = 3f;
    [SerializeField] private float duration = 0.4f;
    [SerializeField] private Ease ease = Ease.OutBack;
    [SerializeField] private Ease easeBack = Ease.InOutQuad;

    public Transform Container => cellsContainer.transform;

    public event Action OnCloseRequested;

    private void Awake()
    {
        closeButton.onClick.AddListener(() => OnCloseRequested?.Invoke());
        if (detailPanel != null) detailPanel.SetActive(false);
    }

    public Tween ZoomCell(EncyclopediaCell cell)
    {
        foreach (var c in cellsContainer.GetComponentsInChildren<EncyclopediaCell>())
        {
            c.SetInteractable(false);
            if (c != cell) c.FadeTo(0f, 0.02f);
        }

        return cell.ZoomIn(GetCenterWorldPosition(), zoomScale, duration, ease);
    }

    public void UnzoomCell(EncyclopediaCell cell, Action onDone)
    {
        foreach (var c in cellsContainer.GetComponentsInChildren<EncyclopediaCell>())
        {
            if (c != cell) c.FadeTo(1f, 0.02f);
        }
        
        cell.ZoomOut(duration, easeBack)
            .OnComplete(() =>
            {
                cell.ResetVisual();

                foreach (var c in cellsContainer.GetComponentsInChildren<EncyclopediaCell>())
                {
                    c.FadeTo(1f, 0f);
                    c.SetInteractable(true);
                }
                onDone?.Invoke();
            });
    }

    public void ShowDetailPanel(InsectData insect)
    {
        if (typeImage != null) typeImage.sprite = insect.insectTypeIcon;
        if (detailName != null) detailName.text = insect.insectName;
        if (detailDescription != null) detailDescription.text = insect.insectDescription[0];

        if (cellsContainer != null) cellsContainer.SetActive(false);
        if (detailPanel != null) detailPanel.SetActive(true);
    }

    public void HideDetailPanel()
    {
        if (detailPanel != null) detailPanel.SetActive(false);
        if (cellsContainer != null) cellsContainer.SetActive(true);
    }

    public void ShowGrid() => HideDetailPanel();

    private Vector3 GetCenterWorldPosition()
    {
        RectTransform target = zoomAnchor != null ? zoomAnchor : (RectTransform)transform;
        return target.TransformPoint(target.rect.center);
    }
}