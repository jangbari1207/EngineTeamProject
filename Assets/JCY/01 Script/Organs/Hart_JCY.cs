using UnityEngine;

public class Hart_JCY : IOrgansEffects_JCY
{
    public int currentDeformation;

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
        currentDeformation = Mathf.Clamp(degree, 0, MaxDegree);
        if (RenderCompo != null && RenderCompo.AniCompo != null)
            ApplyVisual();
    }
}
