using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MiniGameUI))]
public class MiniGameUiEditor : Editor
{
    private SerializedProperty miniGameType;
    private SerializedProperty catchType;

    private SerializedProperty tryCountTxt;
    private SerializedProperty insectIconRect;
    private SerializedProperty lineDrawer;
    private SerializedProperty drawingArea;
    private SerializedProperty canvas;
    private SerializedProperty loseInsectGo;

    private SerializedProperty hideSpot;
    private SerializedProperty sliderStamina;
    private SerializedProperty insectDetectRadius;
    private SerializedProperty netLineLength;
    private SerializedProperty netLineForwardOffset;
    private SerializedProperty flipDeadZone;
    private SerializedProperty swipeSprite;
    private SerializedProperty swipeTargetSprite;
    private SerializedProperty rotationOffset;
    private SerializedProperty rotationSmooth;
    
    private SerializedProperty netImage;
    private SerializedProperty netDuration;
    private SerializedProperty netWaitAfterAnim;
    private SerializedProperty netCurve;

    private SerializedProperty circleClosureThreshold;
    private SerializedProperty minCirclePoints;
    
    private SerializedProperty playAreaCenter;
    private SerializedProperty playAreaSize;
    private SerializedProperty playAreaGizmoColor;

    private SerializedProperty showGizmos;
    private SerializedProperty insectGizmoColor;
    private SerializedProperty lineGizmoColor;
    private SerializedProperty arrowGizmoColor;

    private void OnEnable()
    {
        miniGameType = serializedObject.FindProperty("miniGameType");
        catchType = serializedObject.FindProperty("catchType");

        tryCountTxt = serializedObject.FindProperty("tryCountTxt");
        insectIconRect = serializedObject.FindProperty("insectIconRect");
        lineDrawer = serializedObject.FindProperty("lineDrawer");
        drawingArea = serializedObject.FindProperty("drawingArea");
        canvas = serializedObject.FindProperty("canvas");
        loseInsectGo = serializedObject.FindProperty("loseInsectGo");
        hideSpot = serializedObject.FindProperty("hideSpot");
        sliderStamina = serializedObject.FindProperty("staminaPreview");

        netImage = serializedObject.FindProperty("netImage");
        netDuration = serializedObject.FindProperty("netDuration");
        netWaitAfterAnim = serializedObject.FindProperty("netWaitAfterAnim");
        netCurve = serializedObject.FindProperty("netCurve");

        flipDeadZone = serializedObject.FindProperty("flipDeadZone");
        swipeSprite = serializedObject.FindProperty("swipeSprite");
        swipeTargetSprite = serializedObject.FindProperty("swipeTargetSprite");
        rotationSmooth = serializedObject.FindProperty("rotationSmooth");
        rotationOffset = serializedObject.FindProperty("rotationOffset");

        netLineLength = serializedObject.FindProperty("netLineLength");
        netLineForwardOffset = serializedObject.FindProperty("netLineForwardOffset");
        insectDetectRadius = serializedObject.FindProperty("insectDetectRadius");

        circleClosureThreshold = serializedObject.FindProperty("circleClosureThreshold");
        minCirclePoints = serializedObject.FindProperty("minCirclePoints");
        
        playAreaCenter = serializedObject.FindProperty("playAreaCenter");
        playAreaSize = serializedObject.FindProperty("playAreaSize");
        playAreaGizmoColor = serializedObject.FindProperty("playAreaGizmoColor");

        showGizmos = serializedObject.FindProperty("showGizmos");
        insectGizmoColor = serializedObject.FindProperty("insectGizmoColor");
        lineGizmoColor = serializedObject.FindProperty("lineGizmoColor");
        arrowGizmoColor = serializedObject.FindProperty("arrowGizmoColor");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.LabelField("Insect Type", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(miniGameType, new GUIContent("Mini-Game Type"));
        EditorGUILayout.PropertyField(catchType, new GUIContent("Catch Type"));

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("References", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(tryCountTxt);
        EditorGUILayout.PropertyField(insectIconRect);
        EditorGUILayout.PropertyField(lineDrawer);
        EditorGUILayout.PropertyField(drawingArea);
        EditorGUILayout.PropertyField(canvas);
        EditorGUILayout.PropertyField(loseInsectGo);
        EditorGUILayout.PropertyField(sliderStamina);

        DrawPlayAreaFields();
        DrawMiniGameTypeFields();
        DrawCatchTypeFields();
        DrawGizmoFields();

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawMiniGameTypeFields()
    {
        if (IsEnum(miniGameType, nameof(InsectData.TypeMiniGame.Hider)))
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Hiding Spots (Hider)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Areas where the insect can hide. While it is inside one, the player cannot catch it.",
                MessageType.None);
            EditorGUILayout.PropertyField(hideSpot, true);

            if (hideSpot.arraySize == 0)
                EditorGUILayout.HelpBox("No hiding spot assigned: the insect will never hide.", MessageType.Warning);
        }
        else if (IsEnum(miniGameType, nameof(InsectData.TypeMiniGame.Line)))
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.PropertyField(hideSpot, true);
        }
        else if (IsEnum(miniGameType, nameof(InsectData.TypeMiniGame.Jumper)))
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Jumper", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Jumper type: the insect jumps like a grasshopper (side view). " +
                "Jump settings (force, gravity, wait time...) are on the JumpingInsect component.",
                MessageType.Info);

