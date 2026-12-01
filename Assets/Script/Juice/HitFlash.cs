using UnityEngine;

// White hit flash on a monster. Its materials use the HitFlashLit Shader Graph
// (Assets/Shaders/HitFlashLit.shadergraph), which mixes Base Color towards Flash Color by _FlashAmount
// and adds the same color to Emission, so Bloom makes the hit glow.
// _FlashAmount is set with a MaterialPropertyBlock: no new material per hit, nothing to clean up.
[DisallowMultipleComponent]
public class HitFlash : MonoBehaviour
{
    static readonly int FlashAmount = Shader.PropertyToID("_FlashAmount");

    Renderer[] rends;
    MaterialPropertyBlock block;
    float timeLeft, duration;

    void Awake()
    {
        // only renderers whose shader has _FlashAmount (skips the state label, aim lines...)
        var list = new System.Collections.Generic.List<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty(FlashAmount)) list.Add(r);
        rends = list.ToArray();
        block = new MaterialPropertyBlock();
        enabled = false;                          // Update runs only while a flash fades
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
        timeLeft -= Time.unscaledDeltaTime;       // real time: the flash is seen during the hit stop too
        float k = duration > 0f ? Mathf.Clamp01(timeLeft / duration) : 0f;
        Apply(k * k);                             // fast fall-off: a "pop", not a fade
        if (timeLeft <= 0f) enabled = false;
    }

    void OnDisable() { if (rends != null) Apply(0f); }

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
