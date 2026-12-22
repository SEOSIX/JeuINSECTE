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
    
    [Header("Curl")]
    [SerializeField] private EncyclopediaPageCurl pageCurl;

    [Header("Buttons")]
    [SerializeField] private Button[] openBookButton;
    [SerializeField] private Button closeBookButton;
    [SerializeField] private Button nextPageBookButton;
    [SerializeField] private Button previousPageBookButton;

    [Header("Pages")]
    [SerializeField] private Image mapNameImageUI;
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
    
    private readonly Dictionary<MapData, List<InsectData>> mapInsects = new Dictionary<MapData, List<InsectData>>();
    private readonly Dictionary<InsectData, EncyclopediaCell> cellsByInsect = new Dictionary<InsectData, EncyclopediaCell>();
    private readonly List<(MapData map, int page)> spreads = new List<(MapData, int)>();

    private const int InsectsPerSpread = EncyclopediaPage.MaxInsectsPerPage * 2;
    private const int PerPage = EncyclopediaPage.MaxInsectsPerPage;
    private int MaxSpread => spreads.Count == 0 ? 0 : spreads.Count - 1;
    
    
    private int currentSpread = 0;

    private readonly List<EncyclopediaCell> allCells = new List<EncyclopediaCell>();
    
    private EncyclopediaCell selectedCell;
    private EncyclopediaPage ownerPage;
    private EncyclopediaPage detailPage;
    private bool isAnimating;

    private RectTransform uiRect;
    private Vector2 uiTargetPos;
    private CanvasGroup pagesContentGroup;
    private Coroutine slideRoutine;
    private Tween slideTween;

    private void OnEnable()
    {
        PlayerInsectPickUp.OnInsectPicked += AddToBook;
    }

    private void OnDisable()
    {
        PlayerInsectPickUp.OnInsectPicked -= AddToBook;
        if (GameManager.instance != null)
            GameManager.instance.M_UI.CanOpenTerrariums = true;
    }

    void Awake()
    {
        foreach (Button openButton in openBookButton)
        {
            openButton.onClick.AddListener(OpenBook);
        }
        closeBookButton.onClick.AddListener(CloseBook);
        nextPageBookButton.onClick.AddListener(NextSpread);
        previousPageBookButton.onClick.AddListener(PreviousSpread);
        
        leftPage.OnCloseRequested += CloseDetail;
        rightPage.OnCloseRequested += CloseDetail;

        if (encyclopediaUI != null)
        {
            uiRect = encyclopediaUI.transform.GetChild(0).GetComponent<RectTransform>();
            uiTargetPos = uiRect.anchoredPosition;
        }

        InitializeFromData();
    }

    private bool IsDiscovered(InsectData insect) => insect.isUnlocked;

    private void InitializeFromData()
    {
        if (data == null) return;

        mapInsects.Clear();
        foreach (MapData map in data.maps)
        {
            mapInsects[map] = map.insectsAvailable;
            foreach (InsectData insect in map.insectsAvailable)
                CreateCell(insect);
        }
        BuildSpreads();
    }
    
    private void SetPagesContentVisible(bool visible)
    {
        if (leftPage != null) leftPage.gameObject.SetActive(visible);
        if (rightPage != null) rightPage.gameObject.SetActive(visible);
    }

    void OpenBook()
    {
        if (encyclopediaUI == null) return;
        GameManager.instance.M_UI.CanOpenTerrariums = false;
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
            //AudioOpen
        }

        leftPage.ShowGrid();
        rightPage.ShowGrid();
        RefreshCurrentSpread();

        StartSlide(from, uiTargetPos, null);
    }

    void CloseBook()
    {
        if (encyclopediaUI == null) return;

        GameManager.instance.M_UI.CanOpenTerrariums = true;

        if (!encyclopediaUI.activeSelf) return;

        Vector2 offscreen = uiTargetPos + Vector2.down * GetSlideDistance();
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
       slideTween?.Kill();
       uiRect.anchoredPosition = from;
       slideTween = uiRect.DOAnchorPos(to, slideDuration).SetEase(slideCurve).SetUpdate(true).SetDelay(0.05f)
           .OnComplete((() =>
           {
               slideRoutine = null;
               onComplete?.Invoke();
           }));
    }

    void AddToBook(InsectData insectData, int count = 1)
    {
        if (data == null) return;

        if (!data.encyclopediaData.Contains(insectData))
            data.encyclopediaData.Add(insectData);

        if (encyclopediaUI != null && encyclopediaUI.activeInHierarchy)
            RefreshCurrentSpread();
    }
    
    private List<InsectData> GetDiscovered(MapData map)
    {
        var result = new List<InsectData>();
        foreach (InsectData insect in mapInsects[map])
            if (cellsByInsect.ContainsKey(insect))
                result.Add(insect);
        return result;
    }
    
    private void BuildSpreads()
    {
        spreads.Clear();
        foreach (MapData map in data.maps)
        {
            int count = mapInsects[map].Count;
            int pages = Mathf.Max(1, Mathf.CeilToInt(count / (float)PerPage));
            for (int p = 0; p < pages; p++)
                spreads.Add((map, p));
        }
        currentSpread = Mathf.Clamp(currentSpread, 0, MaxSpread);
    }

    private void CreateCell(InsectData insectData)
    {
        if (cellsByInsect.ContainsKey(insectData)) return;

        GameObject newInsect = Instantiate(insectPrefab, cellPool);
        EncyclopediaCell cell = newInsect.GetComponent<EncyclopediaCell>();
        cell.SetupInsectEncyclopedia(insectData);
        cell.OnCellClicked += HandleCellClicked;

        cellsByInsect[insectData] = cell;
    }

    private void RefreshCurrentSpread(bool keepContentHidden = false)
    {
        selectedCell = null;
        ownerPage = null;
        detailPage = null;
        if (!keepContentHidden)
            isAnimating = false;

        foreach (EncyclopediaCell c in cellsByInsect.Values)
        {
            c.ResetVisual();
            c.transform.SetParent(cellPool, false);
            c.gameObject.SetActive(false);
        }

        leftPage.ShowGrid();
        rightPage.ShowGrid();

        if (spreads.Count > 0)
        {
            var (map, page) = spreads[currentSpread];
            List<InsectData> insects = mapInsects[map];

            int start = page * PerPage;
            int end = Mathf.Min(start + PerPage, insects.Count);

            for (int i = start; i < end; i++)
            {
                EncyclopediaCell cell = cellsByInsect[insects[i]];
                cell.transform.SetParent(leftPage.Container, false);
                cell.gameObject.SetActive(true);
            }

            if (mapNameImageUI != null)
                mapNameImageUI.sprite = map.mapTitleImage;
        }

        if (!keepContentHidden)
            SetPagesContentVisible(true);

        UpdateNavigationButtons();
    }
    private void HandleCellClicked(EncyclopediaCell cell, InsectData insect)
    {
        if (isAnimating || selectedCell != null) return;
        if (!IsDiscovered(insect)) return;
        if (cell.transform.parent != leftPage.Container) return;
    
        isAnimating = true;
        selectedCell = cell;
        ownerPage = leftPage;
        detailPage = rightPage;
    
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

    private void UpdateNavigationButtons()
    {
        nextPageBookButton.interactable = currentSpread < MaxSpread;
        previousPageBookButton.interactable = currentSpread > 0;
    }

    public void NextSpread()
    {
        if (isAnimating || currentSpread >= MaxSpread) return;

       // PlayTurnPageAudio();

        if (pageCurl == null)
        {
            currentSpread++;
            RefreshCurrentSpread();
            return;
        }

        isAnimating = true;

        pageCurl.FlipForward(
            onBeforeSwitch: () =>
            {
                // Snapshot déjà pris sur l'ancienne spread : on cache le vrai contenu
                SetPagesContentVisible(false);
            },
            onSwitchData: () =>
            {
                currentSpread++;
                RefreshCurrentSpread(keepContentHidden: true);
            },
            onComplete: () =>
            {
                SetPagesContentVisible(true);
                isAnimating = false;
                UpdateNavigationButtons();
            }
        );
    }

    public void PreviousSpread()
    {
        if (isAnimating || currentSpread <= 0) return;

        //PlayTurnPageAudio();

        if (pageCurl == null)
        {
            currentSpread--;
            RefreshCurrentSpread();
            return;
        }

        isAnimating = true;

        pageCurl.FlipBackward(
            onBeforeSwitch: () =>
            {
                SetPagesContentVisible(false);
            },
            onSwitchData: () =>
            {
                currentSpread--;
                RefreshCurrentSpread(keepContentHidden: true);
            },
            onComplete: () =>
            {
                SetPagesContentVisible(true);
                isAnimating = false;
                UpdateNavigationButtons();
            }
        );
    }
}