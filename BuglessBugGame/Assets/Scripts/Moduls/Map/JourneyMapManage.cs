using System.Collections.Generic;
using Moduls.Map;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using FMODUnity;

[System.Serializable]
public struct MapButtonEntry
{
    public Button button;
    public MapData mapPreviewData;
    public Slider sliderNeedToUnlock;
    public TextMeshProUGUI textNeedToUnlock;
}
public class JourneyMapManage : MonoBehaviour
{
    [SerializeField] private List<MapButtonEntry> mapEntries = new List<MapButtonEntry>();
    [SerializeField] private GameObject mapPreviewPrefab;
    [SerializeField] private Transform previewContainer;
    [SerializeField] private Button returnToLobbyButton;
    [SerializeField] private EventReference goback;
    [SerializeField] private EventReference start;
    
    private GameObject currentPreviewInstance;
    private MapData currentSelectedMapData;
    
    private void Start()
    {
        int count = GameManager.instance.player.playerData.playerInventoryData.insectsOnInventory.Count;
        foreach (var entry in mapEntries)
        {
            MapData data = entry.mapPreviewData;
            if (data == null) continue;
            
            if (!data.isMapUnlocked && entry.sliderNeedToUnlock != null && entry.textNeedToUnlock != null)
            {
                entry.sliderNeedToUnlock.maxValue = data.insectsNeededForUnlock;
                entry.sliderNeedToUnlock.value = count;

                entry.textNeedToUnlock.text = $"{count} / {data.insectsNeededForUnlock.ToString()}";
            }
            else if (entry.button != null)
            {
                entry.button.onClick.AddListener(() => OnMapButtonClicked(data));
            }
        }
        returnToLobbyButton.onClick.AddListener(() => ReturnToLobby());
    }

    private void OnMapButtonClicked(MapData mapData)
    {
        currentSelectedMapData = mapData;
        SpawnCurrentSelectedMapPreview(mapData);
    }
    
    private void SpawnCurrentSelectedMapPreview(MapData mapData)
    {
        if (mapData == null) return;
        
        if (currentPreviewInstance != null)
        {
            Destroy(currentPreviewInstance);
        }

        currentPreviewInstance = Instantiate(mapPreviewPrefab, previewContainer);

        Moduls.Map.MapPreview preview = currentPreviewInstance.GetComponent<Moduls.Map.MapPreview>();
        if (preview != null)
        {
            preview.SetUp(mapData);
            preview.startMap.onClick.AddListener(() => LoadMap());
            preview.startMap.onClick.AddListener(() => StartSound());
            preview.backToMapSelection.onClick.AddListener(() => ClosePreview()); 
            preview.backToMapSelection.onClick.AddListener(() => GoBackSound());
        }
    }
    
    private void LoadMap()
    {
        if (currentSelectedMapData == null)
        {
            Debug.LogWarning("Aucune map sélectionnée.");
            return;
        }
        TransitionManager.Instance.LoadScene(currentSelectedMapData.mapName, onLoaded: () =>
        {
            ClosePreview();
            GameManager.instance.M_UI.lobby._parentMapUI.SetActive(false);
        });
    }
    
    private void ClosePreview()
    {
        if (currentPreviewInstance != null)
        {
            Destroy(currentPreviewInstance);
            currentPreviewInstance = null;
        }

        currentSelectedMapData = null;
    }

    private void ReturnToLobby()
    {
        returnToLobbyButton.interactable = false;
        ClosePreview();

        GameManager.instance.M_UI.lobby.GoToLobby(() =>
        {
            returnToLobbyButton.interactable = true;
        });
    }
    
    private void StartSound()
    {
        RuntimeManager.PlayOneShot(start);
    }

    private void GoBackSound()
    {
        RuntimeManager.PlayOneShot(goback);
    }
}
