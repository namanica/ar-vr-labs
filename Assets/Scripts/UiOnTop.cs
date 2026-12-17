using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Робить World Space UI (картки, тости) видимим поверх усієї геометрії:
// стіни й меблі більше не перекривають його, з якого боку не дивись.
// Використовується лише для неінтерактивних підказок, бо поверх них не видно рук.
public static class UiOnTop
{
    // Властивість UI-шейдерів Unity і TextMeshPro, яка задає перевірку глибини.
    private const string ZTestProperty = "unity_GUIZTestMode";

    public static void Apply(GameObject root)
    {
        foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(true))
        {
            Material onTop = new Material(graphic.materialForRendering);
            onTop.SetInt(ZTestProperty, (int)CompareFunction.Always);
            graphic.material = onTop;
        }
    }
}
