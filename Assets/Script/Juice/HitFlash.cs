using System.Collections.Generic;
using UnityEngine;

// Оқ тигенде монстр бір сәт ақ болып жарқ етеді.
// Материалы HitFlashLit шейдерінде, біз тек _FlashAmount мәнін өзгертеміз.
[DisallowMultipleComponent]
public class HitFlash : MonoBehaviour
{
    static readonly int FlashAmount = Shader.PropertyToID("_FlashAmount");

    Renderer[] rends;
    MaterialPropertyBlock block;
    float timeLeft, duration;

    void Awake()
    {
        // тек _FlashAmount бар материалдарды аламыз
        List<Renderer> list = new List<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty(FlashAmount)) list.Add(r);

        rends = list.ToArray();
        block = new MaterialPropertyBlock();
        enabled = false;
    }

    public void Flash()
    {
        if (!Juice.Enabled || rends.Length == 0) return;

        JuiceConfig cfg = JuiceConfig.Get();
        duration = cfg != null ? cfg.flashTime : 0.1f;
        timeLeft = duration;
        Apply(1f);
        enabled = true;
    }

    void Update()
    {
        timeLeft -= Time.unscaledDeltaTime;
        float k = duration > 0f ? Mathf.Clamp01(timeLeft / duration) : 0f;
        Apply(k * k);
        if (timeLeft <= 0f) enabled = false;
    }

    void OnDisable()
    {
        if (rends != null) Apply(0f);
    }

    void Apply(float amount)
    {
        foreach (Renderer r in rends)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetFloat(FlashAmount, amount);
            r.SetPropertyBlock(block);
        }
    }
}
