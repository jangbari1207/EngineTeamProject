using UnityEngine;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
public class KeepLightOnInBlackout_JCY : MonoBehaviour
{
    private static readonly string[] AlwaysKeepNames = { "LampDesk" };

    public static bool ShouldKeepOn(Light2D sceneLight)
    {
        if (sceneLight == null)
            return false;

        if (sceneLight.GetComponentInParent<KeepLightOnInBlackout_JCY>(true) != null)
            return true;

        for (Transform t = sceneLight.transform; t != null; t = t.parent)
        {
            foreach (string keepName in AlwaysKeepNames)
                if (t.name == keepName)
                    return true;
        }
        return false;
    }
}
