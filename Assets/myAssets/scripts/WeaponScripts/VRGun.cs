
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class VRGun : MonoBehaviour
{
    public GameObject bulletPrefab;
    public Transform muzzle;
    public float bulletSpeed = 100f;
    private XRGrabInteractable grab;
    [SerializeField] private UIUpdater updater;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
    }

    void OnEnable()
    {
        grab.activated.AddListener(Shoot);
        grab.selectEntered.AddListener(OnGrab);
        grab.selectExited.AddListener(OnRelease);
    }

    void OnDisable()
    {
        grab.activated.RemoveListener(Shoot);
        grab.selectEntered.RemoveListener(OnGrab);
        grab.selectExited.RemoveListener(OnRelease);
    }

    private void OnGrab(SelectEnterEventArgs args)
    {
        SFXManager.Play3D(SFXTipo.AgarrarArma, transform.position, 0.85f);
    }

    private void OnRelease(SelectExitEventArgs args)
    {
        SFXManager.Play3D(SFXTipo.SoltarArma, transform.position, 0.7f);
    }
    
    public void Shoot(ActivateEventArgs args)
    {

        if (bulletPrefab == null || muzzle == null)
            return;
        if(StatsManager.Instance.bulletActual > 0)
        {
            Vector3 extraRotation = new Vector3(270f, 0f, 0f);
            Quaternion rotation = Quaternion.Euler(extraRotation) * muzzle.rotation;
            GameObject bullet = Instantiate(
                bulletPrefab,
                muzzle.position,
                rotation
            );

            Rigidbody rb = bullet.GetComponent<Rigidbody>();

            if (rb != null)
                rb.linearVelocity = muzzle.forward * bulletSpeed;
            Destroy(bullet, 5f);
            bool esRifle = gameObject.name.ToLower().Contains("barrett") || gameObject.name.ToLower().Contains("rifle");
            SFXManager.Play3D(esRifle ? SFXTipo.DisparoRifle : SFXTipo.DisparoPistola, muzzle.position, 0.9f);
            StatsManager.Instance.ChangeBulletAmount(-1);
            updater.UpdateMunicion(StatsManager.Instance.bulletActual, StatsManager.Instance.bulletMax);
        }
    }

}
