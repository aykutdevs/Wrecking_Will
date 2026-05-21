using UnityEngine;

// AeroPlus: Mekatronik Yýkým ve Renkli Parçalama Sistemi
public class DestructibleObject : MonoBehaviour
{
    [Header("Yýkým Ayarlarý")]
    public GameObject brokenPrefab;
    public float breakForceThreshold = 6f;
    public float fragmentLifetime = 4f;

    [Header("Görsel (Toy-Box) Ayarlarý")]
    public bool randomizeColors = true;   // Parçalar görseldeki gibi farklý renklerde olsun mu?
    public Color[] possibleColors = { Color.red, Color.blue, Color.yellow, Color.green, Color.magenta };

    private bool isBroken = false;

    private void OnCollisionEnter(Collision collision)
    {
        if (isBroken) return;

        if (collision.relativeVelocity.magnitude > breakForceThreshold)
        {
            // AeroGrapple'dan baðýmsýz çarpmalar için varsayýlan deðerler
            Break(collision.contacts[0].point, 20f, 5f);
        }
    }

    public void Break(Vector3 hitPoint, float force, float radius)
    {
        if (isBroken) return;
        isBroken = true;

        if (brokenPrefab != null)
        {
            GameObject fragments = Instantiate(brokenPrefab, transform.position, transform.rotation);

            // Tüm parçalarý tara
            Rigidbody[] fragmentRbs = fragments.GetComponentsInChildren<Rigidbody>();

            foreach (Rigidbody rb in fragmentRbs)
            {
                // 1. RENKLENDÝRME (Görseldeki LEGO havasý için)
                if (randomizeColors)
                {
                    Renderer rend = rb.GetComponent<Renderer>();
                    if (rend != null)
                    {
                        rend.material.color = possibleColors[Random.Range(0, possibleColors.Length)];
                    }
                }

                // 2. SAVURMA (Daha güçlü ve yukarý doðru patlama)
                // upwardsModifier (3. parametre): Parçalarýn havaya doðru fýrlamasýný saðlar.
                rb.AddExplosionForce(force, hitPoint, radius, 2f, ForceMode.Impulse);
            }

            Destroy(fragments, fragmentLifetime);
        }

        Destroy(gameObject);
    }
}