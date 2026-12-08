using System.Collections.Generic;
using Meta.XR.MRUtilityKit;
using UnityEngine;

// Ставить предмет (грамофон) на найкращу горизонтальну поверхню реальної кімнати,
// яку знайшов Scene API (MR Utility Kit), і передає інформаційному вікну місце над ним,
// де вікно закріплюється просторовим якорем.
//
// Як обирається поверхня:
// 1. Беремо всі меблі кімнати з міткою TABLE або STORAGE (комод, шафа).
// 2. Відкидаємо непридатні: надто низькі/високі, замалі, зайняті іншими речами зверху.
// 3. Сортуємо придатні в список пріоритету: спочатку всі столи, потім комоди;
//    усередині кожної групи - від найближчої до користувача.
// 4. Беремо перший елемент списку. Якщо список порожній - предмет стає на підлогу перед користувачем.
public class TableSurfacePlacer : MonoBehaviour
{
    // Порядок міток у списку пріоритету: що раніше, то важливіше.
    private static readonly MRUKAnchor.SceneLabels[] LabelPriority =
    {
        MRUKAnchor.SceneLabels.TABLE,
        MRUKAnchor.SceneLabels.STORAGE
    };

    private const float FallbackDistance = 1f;
    private const float FallbackHeightBelowHead = 1.5f;
    private const float MinFlatLength = 0.0001f;
    private const float OccupiedCheckHeight = 0.05f;
    private const int BoxCorners = 8;

    [SerializeField] private Transform placedObject;
    [SerializeField] private AnchoredInfoPanel infoPanel;
    [Tooltip("Відстань між верхом предмета і нижнім краєм вікна (м).")]
    [SerializeField] private float panelGap = 0.05f;
    [Tooltip("Додатковий поворот моделі навколо Y, щоб вона дивилась передом на користувача.")]
    [SerializeField] private float modelYawOffset = 0f;

    [Header("Придатність поверхні")]
    [Tooltip("Мінімальна висота верху поверхні над підлогою (м).")]
    [SerializeField] private float minHeight = 0.3f;
    [Tooltip("Максимальна висота верху поверхні над підлогою (м).")]
    [SerializeField] private float maxHeight = 1.3f;
    [Tooltip("Мінімальна ширина й глибина верхньої площини, щоб предмет на ній вмістився (м).")]
    [SerializeField] private float minTopSize = 0.35f;

    // Придатна поверхня з даними для сортування.
    private struct Candidate
    {
        public MRUKAnchor anchor;
        public int priority;
        public float distance;
    }

    private struct TopSurface
    {
        public Vector3 center;
        public float width;
        public float depth;
    }

    private void Start()
    {
        MRUK.Instance.RegisterSceneLoadedCallback(OnSceneLoaded);
    }

    private void OnSceneLoaded()
    {
        Transform head = Camera.main.transform;
        MRUKRoom room = MRUK.Instance.GetCurrentRoom();
        float floorY = GetFloorY(room, head);

        MRUKAnchor surface = room != null ? FindBestSurface(room, head.position, floorY) : null;
        bool hasSurface = surface != null;

        Vector3 surfacePoint = hasSurface ? GetTopSurface(surface).center : GetFloorPoint(head, floorY);
        Quaternion facingUser = Quaternion.LookRotation(Flat(head.position - surfacePoint));

        placedObject.SetPositionAndRotation(surfacePoint, facingUser * Quaternion.Euler(0f, modelYawOffset, 0f));
        placedObject.gameObject.SetActive(true);

        // Вікно висить над предметом.
        Vector3 panelPosition = surfacePoint;
        panelPosition.y = GetTopY(placedObject, surfacePoint.y) + panelGap + GetHalfHeight(infoPanel.transform);
        Quaternion panelRotation = Quaternion.LookRotation(Flat(panelPosition - head.position));

        infoPanel.gameObject.SetActive(true);
        infoPanel.Place(new Pose(panelPosition, panelRotation));

        Debug.Log(hasSurface
            ? $"[TableSurfacePlacer] Chosen: {surface.name} ({surface.Label}), placed at {surfacePoint}"
            : "[TableSurfacePlacer] No suitable table or storage, placed on the floor in front of the user");
    }

