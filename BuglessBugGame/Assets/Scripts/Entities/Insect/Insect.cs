using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace GamePlayCore
{
    public class Insect : MonoBehaviour
    {
        [Header("Item")]
        public InsectSpot spotInsect;

        [Header("Visual")]
        public GameObject vfx;

        [Header("UI")]
        [SerializeField] private float catchDelay = 0.7f;

        [Header("Detection")]
        [SerializeField] private float detectionRadius = 5f;
        [SerializeField] private LayerMask playerLayer;
        
        public event Action<Insect> OnDestroyed;

        private bool isInside;
        private bool isCatching;
        private bool wasPlayerInSphere;
        private Coroutine catchCoroutine;

        [HideInInspector] public InsectData _insectPicked;
        private static readonly List<InsectData> _candidates = new List<InsectData>();
        private static readonly Collider[] _overlapBuffer = new Collider[8];
        private static bool s_catchPending;
        private Button catchButtonUI => GameManager.instance.M_UI.controllerUI.catchButton;

        private void Start()
        {
            if (catchButtonUI != null)
            {
                catchButtonUI.onClick.AddListener(OnCatchButtonClicked);
            }
        }

        private void OnDestroy()
        {
            if (isCatching) s_catchPending = false;
            if (catchButtonUI != null)
                catchButtonUI.onClick.RemoveListener(OnCatchButtonClicked);

            OnDestroyed?.Invoke(this);
            OnDestroyed = null;
        }

        private void Update()
        {
            DetectionInsect();
            CheckForInteract();
        }

        public InsectData PickRandomInsect()
        {
            var spots = spotInsect.insectSpots;
            _candidates.Clear();

            for (int i = 0; i < spots.Count; i++)
            {
                if (Random.value < spots[i].insectChanceSpawn)
                    _candidates.Add(spots[i].insectData);
            }

            if (_candidates.Count == 0) return null;

            _insectPicked = _candidates[Random.Range(0, _candidates.Count)];
            return _insectPicked;
        }

        // Interaction via input (clavier / manette)
        private void CheckForInteract()
        {
            if (GameManager.instance.player.isInteracted && isInside)
            {
                GameManager.instance.M_MiniGameManager.DetectForInteraction(this);
            }
        }

        // Interaction via le bouton de CET insecte
        private void OnCatchButtonClicked()
        {
            if (isCatching || !isInside || s_catchPending) return;
            if (GameManager.instance.M_MiniGameManager.IsMiniGameActive) return;

            catchCoroutine = StartCoroutine(CatchRoutine());
        }

        private IEnumerator CatchRoutine()
        {
            isCatching = true;
            s_catchPending = true;

            GameManager.instance.player.animationManager.SetCatch();

            yield return new WaitForSeconds(catchDelay);

            if (isInside)
                GameManager.instance.M_MiniGameManager.DetectForInteraction(this);

            isCatching = false;
            s_catchPending = false;
            catchCoroutine = null;
        }
        

        private void DetectionInsect()
        {
            int hitCount = Physics.OverlapSphereNonAlloc(
                transform.position, detectionRadius, _overlapBuffer, playerLayer);

            bool playerInSphere = false;

            for (int i = 0; i < hitCount; i++)
            {
                if (_overlapBuffer[i].CompareTag("Player"))
                {
                    playerInSphere = true;
                    break;
                }
            }
            
            if (playerInSphere && !wasPlayerInSphere)
                OnPlayerEnter();

            else if (!playerInSphere && wasPlayerInSphere)
                OnPlayerExit();

            wasPlayerInSphere = playerInSphere;
        }

        private void OnPlayerEnter()
        {
            GameManager.instance.player.isInteracted = false;
            isInside = true;

            if (catchButtonUI != null)
                catchButtonUI.image.color = Color.white;
        }

        private void OnPlayerExit()
        {
            isInside = false;

            if (catchCoroutine != null)
            {
                StopCoroutine(catchCoroutine);
                catchCoroutine = null;
                if (isCatching) s_catchPending = false;
                isCatching = false;
            }

            if (catchButtonUI != null)
                catchButtonUI.image.color = Color.gray;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
        }
    }
}