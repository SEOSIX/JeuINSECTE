using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class UiOnTop : MonoBehaviour
{
    private void Awake()
    {
        foreach (var graphic in GetComponentsInChildren<Graphic>(true))
        {
            if (graphic is TMPro.TMP_Text) continue;
            var mat = new Material(graphic.defaultMaterial);
            mat.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
            graphic.material = mat;
        }
    }
}