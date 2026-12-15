using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Тимчасове повідомлення про подію: кружечок статусу мережі + текст.
// Висить над предметом, якого стосується (книга, гітара, грамофон, чашка), рухається разом з ним
// і завжди повернуте до гравця. Малюється поверх усієї геометрії, тому стіни й меблі його не перекривають.
// Тримається кілька секунд і плавно зникає.
[RequireComponent(typeof(CanvasGroup))]
public class ToastView : MonoBehaviour
{
    // Властивість UI-шейдерів Unity і TextMeshPro, яка задає перевірку глибини.
    private const string ZTestProperty = "unity_GUIZTestMode";

    [SerializeField] private NetworkStatusView status;
    [SerializeField] private float visibleSeconds = 2.5f;
    [SerializeField] private float fadeSeconds = 0.3f;

    [Header("Положення над предметом")]
    [Tooltip("Відстань від верху предмета до нижнього краю тосту (м).")]
    [SerializeField] private float gapAboveTarget = 0.08f;
    [Tooltip("Відстань, на якій тост має свій базовий розмір (м). Далі він пропорційно збільшується, щоб текст лишався читабельним.")]
    [SerializeField] private float referenceDistance = 0.7f;
    [Tooltip("Максимальне збільшення тосту для далеких предметів.")]
    [SerializeField] private float maxScaleMultiplier = 4f;

    [Header("Без предмета")]
    [Tooltip("Якщо предмет не передано, тост з'являється перед камерою на цій відстані (м).")]
    [SerializeField] private float fallbackDistance = 0.7f;
    [SerializeField] private float fallbackHeightOffset = -0.15f;

    private CanvasGroup group;
    private RectTransform rect;
    private Vector3 baseScale;
    private Coroutine hideRoutine;
    private Transform target;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        rect = (RectTransform)transform;
        baseScale = transform.localScale;
        group.alpha = 0f;
        DrawOnTopOfEverything();
    }

    public void Show(NetworkState state, string message, Transform about)
    {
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
            transform.localScale = baseScale;
            transform.position = camPosition + forward * fallbackDistance + Vector3.up * fallbackHeightOffset;
        }
        else
        {
            Vector3 top = GetTopCenter(target);
            float distance = Vector3.Distance(camPosition, top);
            float multiplier = Mathf.Clamp(distance / referenceDistance, 1f, maxScaleMultiplier);
            transform.localScale = baseScale * multiplier;

            float halfHeight = rect.rect.height * transform.lossyScale.y * 0.5f;
            transform.position = top + Vector3.up * (gapAboveTarget + halfHeight);
        }

        // Площина тосту повернута до гравця, текст не віддзеркалений.
        transform.rotation = Quaternion.LookRotation(transform.position - camPosition);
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

    // Вимикає перевірку глибини для всіх елементів тосту: вони малюються поверх стін і меблів.
    private void DrawOnTopOfEverything()
    {
        foreach (Graphic graphic in GetComponentsInChildren<Graphic>(true))
        {
            Material onTop = new Material(graphic.materialForRendering);
            onTop.SetInt(ZTestProperty, (int)CompareFunction.Always);
            graphic.material = onTop;
        }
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
