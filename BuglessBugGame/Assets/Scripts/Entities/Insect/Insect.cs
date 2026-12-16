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
        [SerializeField] private Button catchButton;
        [SerializeField] private float catchDelay = 0.7f;

        [Header("Detection")]
        [SerializeField] private float detectionRadius = 5f;
        [SerializeField] private LayerMask playerLayer;

        private bool isInside;
        private bool isCatching;
        private bool wasPlayerInSphere;
        private Coroutine catchCoroutine;

        [HideInInspector] public InsectData _insectPicked;
        private static readonly List<InsectData> _candidates = new List<InsectData>();
        private static readonly Collider[] _overlapBuffer = new Collider[8];

        private void Start()
        {
            if (catchButton != null)
            {
                catchButton.onClick.AddListener(OnCatchButtonClicked);
                catchButton.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (catchButton != null)
                catchButton.onClick.RemoveListener(OnCatchButtonClicked);
        }

        private void Update()
        {
            CheckForInteract();
            DetectionInsect();
        }

        public InsectData PickRandomInsect()
        {
            var spots = spotInsect.insectSpots;
            if (spots.Count == 0) return null;

            float total = 0f;
            for (int i = 0; i < spots.Count; i++)
                total += spots[i].insectChanceSpawn;
            
            if (total <= 0f)
            {
                _insectPicked = spots[Random.Range(0, spots.Count)].insectData;
                return _insectPicked;
            }

            float roll = Random.value * total;
            float cumulative = 0f;

            for (int i = 0; i < spots.Count; i++)
            {
                cumulative += spots[i].insectChanceSpawn;
                if (roll <= cumulative)
                {
                    _insectPicked = spots[i].insectData;
                    return _insectPicked;
                }
            }
            _insectPicked = spots[spots.Count - 1].insectData;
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
            if (isCatching || !isInside) return;
            catchCoroutine = StartCoroutine(CatchRoutine());
        }

        private IEnumerator CatchRoutine()
        {
            isCatching = true;

            Player player = GameManager.instance.player;
            player.animationManager.SetCatch();

            yield return new WaitForSeconds(catchDelay);

            // Le joueur est peut-être sorti de la zone pendant l'animation
            if (isInside)
                GameManager.instance.M_MiniGameManager.DetectForInteraction(this);

            isCatching = false;
            catchCoroutine = null;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            GameManager.instance.player.isInteracted = false;
            isInside = true;

            if (catchButton != null)
                catchButton.gameObject.SetActive(true);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            isInside = false;

            if (catchCoroutine != null)
            {
                StopCoroutine(catchCoroutine);
                catchCoroutine = null;
                isCatching = false;
            }

            if (catchButton != null)
                catchButton.gameObject.SetActive(false);
        }

        private void DetectionInsect()
        {
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, detectionRadius, _overlapBuffer, playerLayer);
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
            {
                
            }

            wasPlayerInSphere = playerInSphere;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
        }
    }
}