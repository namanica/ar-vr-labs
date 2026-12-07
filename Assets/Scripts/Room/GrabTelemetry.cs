using Oculus.Interaction;
using UnityEngine;

// Повідомляє сервер, коли гравець бере предмет (книгу, гітару).
// Слухає подію Select від Grabbable з Interaction SDK на батьківському об'єкті.
public class GrabTelemetry : MonoBehaviour
{
    [SerializeField] private RoomEventReporter reporter;
    [SerializeField] private RoomEventType eventType;
    [SerializeField] private string itemName;
    [SerializeField] private string toastMessage;

    private Grabbable grabbable;

    private void Awake()
    {
        grabbable = GetComponentInParent<Grabbable>();
    }

    private void OnEnable()
    {
        if (grabbable != null)
            grabbable.WhenPointerEventRaised += HandlePointerEvent;
    }

    private void OnDisable()
    {
        if (grabbable != null)
            grabbable.WhenPointerEventRaised -= HandlePointerEvent;
    }

    private void HandlePointerEvent(PointerEvent evt)
    {
        // Рахуємо лише перше захоплення: якщо предмет уже тримають іншою рукою, це не нове взяття.
        if (evt.Type == PointerEventType.Select && grabbable.SelectingPointsCount == 1)
            reporter.Report(eventType, itemName, toastMessage);
    }
}
