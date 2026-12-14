using UnityEngine;

// MIX: a generous trigger around an ingredient (e.g. the stove fire). Drop something into it and the Combiner checks the recipe,
// so children don't have to hit the exact collider.
[RequireComponent(typeof(Collider))]
public class LunaMixZone : MonoBehaviour
{
    public GrabbableWord owner;

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        if (!owner) owner = GetComponentInParent<GrabbableWord>();
    }

    void OnTriggerStay(Collider other)
    {
        if (!owner || !Combiner.Instance) return;
        GrabbableWord w = other.GetComponentInParent<GrabbableWord>();
        if (!w || w == owner || w.IsGrabbed || w.IsReturning) return;
        Combiner.Instance.TryCombine(owner, w);
    }
}
