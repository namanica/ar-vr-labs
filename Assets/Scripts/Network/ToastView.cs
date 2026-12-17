using System.Collections;
using UnityEngine;

// Тимчасове повідомлення про подію: кружечок статусу мережі + текст.
// Висить над предметом, якого стосується (книга, гітара, грамофон, чашка), рухається разом з ним
// і завжди повернуте до гравця. Якщо над предметом відкрита інфо-картка, стає вище за неї.
// Розмір сталий. Малюється поверх усієї геометрії, тому стіни й меблі його не перекривають.
// Тримається кілька секунд і плавно зникає.
[RequireComponent(typeof(CanvasGroup))]
public class ToastView : MonoBehaviour
{
    [SerializeField] private NetworkStatusView status;
    [SerializeField] private float visibleSeconds = 2.5f;
    [SerializeField] private float fadeSeconds = 0.3f;

    [Header("Положення над предметом")]
    [Tooltip("Відстань від верху предмета до нижнього краю тосту (м).")]
    [SerializeField] private float gapAboveTarget = 0.08f;
    [Tooltip("Відстань від верху інфо-картки предмета до нижнього краю тосту (м).")]
    [SerializeField] private float gapAboveCard = 0.04f;
    [Tooltip("Наскільки вище рівня очей може бути тост, якщо картки немає (градуси).")]
    [SerializeField] private float maxLookUpAngle = 20f;
    [Tooltip("Швидкість, з якою тост переїжджає, коли картка з'являється або зникає (м/с).")]
    [SerializeField] private float moveSpeed = 1.5f;

    [Header("Без предмета")]
    [Tooltip("Якщо предмет не передано, тост з'являється перед камерою на цій відстані (м).")]
    [SerializeField] private float fallbackDistance = 0.7f;
    [SerializeField] private float fallbackHeightOffset = -0.15f;

    private CanvasGroup group;
    private RectTransform rect;
    private float heightAboveItem;
    private bool snapToPlace;
    private Coroutine hideRoutine;
    private Transform target;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        rect = (RectTransform)transform;
        group.alpha = 0f;
        UiOnTop.Apply(gameObject);
    }

    public void Show(NetworkState state, string message, Transform about)
    {
        // Новий тост одразу стає на місце; зміна статусу того самого тосту його не зсуває.
        if (group.alpha <= 0f || target != about)
            snapToPlace = true;

        target = about;
        status.Show(state, message);
        group.alpha = 1f;
        UpdatePlacement();

        if (hideRoutine != null)
            StopCoroutine(hideRoutine);

        // Поки запит у дорозі, тост не ховаємо: його замінить відповідь сервера.
        if (state != NetworkState.Loading)
            hideRoutine = StartCoroutine(HideAfterDelay());
    }

    // LateUpdate: предмет уже пересунувся в цьому кадрі (наприклад, у руці), тост іде слідом.
    private void LateUpdate()
    {
        if (group.alpha > 0f)
            UpdatePlacement();
    }

    private void UpdatePlacement()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;

        Vector3 camPosition = cam.transform.position;

        if (target == null)
        {
            Vector3 forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            transform.position = camPosition + forward * fallbackDistance + Vector3.up * fallbackHeightOffset;
        }
        else
        {
            Vector3 top = GetTopCenter(target);
            float wantedHeight = GetHeightAbove(top, camPosition);

            // Картка з'явилась або зникла: тост плавно переїжджає, а не стрибає.
            heightAboveItem = snapToPlace
                ? wantedHeight
                : Mathf.MoveTowards(heightAboveItem, wantedHeight, moveSpeed * Time.deltaTime);
            snapToPlace = false;

            transform.position = top + Vector3.up * heightAboveItem;
        }

        // Як і інфо-картка, тост повертається до гравця лише навколо вертикальної осі, тому не нахиляється.
        Vector3 fromCamera = Vector3.ProjectOnPlane(transform.position - camPosition, Vector3.up);
        if (fromCamera.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(fromCamera, Vector3.up);
    }

    // На скільки центр тосту має бути вище за верх предмета.
    private float GetHeightAbove(Vector3 top, Vector3 camPosition)
    {
        float halfHeight = rect.rect.height * transform.lossyScale.y * 0.5f;

        // Над предметом відкрита інфо-картка: стаємо над нею, щоб вони не накладалися.
        if (InfoCard.TryGetVisibleTop(target, out float cardTop))
            return cardTop + gapAboveCard + halfHeight - top.y;

        // Предмет високо або близько в руці: не піднімаємо тост так, щоб довелося задирати голову.
        float flatDistance = Vector3.ProjectOnPlane(top - camPosition, Vector3.up).magnitude;
        float highest = camPosition.y + flatDistance * Mathf.Tan(maxLookUpAngle * Mathf.Deg2Rad);
        return Mathf.Min(top.y + gapAboveTarget + halfHeight, highest) - top.y;
    }

    // Центр верхньої грані предмета за межами всіх його видимих Renderer.
    private static Vector3 GetTopCenter(Transform item)
    {
        bool hasBounds = false;
        Bounds bounds = new Bounds(item.position, Vector3.zero);

        foreach (Renderer itemRenderer in item.GetComponentsInChildren<Renderer>())
        {
            if (!itemRenderer.enabled)
                continue;

            if (hasBounds)
                bounds.Encapsulate(itemRenderer.bounds);
            else
                bounds = itemRenderer.bounds;
            hasBounds = true;
        }

        return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(visibleSeconds);

        for (float t = 0f; t < fadeSeconds; t += Time.deltaTime)
        {
            group.alpha = 1f - t / fadeSeconds;
            yield return null;
        }

        group.alpha = 0f;
        hideRoutine = null;
        target = null;
    }
}
