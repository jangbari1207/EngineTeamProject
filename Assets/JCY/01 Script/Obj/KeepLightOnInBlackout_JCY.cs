using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 이 컴포넌트를 붙인 오브젝트(와 그 자식)의 Light2D 는 암전 연출에서 끄지 않는다.
/// (청소도구 암전 QuestMaidDarknessSequence_JCY, 집사 사망 컷신 ButlerDeathCutscene_JCY)
/// 이름이 LampDesk 인 오브젝트는 붙이지 않아도 자동으로 켜 둔다.
/// </summary>
[DisallowMultipleComponent]
public class KeepLightOnInBlackout_JCY : MonoBehaviour
{
    // 컴포넌트를 안 붙여도 켜 둘 오브젝트 이름
    private static readonly string[] AlwaysKeepNames = { "LampDesk" };

    /// <summary>암전 때 이 빛을 켜 둬야 하면 true</summary>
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
