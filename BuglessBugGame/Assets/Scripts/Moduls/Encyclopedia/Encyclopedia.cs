using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Moduls;
using UnityEngine;
using UnityEngine.UI;

public class Encyclopedia : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private EncyclopediaData data;
    [SerializeField] private AudioSource EncAudio;
    [SerializeField] private AudioClip TurnPage;
    [SerializeField] private AudioClip CloseEnc;

    [Header("ParentsUI")]
    [SerializeField] private GameObject encyclopediaUI;

    [Header("Buttons")]
    [SerializeField] private Button openBookButton;
    [SerializeField] private Button closeBookButton;
    [SerializeField] private Button nextPageBookButton;
    [SerializeField] private Button previousPageBookButton;

    [Header("Pages")]
    [SerializeField] private EncyclopediaPage leftPage;
    [SerializeField] private EncyclopediaPage rightPage;

    [Header("Prefab")]
    [SerializeField] private GameObject insectPrefab;

    [Header("Pool")]
    [SerializeField] private Transform cellPool;

    [Header("Slide")]
    [SerializeField] private float slideDuration = 0.5f;
    [SerializeField] private AnimationCurve slideCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    public EncyclopediaData Data => data;

    private const int InsectsPerSpread = EncyclopediaPage.MaxInsectsPerPage * 2;
    private int currentSpread = 0;

    private readonly List<EncyclopediaCell> allCells = new List<EncyclopediaCell>();
    
    private EncyclopediaCell selectedCell;
    private EncyclopediaPage ownerPage;
    private EncyclopediaPage detailPage;
    private bool isAnimating;

    private RectTransform uiRect;
    private Vector2 uiTargetPos;
    private Coroutine slideRoutine;

    private void OnEnable()
    {
        //PlayerInsectPickUp.OnInsectPicked += AddToBook;
    }

    private void OnDisable()
    {
        //PlayerInsectPickUp.OnInsectPicked -= AddToBook;
    }

    void Awake()
    {
        openBookButton.onClick.AddListener(OpenBook);
        closeBookButton.onClick.AddListener(CloseBook);
        nextPageBookButton.onClick.AddListener(NextSpread);
        previousPageBookButton.onClick.AddListener(PreviousSpread);
        
        leftPage.OnCloseRequested += CloseDetail;
        rightPage.OnCloseRequested += CloseDetail;

        if (encyclopediaUI != null)
        {
            uiRect = encyclopediaUI.GetComponent<RectTransform>();
            uiTargetPos = uiRect.anchoredPosition;
        }

        InitializeFromData();
    }

    private void InitializeFromData()
    {
        if (data == null) return;

        foreach (InsectData insectData in data.encyclopediaData)
        {
            CreateCell(insectData);
        }
    }

    void OpenBook()
    {
        if (encyclopediaUI == null) return;

        Vector2 from;
        if (encyclopediaUI.activeSelf)
        {
            from = uiRect.anchoredPosition;
        }
        else
        {
            encyclopediaUI.SetActive(true);
            Canvas.ForceUpdateCanvases();
            from = uiTargetPos + Vector2.down * GetSlideDistance();
            uiRect.anchoredPosition = from;
            EncAudio.clip = TurnPage;
            EncAudio.Play();
        }

        leftPage.ShowGrid();
        rightPage.ShowGrid();
        RefreshCurrentSpread();

        StartSlide(from, uiTargetPos, null);
    }

    void CloseBook()
    {
        if (encyclopediaUI == null || !encyclopediaUI.activeSelf) return;

        Vector2 offscreen = uiTargetPos + Vector2.down * GetSlideDistance();
        EncAudio.clip = CloseEnc;
        EncAudio.Play();

        StartSlide(uiRect.anchoredPosition, offscreen, () =>
        {
            encyclopediaUI.SetActive(false);
            uiRect.anchoredPosition = uiTargetPos;
        });
    }

    private float GetSlideDistance()
    {
        Canvas root = uiRect.GetComponentInParent<Canvas>().rootCanvas;
        return ((RectTransform)root.transform).rect.height;
    }

    private void StartSlide(Vector2 from, Vector2 to, Action onComplete)
    {
        if (slideRoutine != null) StopCoroutine(slideRoutine);
        slideRoutine = StartCoroutine(SlideRoutine(from, to, onComplete));
    }

    private IEnumerator SlideRoutine(Vector2 from, Vector2 to, Action onComplete)
    {
        float elapsed = 0f;

        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = slideCurve.Evaluate(Mathf.Clamp01(elapsed / slideDuration));
            uiRect.anchoredPosition = Vector2.LerpUnclamped(from, to, t);
            yield return null;
        }

        uiRect.anchoredPosition = to;
        slideRoutine = null;
        onComplete?.Invoke();
    }

    void AddToBook(InsectData insectData, int count = 1)
    {
        if (data == null) return;

        if (!data.encyclopediaData.Contains(insectData))
        {
            data.encyclopediaData.Add(insectData);
            CreateCell(insectData);

            if (encyclopediaUI != null && encyclopediaUI.activeInHierarchy)
                RefreshCurrentSpread();
        }
    }

    private void CreateCell(InsectData insectData)
    {
        GameObject newInsect = Instantiate(insectPrefab, cellPool);
        EncyclopediaCell cell = newInsect.GetComponent<EncyclopediaCell>();
        cell.SetupInsectEncyclopedia(insectData);
        cell.OnCellClicked += HandleCellClicked;

        allCells.Add(cell);
    }

    private void RefreshCurrentSpread()
    {
        foreach (var c in allCells) c.ResetVisual();
        selectedCell = null;
        ownerPage = null;
        detailPage = null;
        isAnimating = false;

        leftPage.ShowGrid();
        rightPage.ShowGrid();

        int startIndex = currentSpread * InsectsPerSpread;

        for (int i = 0; i < allCells.Count; i++)
        {
            EncyclopediaCell cell = allCells[i];

            if (i >= startIndex && i < startIndex + EncyclopediaPage.MaxInsectsPerPage)
            {
                cell.transform.SetParent(leftPage.Container, false);
                cell.gameObject.SetActive(true);
            }
            else if (i >= startIndex + EncyclopediaPage.MaxInsectsPerPage && i < startIndex + InsectsPerSpread)
            {
                cell.transform.SetParent(rightPage.Container, false);
                cell.gameObject.SetActive(true);
            }
            else
            {
                cell.transform.SetParent(cellPool, false);
                cell.gameObject.SetActive(false);
            }
        }
        UpdateNavigationButtons();
    }

    private void HandleCellClicked(EncyclopediaCell cell, InsectData insect)
    {
        if (isAnimating || selectedCell != null) return;

        bool isLeft = cell.transform.parent == leftPage.Container;
        bool isRight = cell.transform.parent == rightPage.Container;
        if (!isLeft && !isRight) return;

        isAnimating = true;
        selectedCell = cell;
        ownerPage = isLeft ? leftPage : rightPage;
        detailPage = isLeft ? rightPage : leftPage;

        detailPage.ShowDetailPanel(insect);
        ownerPage.ZoomCell(cell).OnComplete(() => isAnimating = false);
    }

    private void CloseDetail()
    {
        if (isAnimating || selectedCell == null) return;

        isAnimating = true;
        detailPage.HideDetailPanel();

        ownerPage.UnzoomCell(selectedCell, () =>
        {
            selectedCell = null;
            ownerPage = null;
            detailPage = null;
            isAnimating = false;
        });
    }

    private int MaxSpread => allCells.Count == 0 ? 0 : (allCells.Count - 1) / InsectsPerSpread;

    private void UpdateNavigationButtons()
    {
        nextPageBookButton.interactable = allCells.Count > 0 && currentSpread < MaxSpread;
        previousPageBookButton.interactable = currentSpread > 0;
    }

    public void NextSpread()
    {
        if (currentSpread < MaxSpread)
        {
            currentSpread++;
            RefreshCurrentSpread();
        }
        EncAudio.clip = TurnPage;
        EncAudio.Play();
    }

    public void PreviousSpread()
    {
        if (currentSpread > 0)
        {
            currentSpread--;
            RefreshCurrentSpread();
        }
        EncAudio.clip = TurnPage;
        EncAudio.Play();
    }
}