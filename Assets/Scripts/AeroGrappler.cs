using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

// AeroPlus: Stylized City & Atmospheric Juice
// V17.1: İndikatör Fix ve Atmosferik Hız Efektleri.
public class AeroGrapple : MonoBehaviour
{
    [Header("Hedefleme & Histerezis")]
    public LayerMask grappleLayer;
    public Transform cameraTransform;
    public float maxDistance = 150f;
    public float targetAssistRadius = 1.0f;
    public float loseTargetModifier = 3.0f;

    [Header("Arka Plan Müziği (BGM)")]
    public AudioSource bgmSource;
    public AudioClip backgroundMusic;
    [Range(0, 1)] public float bgmVolume = 0.5f;

    [Header("Ses Efektleri Havuzu (SFX Pool)")]
    public AudioSource sfxSource;
    public AudioClip[] shootSounds;
    public AudioClip[] impactSounds;
    public AudioClip[] releaseSounds;
    [Range(0, 1)] public float sfxVolume = 0.7f;

    [Header("Görsel & UI")]
    public Image reticle;
    public GameObject impactIndicator;  // Sarı top / Hedef göstergesi
    public Text pointsText;
    public float hitShakeMagnitude = 0.45f;
    public float hitShakeDuration = 0.2f;

    [Header("3D Zincir (Mesh Chain) Ayarları")]
    public GameObject chainLinkPrefab;
    public float linkSize = 0.45f;
    public float linkScale = 0.12f;
    public float ropeThrowSpeed = 180f;
    public float spinSpeed = 250f;
    public float waveAmplitude = 0.2f;

    [Header("Mekatronik Fizik")]
    public float pullForce = 900f;
    public float verticalBoost = 50f;
    public float releaseImpulse = 30f;

    [Header("Atmosferik Hız Efekti")]
    public float minFOV = 60f;
    public float maxFOV = 85f;
    public float speedSensitivity = 0.05f;

    private Vector3 grapplePoint;
    private SpringJoint joint;
    private Rigidbody rb;
    private Camera mainCam;
    private bool isGrappling = false;
    private bool isAttached = false;
    private bool hasLockedTarget = false;
    private float currentRopeLength = 0f;
    private List<GameObject> spawnedLinks = new List<GameObject>();
    private Transform linkContainer;
    private float animationProgress = 0f;
    private int score = 0;

    void Awake()
    {
        Debug.Log("<color=cyan>AeroPlus V17.1:</color> İndikatör Sistemi Onarıldı.");
        rb = GetComponent<Rigidbody>();
        mainCam = cameraTransform.GetComponent<Camera>();

        SetupAudioSources();
        StartBackgroundMusic();

        // Başlangıçta indikatörü gizle
        if (impactIndicator != null) impactIndicator.SetActive(false);

        linkContainer = new GameObject("ChainContainer").transform;
    }

    void Update()
    {
        CheckTargeting();
        HandleDynamicFOV();

        if (Input.GetKeyDown(KeyCode.Space)) StartGrapple();
        if (Input.GetKeyUp(KeyCode.Space)) StopGrapple();

        if (pointsText != null) pointsText.text = "POINTS: " + score.ToString("N0");
    }

    void HandleDynamicFOV()
    {
        if (mainCam == null) return;
        float targetFOV = Mathf.Lerp(minFOV, maxFOV, rb.velocity.magnitude * speedSensitivity);
        mainCam.fieldOfView = Mathf.Lerp(mainCam.fieldOfView, targetFOV, Time.deltaTime * 5f);
    }

    void FixedUpdate()
    {
        if (isGrappling && joint != null && isAttached)
        {
            ApplyForces();
        }
    }

    void LateUpdate()
    {
        if (isGrappling) UpdateChainVisuals();
    }

    void UpdateChainVisuals()
    {
        Vector3 startPos = transform.position;
        float totalDist = Vector3.Distance(startPos, grapplePoint);

        currentRopeLength = Mathf.MoveTowards(currentRopeLength, totalDist, Time.deltaTime * ropeThrowSpeed);
        Vector3 currentEndPos = startPos + (grapplePoint - startPos).normalized * currentRopeLength;

        if (!isAttached && currentRopeLength >= totalDist * 0.95f)
        {
            isAttached = true;
            score += 100;
            PlayRandomSoundFromPool(impactSounds, 1f);
            StartCoroutine(ShakeCamera(hitShakeMagnitude, hitShakeDuration));
        }

        int linksNeeded = Mathf.FloorToInt(currentRopeLength / linkSize);
        ManagePool(linksNeeded);

        Vector3 direction = (grapplePoint - startPos).normalized;
        animationProgress += Time.deltaTime * 12f;

        for (int i = 0; i < spawnedLinks.Count; i++)
        {
            float delta = (float)i / (linksNeeded > 0 ? linksNeeded : 1);
            Vector3 pos = Vector3.Lerp(startPos, currentEndPos, delta);

            if (delta > 0 && delta < 1)
            {
                float wave = Mathf.Sin(delta * 4f * Mathf.PI + animationProgress);
                float damping = Mathf.Sin(delta * Mathf.PI);
                float spin = Time.time * spinSpeed + (delta * 180f);
                Vector3 offset = (Quaternion.AngleAxis(spin, direction) * Vector3.up) * (wave * waveAmplitude * damping);
                pos += offset;
            }

            spawnedLinks[i].transform.position = pos;
            spawnedLinks[i].transform.localScale = Vector3.one * linkScale;
            spawnedLinks[i].transform.forward = direction;
            spawnedLinks[i].transform.Rotate(direction, i * 90f, Space.World);
        }
    }

