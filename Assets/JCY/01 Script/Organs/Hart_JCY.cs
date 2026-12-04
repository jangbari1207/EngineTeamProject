using UnityEngine;

public class Hart_JCY : IOrgansEffects_JCY
{
    public int currentDeformation; 
    [SerializeField , Min(1)] private int maxDeformation;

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
            ApplyOverusePenalty();

        currentDeformation += 1;
        Debug.Log("심장 변형");
        Debug.Log("현재 심장 변형도:" + currentDeformation);
        ApplyVisual();
    }

    private void ApplyVisual()
    {
        RenderCompo.SetHash(currentDeformation);
        if (currentDeformation >= maxDeformation)
        {
            RenderCompo.Renderer.color = Color.black;
            return;
        }
        if (currentDeformation > maxDeformation / 2f)
        {
            RenderCompo.Renderer.color = Color.red;
        }
    }

    protected override void RestoreDegree(int degree)
    {
        // 불러오기는 씬을 새로 로드한 뒤라 색은 처음 상태 → 변형 결과만 다시 적용
        currentDeformation = degree;
        if (RenderCompo != null && RenderCompo.AniCompo != null)
            ApplyVisual();
    }
}
