using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "Insect", menuName = "Data/Insect Data")]
public class InsectData : ScriptableObject
{
    public enum TypeCatch
    {
        Swipe,
        DrawCircle
    }

    public enum TypeMiniGame
    {
        Hider,
        Line,
        Jumper,
        Block,
        Flying
    }
    
    [Header("Infos générales")]
    public string insectName;
    [TextArea(3, 5)] public List<string> insectDescription;
    public Sprite insectTypeIcon;
    public Sprite insectIcon;
    public GameObject insectPrefab;
    public int catchCount;
    public bool isUnlocked;
    public int coinValueOnResell = 5;
    
    
    [Header("CatchMiniGame")]
    public GameObject catchMiniGamePrefabUI;
    public float bugSpeed;
    public int tryCount;
    public TypeCatch typeCatch;
    public TypeMiniGame typeMiniGame;
    
    public InsectHideData insectHideData;
    public InsectBlockingData insectBlockingData;
    public InsectFlyData insectFlyData;
}

[Serializable]
public class InsectHideData
{
    [Range(0f, 1f)] public float changeDirectionPercentage;
    public float hideTime;
    public float hideChance;

    [Header("Organic moves")]
    public float organicVariation = 0.5f;
    [Tooltip("Zigzag oscillation speed")]
    public float zigzagFrequency = 3f;
    [Tooltip("Zigzag amplitude in degrees")]
    public float zigzagAmplitude = 25f;
    [Tooltip("Zigzag amplitude multiplier while the insect is heading to a hiding spot")]
    [Range(0f, 1f)] public float hideZigzagFactor = 0.3f;
    [Tooltip("Speed curve played in a loop (X = 0..1 over speedCycleDuration)")]
    public AnimationCurve speedVariations = AnimationCurve.Linear(0f, 1f, 1f, 1f);
    public float speedCycleDuration = 2f;

    [Header("Turning")]
    [Tooltip("Turn speed (degrees/s) toward the new direction")]
    public float turnSpeed = 180f;

    [Header("Visual rotation")]
    public bool rotateToDirection = true;
    public float rotationOffset = 0f;
    public float rotationSpeed = 8f;
}

[Serializable]
public class InsectFlyData
{
    [Header("Direcion variation")]
    public Vector2 directionChangeInterval = new Vector2(0.8f, 2.5f);
    public float maxTurnAngle = 120f;// écart max d'un nouveau cap par rapport au cap actuel
    public float turnSpeed = 180f;
    public float screenMargin = 80f;// marge avant de revenir vers le centre

    [Header("Pauses")]
    public Vector2 pauseIntervalRange = new Vector2(1.5f, 3.5f);
    public Vector2 pauseDurationRange = new Vector2(0.4f, 1.0f);
}

[Serializable]
public class InsectBlockingData
{
    [Header("MiniGameBlocking")]
    public float rayDistance = 80f;
    public float bounceConeAngle = 45f;
    public float staminaInsect = 7f;
    public AnimationCurve speedVariations;

    [Header("Smooth ZigZag Settings")]
    public float zigzagAmplitude = 22f;
    public float zigzagFrequency = 3f;
    public float organicVariation = 0.35f;

    [Header("Rotation Settings")]
    public float rotationOffset = -90f;
    public float rotationSpeed = 12f;
}