    void PlayRandomSoundFromPool(AudioClip[] pool, float pitchRange)
    {
        if (sfxSource != null && pool != null && pool.Length > 0)
        {
            AudioClip randomClip = pool[Random.Range(0, pool.Length)];
            if (randomClip != null)
            {
                sfxSource.pitch = Random.Range(1f - (pitchRange * 0.1f), 1f + (pitchRange * 0.1f));
                sfxSource.PlayOneShot(randomClip, sfxVolume);
            }
        }
    }

    void ApplyForces()
    {
        Vector3 direction = (grapplePoint - transform.position).normalized;
        rb.AddForce(direction * pullForce + Vector3.up * verticalBoost, ForceMode.Acceleration);

        if (Input.GetKey(KeyCode.W)) joint.maxDistance = Mathf.MoveTowards(joint.maxDistance, 1f, Time.fixedDeltaTime * 30f);
        if (Input.GetKey(KeyCode.S)) joint.maxDistance = Mathf.MoveTowards(joint.maxDistance, maxDistance, Time.fixedDeltaTime * 30f);
    }

    // --- İndikatör Fix Alanı ---
    void CheckTargeting()
    {
        RaycastHit hit;
        float tol = hasLockedTarget ? targetAssistRadius * loseTargetModifier : targetAssistRadius;

        // SphereCast ile tarama yap
        bool hasHit = Physics.SphereCast(cameraTransform.position, tol, cameraTransform.forward, out hit, maxDistance, grappleLayer);

        if (hasHit)
        {
            hasLockedTarget = true;
            if (reticle != null) reticle.color = Color.cyan;

            if (impactIndicator != null)
            {
                impactIndicator.SetActive(true);
                // hit.point binanın tam yüzeyidir. 0.1f ekleyerek binanın içine girmesini önlüyoruz.
                impactIndicator.transform.position = hit.point + (hit.normal * 0.15f);
                // İndikatörün yüzeye paralel durmasını sağlar
                impactIndicator.transform.forward = hit.normal;
            }
        }
        else
        {
            hasLockedTarget = false;
            if (reticle != null) reticle.color = Color.white;
            if (impactIndicator != null) impactIndicator.SetActive(false);
        }
    }

    void SetupAudioSources()
    {
        if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
        if (bgmSource == null) bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
    }

    void StartBackgroundMusic()
    {
        if (bgmSource != null && backgroundMusic != null)
        {
            bgmSource.clip = backgroundMusic;
            bgmSource.volume = bgmVolume;
            bgmSource.Play();
        }
    }

    void StartGrapple()
    {
        RaycastHit hit;
        if (Physics.SphereCast(cameraTransform.position, targetAssistRadius, cameraTransform.forward, out hit, maxDistance, grappleLayer))
        {
            isGrappling = true;
            isAttached = false;
            grapplePoint = hit.point;
            currentRopeLength = 0f;
            PlayRandomSoundFromPool(shootSounds, 1.5f);

            joint = gameObject.AddComponent<SpringJoint>();
            joint.autoConfigureConnectedAnchor = false;
            joint.connectedAnchor = grapplePoint;
            joint.spring = 65f;
            joint.damper = 25f;
            joint.massScale = 5f;
            StartCoroutine(ShakeCamera(hitShakeMagnitude * 0.3f, 0.05f));
        }
    }

    void StopGrapple()
    {
        if (isGrappling) PlayRandomSoundFromPool(releaseSounds, 1f);
        isGrappling = false;
        isAttached = false;
        if (joint != null)
        {
            rb.AddForce(cameraTransform.forward * releaseImpulse, ForceMode.VelocityChange);
            Destroy(joint);
        }
        foreach (var link in spawnedLinks) Destroy(link);
        spawnedLinks.Clear();
    }

    void ManagePool(int count)
    {
        while (spawnedLinks.Count < count)
        {
            GameObject link = chainLinkPrefab != null ? Instantiate(chainLinkPrefab, linkContainer) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            if (link.GetComponent<Collider>()) Destroy(link.GetComponent<Collider>());
            spawnedLinks.Add(link);
        }
        while (spawnedLinks.Count > count)
        {
            Destroy(spawnedLinks[spawnedLinks.Count - 1]);
            spawnedLinks.RemoveAt(spawnedLinks.Count - 1);
        }
    }

    IEnumerator ShakeCamera(float magnitude, float duration)
    {
        Vector3 originalPos = cameraTransform.localPosition;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float mag = Mathf.Lerp(magnitude, 0, elapsed / duration);
            cameraTransform.localPosition = originalPos + Random.insideUnitSphere * mag;
            elapsed += Time.deltaTime;
            yield return null;
        }
        cameraTransform.localPosition = originalPos;
    }
}