using Oculus.Interaction;
using UnityEngine;

// Чай у чашці. Наповнюється на підносі (TeaSlot).
// Випити можна двома способами:
//  1) піднести повну чашку до рота (на шоломі);
//  2) тримати повну чашку в руці й дивитися на неї зблизька DrinkLookSeconds секунд (зручно в симуляторі).
public class TeaCup : MonoBehaviour
{
    private const string DrinkMessage = "Cup of tea finished";

    [SerializeField] private RoomEventReporter reporter;
    [SerializeField] private Renderer teaRenderer;
    [SerializeField] private string cupName;
    [SerializeField] private float drinkDistance = 0.15f;
    [SerializeField] private Vector3 mouthOffset = new Vector3(0f, -0.08f, 0.05f);
    [SerializeField] private float lookDistance = 0.8f;
    [SerializeField] private float lookAngle = 30f;
    [SerializeField] private float drinkLookSeconds = 3f;

    private Grabbable grabbable;
    private float lookTimer;

    // Скрипт стоїть на рідині Tea, сама чашка - її батько.
    private Transform Cup => transform.parent != null ? transform.parent : transform;

    public bool IsFull { get; private set; }

    private void Awake()
    {
        grabbable = GetComponentInParent<Grabbable>();
        SetFull(false);
    }

    public void Fill()
    {
        SetFull(true);
    }

    private void Update()
    {
        Camera cam = Camera.main;
        if (!IsFull || cam == null)
            return;

        if (IsNearMouth(cam) || HasBeenLookedAtLongEnough(cam))
            Drink();
    }

    private bool IsNearMouth(Camera cam)
    {
        Vector3 mouth = cam.transform.TransformPoint(mouthOffset);
        return Vector3.Distance(transform.position, mouth) < drinkDistance;
    }

    private bool HasBeenLookedAtLongEnough(Camera cam)
    {
        if (IsHeld() && IsLookedAt(cam))
            lookTimer += Time.deltaTime;
        else
            lookTimer = 0f;

        return lookTimer >= drinkLookSeconds;
    }

    private bool IsHeld()
    {
        return grabbable != null && grabbable.SelectingPointsCount > 0;
    }

    private bool IsLookedAt(Camera cam)
    {
        Vector3 toCup = transform.position - cam.transform.position;
        return toCup.magnitude < lookDistance && Vector3.Angle(cam.transform.forward, toCup) < lookAngle;
    }

    private void Drink()
    {
        SetFull(false);
        lookTimer = 0f;
        reporter.Report(RoomEventType.TeaDrunk, cupName, DrinkMessage, Cup);
    }

    private void SetFull(bool full)
    {
        IsFull = full;
        teaRenderer.enabled = full;
    }
}
