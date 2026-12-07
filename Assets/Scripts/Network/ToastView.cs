using System.Collections;
using UnityEngine;

// Тимчасове повідомлення перед гравцем: кружечок статусу мережі + текст.
// З'являється перед камерою, тримається кілька секунд і плавно зникає.
[RequireComponent(typeof(CanvasGroup))]
public class ToastView : MonoBehaviour
{
    [SerializeField] private NetworkStatusView status;
    [SerializeField] private float visibleSeconds = 2.5f;
    [SerializeField] private float fadeSeconds = 0.3f;
    [SerializeField] private float distance = 0.7f;
    [SerializeField] private float heightOffset = -0.15f;

    private CanvasGroup group;
    private Coroutine hideRoutine;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
    }

    public void Show(NetworkState state, string message)
    {
        PlaceInFrontOfCamera();
        status.Show(state, message);
        group.alpha = 1f;

        if (hideRoutine != null)
            StopCoroutine(hideRoutine);

        // Поки запит у дорозі, тост не ховаємо: його замінить відповідь сервера.
        if (state != NetworkState.Loading)
            hideRoutine = StartCoroutine(HideAfterDelay());
    }

    private void PlaceInFrontOfCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;

        Vector3 forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        transform.position = cam.transform.position + forward * distance + Vector3.up * heightOffset;
        transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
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
    }
}
