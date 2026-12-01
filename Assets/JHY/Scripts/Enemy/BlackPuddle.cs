using UnityEngine;

public class BlackPuddle : MonoBehaviour, IObject_JCY
{
    public void Interaction(PlayerInterecttion_JCY player, FadePanel_JCY fadePanelJcy = null)
    {
        IOrgansEffects_JCY target = FindMostDeformedOrgan();
        if (target == null)
        {
            Debug.Log("[BlackPuddle] 치유할 변형이 없음");
            return;     
        }

        target.Deformation(-1);
        Debug.Log("[BlackPuddle] " + target.name + " 변형 1단계 치유 → 현재 " + target.CurrentDegree + "단계");
        Destroy(gameObject);
    }

    private IOrgansEffects_JCY FindMostDeformedOrgan()
    {
        IOrgansEffects_JCY best = null;
        foreach (IOrgansEffects_JCY organ in FindObjectsByType<IOrgansEffects_JCY>(FindObjectsSortMode.None))
        {
            if (organ is Hart_JCY) continue;  
            if (organ.CurrentDegree <= 0) continue;
            if (best == null || organ.CurrentDegree > best.CurrentDegree) best = organ;
        }
        return best;
    }
}
