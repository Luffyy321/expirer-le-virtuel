using UnityEngine;

public class TorchController : MonoBehaviour
{
    public ParticleSystem flameEffect;
    public Light torchLight;
    bool isLit = false;

    public void Ignite()
    {
        if (isLit) return; // deja allumee : on ne relance pas

        isLit = true;
        flameEffect.Play();
        torchLight.enabled = true;
    }
}