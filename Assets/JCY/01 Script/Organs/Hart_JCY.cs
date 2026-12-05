using UnityEngine;

public class Hart_JCY : IOrgansEffects_JCY
{
    public int currentDeformation; // 0(기본) / 1 / 2(최종)

    public override int CurrentDegree => currentDeformation;

    public override void Awake()
    {
        base.Awake();
        currentDeformation = 0;
    }

    public override void OragonDamage()
    {
        
    }

    public override void OragonHealth()
    {
        
    }

    public override void Deformation(int amount)
    {
        // 이미 최고 단계에서 또 쓰면 기력 페널티
        if (currentDeformation >= MaxDegree)
        {
            ApplyOverusePenalty();
            return;
        }

        currentDeformation += 1;
        Debug.Log("심장 변형");
        Debug.Log("현재 심장 변형도:" + currentDeformation);
        ApplyVisual();
    }

    private void ApplyVisual()
    {
        RenderCompo.SetHash(currentDeformation);
        if (currentDeformation >= MaxDegree)
        {
            RenderCompo.Renderer.color = Color.black;
            return;
        }
        if (currentDeformation > 0)
        {
            RenderCompo.Renderer.color = Color.red;
        }
    }

    protected override void RestoreDegree(int degree)
    {
        // 불러오기는 씬을 새로 로드한 뒤라 색은 처음 상태 → 변형 결과만 다시 적용
        currentDeformation = Mathf.Clamp(degree, 0, MaxDegree);
        if (RenderCompo != null && RenderCompo.AniCompo != null)
            ApplyVisual();
    }
}
