
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using System.Collections;

public class GrenadeThrow : MonoBehaviour
{
    public float throwSpeed = 8f;

    private XRGrabInteractable grab;
    private Rigidbody rb;
    private bool launched;

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
    }

    private void OnEnable()
    {
        grab.activated.AddListener(ThrowGrenade);
    }

    private void OnDisable()
    {
        grab.activated.RemoveListener(ThrowGrenade);
    }

    private void ThrowGrenade(ActivateEventArgs args)
    {
        if (launched || !grab.isSelected)
            return;

        var hand = args.interactorObject as IXRSelectInteractor;

        if (hand == null)
            return;

        launched = true;

        Vector3 direction = hand.transform.forward;

        grab.throwOnDetach = false;
        grab.interactionManager.SelectExit(hand, grab);
        grab.enabled = false;

        StartCoroutine(Launch(direction));
    }

    private IEnumerator Launch(Vector3 direction)
    {
        yield return null;

        rb.isKinematic = false;
        rb.useGravity = true;
        rb.linearVelocity = direction * throwSpeed;
    }
}