            if (((MiniGameUI)target).GetComponent<JumpingInsect>() == null)
                EditorGUILayout.HelpBox("No JumpingInsect component found on this GameObject.", MessageType.Warning);
        }
    }

    private void DrawCatchTypeFields()
    {
        if (IsEnum(catchType, nameof(InsectData.TypeCatch.Swipe)))
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.PropertyField(swipeSprite);
            EditorGUILayout.PropertyField(swipeTargetSprite);
            EditorGUILayout.PropertyField(rotationSmooth);
            EditorGUILayout.PropertyField(rotationOffset);
            EditorGUILayout.PropertyField(flipDeadZone);

            EditorGUILayout.Space(6);
            EditorGUILayout.PropertyField(netLineLength);
            EditorGUILayout.PropertyField(netLineForwardOffset);
            EditorGUILayout.PropertyField(insectDetectRadius);
        }
        else if (IsEnum(catchType, nameof(InsectData.TypeCatch.DrawCircle)))
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Circle Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(circleClosureThreshold);
            EditorGUILayout.PropertyField(minCirclePoints);

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Net Animation", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(netImage);
            EditorGUILayout.PropertyField(netDuration);
            EditorGUILayout.PropertyField(netWaitAfterAnim);
            EditorGUILayout.PropertyField(netCurve);

            if (netImage.objectReferenceValue == null)
                EditorGUILayout.HelpBox("No net image assigned: the catch animation will throw an error.", MessageType.Warning);
        }
    }
    
    private void DrawPlayAreaFields()
    {
        EditorGUILayout.Space(6);
        EditorGUILayout.PropertyField(playAreaCenter, new GUIContent("Center"));
        EditorGUILayout.PropertyField(playAreaSize, new GUIContent("Size"));

        // Évite une taille nulle ou négative
        Vector2 size = playAreaSize.vector2Value;
        if (size.x < 10f || size.y < 10f)
            playAreaSize.vector2Value = Vector2.Max(size, Vector2.one * 10f);

        if (GUILayout.Button("Adapter à la racine"))
        {
            if (((MiniGameUI)target).transform is RectTransform root)
            {
                playAreaCenter.vector2Value = Vector2.zero;
                playAreaSize.vector2Value = root.rect.size;
            }
        }
    }

    private void DrawGizmoFields()
    {
        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Gizmos", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(showGizmos);

        if (showGizmos.boolValue)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(playAreaGizmoColor, new GUIContent("MiniGame Area Color"));
            EditorGUILayout.PropertyField(insectGizmoColor);
            EditorGUILayout.PropertyField(lineGizmoColor);
            EditorGUILayout.PropertyField(arrowGizmoColor);
            EditorGUI.indentLevel--;
        }
    }

    private static bool IsEnum(SerializedProperty property, string valueName)
    {
        int index = property.enumValueIndex;
        return index >= 0 && index < property.enumNames.Length && property.enumNames[index] == valueName;
    }
}