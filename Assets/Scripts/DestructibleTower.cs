using UnityEngine;

// AeroPlus: Mekatronik Parçalanma ve Ses Entegrasyonu
// V2.4: Kule yýkýldýðýnda rastgele patlama/kýrýlma sesleri çalar.
public class DestructibleTower : MonoBehaviour
{
    [Header("Yýkým Ayarlarý")]
    public float breakForceThreshold = 10f;    // Yýkým için gereken minimum hýz
    public float explosionForce = 25f;         // Parçalarýn daðýlma þiddeti
    public float explosionRadius = 12f;        // Daðýlma alaný yarýçapý

    [Header("Yýkým Sesleri (Audio)")]
    public AudioClip[] breakSounds;            // Yýkým anýnda çalacak sesler havuzu
    [Range(0, 1)] public float volume = 0.8f;  // Ses seviyesi

    [Header("Parça Fizik Ayarlarý")]
    public float fragmentMass = 1.2f;          // Saçýlan her bir parçanýn aðýrlýðý
    public float upwardsModifier = 2.0f;       // Parçalarý havaya doðru fýrlatma etkisi

    private bool isBroken = false;

    private void OnCollisionEnter(Collision collision)
    {
        if (isBroken) return;

        // Çarpan obje "Player" etiketine sahipse ve hýzý yeterliyse yýkýmý baþlat
        if (collision.gameObject.CompareTag("Player"))
        {
            float impactVelocity = collision.relativeVelocity.magnitude;

            if (impactVelocity > breakForceThreshold)
            {
                // Çarpma noktasýný alarak parçalanmayý baþlat
                BreakIntoPieces(collision.contacts[0].point);
            }
        }
    }

    public void BreakIntoPieces(Vector3 hitPoint)
    {
        if (isBroken) return;
        isBroken = true;

        // 1. ADIM: Yýkým sesini çal
        PlayRandomBreakSound(hitPoint);

        Debug.Log("<color=red>KULE PARÇALARA AYRILDI!</color>");

        // Kulenin altýndaki tüm parçalarý bir diziye al
        Transform[] allPieces = transform.GetComponentsInChildren<Transform>();

        // Her bir alt objeyi tek tek serbest býrak
        foreach (Transform piece in allPieces)
        {
            if (piece == transform) continue;

            piece.gameObject.isStatic = false;
            piece.SetParent(null);

            Rigidbody rb = piece.gameObject.GetComponent<Rigidbody>();
            if (rb == null) rb = piece.gameObject.AddComponent<Rigidbody>();

            rb.isKinematic = false;
            rb.useGravity = true;
            rb.mass = fragmentMass;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            rb.AddExplosionForce(explosionForce, hitPoint, explosionRadius, upwardsModifier, ForceMode.Impulse);

            // Parçalarý bir süre sonra yok et
            Destroy(piece.gameObject, 10f);
        }

        // Ana objeyi sil
        Destroy(gameObject);
    }

    // Rastgele ses seçme ve çalma fonksiyonu
    private void PlayRandomBreakSound(Vector3 position)
    {
        if (breakSounds != null && breakSounds.Length > 0)
        {
            // Havuzdan rastgele bir ses seç
            AudioClip clip = breakSounds[Random.Range(0, breakSounds.Length)];

            // PlayClipAtPoint: Sesin çalmasý için dünyada geçici bir obje oluþturur.
            // Bu sayede kule yok olsa bile ses yarýda kesilmez.
            if (clip != null)
            {
                AudioSource.PlayClipAtPoint(clip, position, volume);
            }
        }
    }
}