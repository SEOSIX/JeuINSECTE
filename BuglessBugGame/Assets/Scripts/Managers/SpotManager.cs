using System;
using System.Collections.Generic;
using UnityEngine;
using GamePlayCore;

public class SpotManager : MonoBehaviour
{
    [Serializable]
    public struct ZoneSpots
    {
        public string zoneName;
        public List<GameObject> spots;
        public int spotToSpawnAtStart;
    }

    [SerializeField] private List<ZoneSpots> zoneSpots;

    private readonly List<HashSet<GameObject>> _activeSpotsPerZone = new List<HashSet<GameObject>>();
    private readonly List<List<GameObject>> _unusedSpotsPerZone = new List<List<GameObject>>();
    private readonly Dictionary<Insect, int> _insectToZoneIndex = new Dictionary<Insect, int>();

    private void Start()
    {
        ActivateRandomSpots();
    }

    private void OnDestroy()
    {
        UnsubscribeAll();
    }

    public void ActivateRandomSpots()
    {
        UnsubscribeAll();
        _activeSpotsPerZone.Clear();
        _unusedSpotsPerZone.Clear();

        for (int z = 0; z < zoneSpots.Count; z++)
        {
            ZoneSpots zone = zoneSpots[z];
            HashSet<GameObject> activeSet = new HashSet<GameObject>();
            List<GameObject> unusedList = new List<GameObject>();

            if (zone.spots != null && zone.spots.Count > 0)
            {
                int targetCount = Mathf.Clamp(zone.spotToSpawnAtStart, 0, zone.spots.Count);

                List<GameObject> shuffled = new List<GameObject>(zone.spots);
                Shuffle(shuffled);

                for (int i = 0; i < shuffled.Count; i++)
                {
                    GameObject spot = shuffled[i];
                    if (spot == null)
                        continue;

                    if (i < targetCount)
                    {
                        ActivateSpot(z, spot, activeSet);
                    }
                    else
                    {
                        spot.SetActive(false);
                        unusedList.Add(spot);
                    }
                }
            }

            _activeSpotsPerZone.Add(activeSet);
            _unusedSpotsPerZone.Add(unusedList);
        }
    }

    private void ActivateSpot(int zoneIndex, GameObject spot, HashSet<GameObject> activeSet)
    {
        spot.SetActive(true);
        activeSet.Add(spot);

        if (spot.TryGetComponent(out Insect insect))
        {
            _insectToZoneIndex[insect] = zoneIndex;
            insect.OnDestroyed += HandleInsectDestroyed;
        }
    }

    private void HandleInsectDestroyed(Insect insect)
    {
        if (insect == null)
            return;

        insect.OnDestroyed -= HandleInsectDestroyed;

        if (!_insectToZoneIndex.TryGetValue(insect, out int zoneIndex))
            return;

        _insectToZoneIndex.Remove(insect);

        GameObject deadSpot = insect.gameObject;
        HashSet<GameObject> activeSet = _activeSpotsPerZone[zoneIndex];
        List<GameObject> unusedList = _unusedSpotsPerZone[zoneIndex];

        activeSet.Remove(deadSpot);
        ActivateRandomUnusedSpot(zoneIndex, activeSet, unusedList);
    }

    private void ActivateRandomUnusedSpot(int zoneIndex, HashSet<GameObject> activeSet, List<GameObject> unusedList)
    {
        for (int i = unusedList.Count - 1; i >= 0; i--)
        {
            if (unusedList[i] == null)
                unusedList.RemoveAt(i);
        }

        if (unusedList.Count == 0)
            return;

        int randomIndex = UnityEngine.Random.Range(0, unusedList.Count);
        GameObject replacement = unusedList[randomIndex];
        unusedList.RemoveAt(randomIndex);

        ActivateSpot(zoneIndex, replacement, activeSet);
    }

    private void UnsubscribeAll()
    {
        foreach (var pair in _insectToZoneIndex)
        {
            if (pair.Key != null)
                pair.Key.OnDestroyed -= HandleInsectDestroyed;
        }
        _insectToZoneIndex.Clear();
    }

    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}