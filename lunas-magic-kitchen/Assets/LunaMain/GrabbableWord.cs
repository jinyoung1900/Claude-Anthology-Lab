using System.Collections;
using UnityEngine;

public class GrabbableWord : Interactive
{
    public static GrabbableWord CurrentlyHeld { get; private set; }

    [Header("Word Info")]
    public string wordId = "apple";
    public string placeTargetTag = "basket";
    [Tooltip("Off = can be looked at and mixed with, but not picked up (e.g. the stove fire).")]
    public bool canGrab = true;
    [Tooltip("When used up in a combo, pop back in at the start position after a moment.")]
    public bool respawnWhenUsed = false;
    [Tooltip("Extra turn (degrees) while held, e.g. 180 so an animal faces you instead of showing its back.")]
    public float heldYawOffset = 0f;

    public bool IsGrabbed => isGrabbed;

    // Optional: return true to handle the "drop" press yourself (e.g. snap above the fire, or teleport).
    public static System.Func<GrabbableWord, bool> DropOverride;
    // Fired when the object is pressed to pick it up (or pressed while it can't be picked up, e.g. the fire).
    public static event System.Action<GrabbableWord> Pressed;
    public bool IsReturning => isReturning;

    [Header("Carry Settings")]
    [SerializeField] private float carryDistance = 1.3f;
    [SerializeField] private float smoothSpeed = 12f;
    [SerializeField] private float returnSpeed = 3f;

    private Rigidbody myRb;
    private Transform mainCam;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private bool isGrabbed = false;
    private bool isReturning = false;

    private void Awake()
    {
        myRb = GetComponent<Rigidbody>();
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
    }

    private void Start()
    {
        if (Camera.main != null)
        {
            mainCam = Camera.main.transform;
        }
    }

    public new void Interact()
    {
        if (!isGrabbed) Pressed?.Invoke(this);
        if (!canGrab) return;
        if (!isGrabbed)
        {
            Grab();
        }
        else
        {
            if (DropOverride != null && DropOverride(this)) return;
            Drop();
        }
    }

    public void Grab()
    {
        if (mainCam == null && Camera.main != null)
        {
            mainCam = Camera.main.transform;
        }

        isGrabbed = true;
        CurrentlyHeld = this;

        if (myRb != null)
        {
            myRb.isKinematic = true;
            myRb.linearVelocity = Vector3.zero;
            myRb.angularVelocity = Vector3.zero;
        }

        Debug.Log($"[GrabbableWord] Grabbed {wordId}!");
    }

    public void Drop()
    {
        isGrabbed = false;
        if (CurrentlyHeld == this) CurrentlyHeld = null;

        if (myRb != null)
        {
            myRb.isKinematic = false;
            myRb.linearVelocity = Vector3.zero;
            myRb.angularVelocity = Vector3.zero;
        }

        Debug.Log($"[GrabbableWord] Dropped {wordId}!");
    }

    private void Update()
    {
        if (isGrabbed && mainCam != null)
        {
            // Follow gaze smoothly at comfortable carry distance
            Vector3 targetPos = mainCam.position + mainCam.forward * carryDistance;

            if (PlayArea.Instance != null)
            {
                targetPos = PlayArea.Instance.ClampPosition(targetPos);
            }

            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * smoothSpeed);
            Quaternion heldRot = mainCam.rotation * Quaternion.Euler(0f, heldYawOffset, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, heldRot, Time.deltaTime * smoothSpeed);
        }
    }

    private void FixedUpdate()
    {
        if (isReturning || isGrabbed || !canGrab) return; // things you can't carry (fire, the rainbow outside) stay put

        // Check if object fell through floor or escaped play area
        if (PlayArea.Instance != null)
        {
            if (PlayArea.Instance.HasFallen(transform.position) || !PlayArea.Instance.IsInside(transform.position))
            {
                ReturnToSpawn();
            }
        }
        else if (transform.position.y < -2f)
        {
            ReturnToSpawn();
        }
    }

    // Put it back at its start position right away (used when it respawns after a combo).
    public void ResetToSpawn()
    {
        StopAllCoroutines();
        isReturning = false;
        isGrabbed = false;
        if (CurrentlyHeld == this) CurrentlyHeld = null;
        transform.position = spawnPosition;
        transform.rotation = spawnRotation;
        if (myRb != null)
        {
            myRb.isKinematic = false;
            myRb.linearVelocity = Vector3.zero;
            myRb.angularVelocity = Vector3.zero;
        }
    }

    public void ReturnToSpawn()
    {
        if (isReturning) return;
        StartCoroutine(FloatBackToSpawn());
    }

    private IEnumerator FloatBackToSpawn()
    {
        isReturning = true;
        if (myRb != null)
        {
            myRb.isKinematic = true;
            myRb.linearVelocity = Vector3.zero;
            myRb.angularVelocity = Vector3.zero;
        }

        while (Vector3.Distance(transform.position, spawnPosition) > 0.05f)
        {
            transform.position = Vector3.MoveTowards(transform.position, spawnPosition, returnSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, spawnRotation, returnSpeed * Time.deltaTime);
            yield return null;
        }

        transform.position = spawnPosition;
        transform.rotation = spawnRotation;

        if (myRb != null)
        {
            myRb.isKinematic = false;
            myRb.linearVelocity = Vector3.zero;
            myRb.angularVelocity = Vector3.zero;
        }
        isReturning = false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        GrabbableWord other = collision.gameObject.GetComponent<GrabbableWord>();
        if (other != null && Combiner.Instance != null)
        {
            Combiner.Instance.TryCombine(this, other);
        }
    }
}