    // Будує список пріоритету з усіх придатних столів і комодів і повертає його перший елемент.
    private MRUKAnchor FindBestSurface(MRUKRoom room, Vector3 headPosition, float floorY)
    {
        List<Candidate> candidates = new List<Candidate>();

        foreach (MRUKAnchor anchor in room.Anchors)
        {
            int priority = GetLabelPriority(anchor);
            if (priority < 0)
                continue;

            TopSurface top = GetTopSurface(anchor);
            float height = top.center.y - floorY;
            string rejectReason = GetRejectReason(room, top, height);

            if (rejectReason != null)
            {
                Debug.Log($"[TableSurfacePlacer] {anchor.name} ({anchor.Label}): skipped, {rejectReason}");
                continue;
            }

            candidates.Add(new Candidate
            {
                anchor = anchor,
                priority = priority,
                distance = Vector3.Distance(Flat3(top.center), Flat3(headPosition))
            });
        }

        // Спочатку за міткою (стіл, потім комод), потім за відстанню до користувача.
        candidates.Sort((a, b) => a.priority != b.priority
            ? a.priority.CompareTo(b.priority)
            : a.distance.CompareTo(b.distance));

        for (int i = 0; i < candidates.Count; i++)
        {
            Candidate candidate = candidates[i];
            Debug.Log($"[TableSurfacePlacer] #{i + 1}: {candidate.anchor.name} ({candidate.anchor.Label}), " +
                      $"{candidate.distance:F2} m from user");
        }

        return candidates.Count > 0 ? candidates[0].anchor : null;
    }

    // Індекс мітки в LabelPriority; -1, якщо це не стіл і не комод.
    private static int GetLabelPriority(MRUKAnchor anchor)
    {
        for (int i = 0; i < LabelPriority.Length; i++)
        {
            if (anchor.HasAnyLabel(LabelPriority[i]))
                return i;
        }
        return -1;
    }

    // null - поверхня придатна; інакше - причина, чому ні.
    private string GetRejectReason(MRUKRoom room, TopSurface top, float height)
    {
        if (height < minHeight)
            return $"too low ({height:F2} m)";
        if (height > maxHeight)
            return $"too high ({height:F2} m)";
        if (Mathf.Min(top.width, top.depth) < minTopSize)
            return $"too small ({top.width:F2}x{top.depth:F2} m)";
        if (room.IsPositionInSceneVolume(top.center + Vector3.up * OccupiedCheckHeight))
            return "something else stands on top";
        return null;
    }

    // Центр і розміри верхньої площини меблів у світових координатах.
    private static TopSurface GetTopSurface(MRUKAnchor anchor)
    {
        Transform t = anchor.transform;

        if (!anchor.VolumeBounds.HasValue)
        {
            Rect rect = anchor.PlaneRect ?? new Rect(Vector2.zero, Vector2.zero);
            return new TopSurface { center = t.TransformPoint(rect.center), width = rect.width, depth = rect.height };
        }

        Bounds bounds = anchor.VolumeBounds.Value;
        float top = float.MinValue;
        for (int i = 0; i < BoxCorners; i++)
        {
            Vector3 corner = new Vector3(
                (i & 1) == 0 ? bounds.min.x : bounds.max.x,
                (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                (i & 4) == 0 ? bounds.min.z : bounds.max.z);
            top = Mathf.Max(top, t.TransformPoint(corner).y);
        }

        // Вертикальна вісь коробки - та, що у світі найбільше дивиться вгору; дві інші - ширина й глибина.
        Vector3[] axes =
        {
            t.TransformVector(Vector3.right * bounds.size.x),
            t.TransformVector(Vector3.up * bounds.size.y),
            t.TransformVector(Vector3.forward * bounds.size.z)
        };
        int vertical = 0;
        for (int i = 1; i < axes.Length; i++)
        {
            if (Mathf.Abs(axes[i].normalized.y) > Mathf.Abs(axes[vertical].normalized.y))
                vertical = i;
        }

        int first = (vertical + 1) % axes.Length;
        int second = (vertical + 2) % axes.Length;
        Vector3 center = t.TransformPoint(bounds.center);

        return new TopSurface
        {
            center = new Vector3(center.x, top, center.z),
            width = axes[first].magnitude,
            depth = axes[second].magnitude
        };
    }

    // Висота підлоги з Scene API; якщо підлоги немає - приблизно від голови.
    private static float GetFloorY(MRUKRoom room, Transform head)
    {
        bool hasFloor = room != null && room.FloorAnchors.Count > 0;
        return hasFloor ? room.FloorAnchors[0].transform.position.y : head.position.y - FallbackHeightBelowHead;
    }

    private static Vector3 GetFloorPoint(Transform head, float floorY)
    {
        Vector3 point = head.position + Flat(head.forward) * FallbackDistance;
        point.y = floorY;
        return point;
    }

    // Найвища точка моделі (за межами всіх її Renderer).
    private static float GetTopY(Transform model, float fallback)
    {
        float top = fallback;
        foreach (Renderer modelRenderer in model.GetComponentsInChildren<Renderer>())
            top = Mathf.Max(top, modelRenderer.bounds.max.y);
        return top;
    }

    // Половина висоти вікна у метрах (розмір RectTransform з урахуванням масштабу).
    private static float GetHalfHeight(Transform panel)
    {
        RectTransform rect = (RectTransform)panel;
        return rect.rect.height * rect.lossyScale.y * 0.5f;
    }

    private static Vector3 Flat3(Vector3 point)
    {
        point.y = 0f;
        return point;
    }

    private static Vector3 Flat(Vector3 direction)
    {
        direction.y = 0f;
        return direction.sqrMagnitude < MinFlatLength ? Vector3.forward : direction.normalized;
    }
}
