using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using DG.Tweening;
using DG.Tweening.Core;
using TMPro;

public class UIJourney : MonoBehaviour
{
    [Header("RefUI")]
    [SerializeField] public GameObject _parentJourney;
    [SerializeField] public GameObject _outMiniGame_UI;
    [SerializeField] public GameObject _parentJourneySum;
    [SerializeField] public Transform bugSumContainer;
    [SerializeField] private Button _returnLobbyButton;
    [SerializeField] private Button _leaveButton;

    [Header("Get Insect UI")] 
    [SerializeField] public TextMeshProUGUI getInsectText;
    [SerializeField] public GameObject getInsectUI;
    [SerializeField] public AnimationCurve zoomInSpeedCurve;
    [SerializeField] public AnimationCurve zoomOutSpeedCurve;
    
    [Header("RefPrefab")]
    [SerializeField] private GameObject bugSumPrefab;
    [SerializeField] private GameObject bugSumBannerPrefab;
    
    
    
    [Header("SummaryRevealSettings")]
    [SerializeField] private float summaryRevealDelay = 0.3f;
    [SerializeField] private float scaleUpDuration = 0.35f;
    [SerializeField] private Ease scaleUpEase = Ease.OutBack;
    [SerializeField] private float startRotationZ = -15f;
    [SerializeField] private float punchRotationStrength = 8f;
    [SerializeField] private float punchRotationDuration = 0.25f;
    
    private bool _summaryParentScaleCached = false;
    private string bannerVisualChildName = "Visual";
    
    private Coroutine _summaryRoutine;
    private Vector3 _summaryParentOriginalScale;
    
    private List<GameObject> _summaryRows = new List<GameObject>();
    
    
    private void Start()
    {
        _leaveButton.onClick.AddListener(SummaryJourney);
        _returnLobbyButton.onClick.AddListener(ReturnLobby);
    }

    public void RefreshUI()
    {
        foreach (Transform child in bugSumContainer)
        {
            Destroy(child.gameObject);
        }
        
        //Instanciate IN UI BugsCollected
        foreach (InsectSlot slot in GameManager.instance.player.playerData.playerInventoryData.insects)
        {
            if (slot.insect == null) continue;

            GameObject row = Instantiate(bugSumPrefab, bugSumContainer);
            BugSlotUI slotUI = row.GetComponent<BugSlotUI>();

            if (slotUI != null)
                slotUI.Setup(slot.insect, slot.count);
            
            
            row.transform.localScale = Vector3.zero;
            row.SetActive(false);
            _summaryRows.Add(row);
        }
    }
    
    
    private void ReturnLobby()
    {
        _returnLobbyButton.interactable = false;

        TransitionManager.Instance.LoadScene(GameManager.instance._lobbySceneName, () =>
        {
            foreach (Transform child in bugSumContainer)
            {
                Destroy(child.gameObject);
            }
            _returnLobbyButton.interactable = true;
            _parentJourneySum.SetActive(false);
            GameManager.instance.player.enabled = true;
            GameManager.instance.player.playerData.playerInventoryData.insects.Clear();
            GameManager.instance.M_UI.isUiActive = false;
        });
    }
    private void SummaryJourney()
    {
        GameObject parent = _parentJourneySum;

        if (!_summaryParentScaleCached)
        {
            _summaryParentOriginalScale = parent.transform.localScale;
            _summaryParentScaleCached = true;
        }

        parent.transform.localScale = Vector3.zero;
        parent.SetActive(true);
        parent.transform.DOScale(_summaryParentOriginalScale, scaleUpDuration).SetEase(scaleUpEase);

        if (_summaryRoutine != null)
            StopCoroutine(_summaryRoutine);

        _summaryRoutine = StartCoroutine(ShowSummary());
    }
    
    private IEnumerator ShowSummary()
    {
        GameManager.instance.M_UI.isUiActive = true;
        
        yield return new WaitForSeconds(summaryRevealDelay);
        
        foreach (GameObject row in _summaryRows)
        {
            if (row == null) continue;

            Transform t = row.transform;

            row.SetActive(true);
            t.localScale = Vector3.zero;
            t.localRotation = Quaternion.Euler(0f, 0f, startRotationZ);

            Sequence seq = DOTween.Sequence();
            seq.Join(t.DOScale(Vector3.one, scaleUpDuration).SetEase(scaleUpEase));
            seq.Join(t.DOLocalRotate(Vector3.zero, scaleUpDuration).SetEase(scaleUpEase));
            seq.Append(t.DOPunchRotation(new Vector3(0f, 0f, punchRotationStrength), punchRotationDuration, 6, 0.8f));

            seq.SetTarget(row);

            yield return new WaitForSeconds(summaryRevealDelay);
        }
        _summaryRoutine = null;
    }
}