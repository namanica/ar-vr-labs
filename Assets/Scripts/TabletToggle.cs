using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Показує/ховає планшет-меню перед гравцем (кнопка Menu на контролері або клавіша M).
public class TabletToggle : MonoBehaviour
{
    [SerializeField] private GameObject tablet;        // Canvas "Tablet"
    [SerializeField] private Transform head;           // CenterEyeAnchor
    [SerializeField] private float distance = 0.6f;    // наскільки далеко перед очима
    [SerializeField] private float heightOffset = -0.15f; // трохи нижче рівня очей
    [SerializeField] private float fallbackEyeHeight = 1.6f; // висота очей, якщо шолома немає
    [SerializeField] private float minDistance = 0.3f;  // ближче не ставимо, навіть якщо попереду стіна
    [SerializeField] private float wallMargin = 0.05f;  // зазор між планшетом і стіною

    private const float CastThickness = 0.01f;

    private void Start()
    {
        tablet.SetActive(false);
    }

    private void Update()
    {
        bool menuButton = OVRInput.GetDown(OVRInput.Button.Start);
        bool keyboardM = !IsTyping() && Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame;

        if (menuButton || keyboardM)
            Toggle();
    }

    // Чи стоїть зараз курсор у полі вводу (тоді M - це просто літера).
    private bool IsTyping()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        return selected != null && selected.GetComponent<TMP_InputField>() != null;
    }

    public void Toggle()
    {
        bool show = !tablet.activeSelf;
        if (show)
            PlaceInFront();
        tablet.SetActive(show);

        Debug.Log("Tablet " + (show ? "shown" : "hidden") + " at " + tablet.transform.position);
    }

    private void PlaceInFront()
    {
        // Напрямок погляду без нахилу вгору/вниз.
        Vector3 forward = head.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f)
            forward = Vector3.forward;
        forward.Normalize();

        // Без шолома голова може бути на рівні підлоги, тоді беремо 1.6 м.
        Vector3 eyes = head.position;
        float floorY = head.root.position.y;
        if (eyes.y - floorY < 1f)
            eyes.y = floorY + fallbackEyeHeight;

        Quaternion rotation = Quaternion.LookRotation(forward, Vector3.up);
        Vector3 origin = eyes + Vector3.up * heightOffset;

        tablet.transform.position = origin + forward * GetFreeDistance(origin, forward, rotation);
        tablet.transform.rotation = rotation;
    }

    // Якщо між гравцем і планшетом стіна чи меблі, планшет стає ближче, перед ними.
    // Перевіряємо всю площу планшета (BoxCast), а не лише центр, щоб краї теж не заходили в стіну.
    private float GetFreeDistance(Vector3 origin, Vector3 forward, Quaternion rotation)
    {
        RectTransform rect = (RectTransform)tablet.transform;
        Vector3 size = Vector3.Scale(rect.rect.size, tablet.transform.lossyScale);
        Vector3 halfExtents = new Vector3(size.x * 0.5f, size.y * 0.5f, CastThickness);

        bool blocked = Physics.BoxCast(origin, halfExtents, forward, out RaycastHit hit, rotation,
            distance + wallMargin, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        return blocked ? Mathf.Max(minDistance, hit.distance - wallMargin) : distance;
    }
}