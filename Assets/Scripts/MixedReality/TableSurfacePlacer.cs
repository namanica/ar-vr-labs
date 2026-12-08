using Meta.XR.MRUtilityKit;
using UnityEngine;

// Ставить предмет (грамофон) на найкращу горизонтальну поверхню реальної кімнати,
// яку знайшов Scene API (MR Utility Kit), і передає інформаційному вікну місце над ним,
// де вікно закріплюється просторовим якорем.
//
// Як обирається поверхня: беремо всі меблі з підписом TABLE або STORAGE (комод, шафа),
// відкидаємо непридатні (надто низькі/високі, замалі, зайняті іншими речами зверху)
// і рахуємо бал кожній: стіл кращий за комод, висота ближча до зручної, ближче до користувача.
// Перемагає найвищий бал. Якщо придатних немає - предмет стає на підлогу перед користувачем.
public class TableSurfacePlacer : MonoBehaviour
{
    private const MRUKAnchor.SceneLabels CandidateLabels =
        MRUKAnchor.SceneLabels.TABLE | MRUKAnchor.SceneLabels.STORAGE;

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

    [Header("Вибір поверхні")]
    [Tooltip("Найзручніша висота поверхні над підлогою (м).")]
    [SerializeField] private float idealHeight = 0.75f;
    [SerializeField] private float minHeight = 0.3f;
    [SerializeField] private float maxHeight = 1.3f;
    [Tooltip("Мінімальна ширина й глибина верхньої площини, щоб предмет на ній вмістився (м).")]
    [SerializeField] private float minTopSize = 0.35f;
    [Tooltip("Далі цієї відстані поверхня не отримує балів за близькість (м).")]
    [SerializeField] private float maxUsefulDistance = 5f;
    [SerializeField] private float tableScore = 1f;
    [SerializeField] private float storageScore = 0.4f;
    [SerializeField] private float heightWeight = 1f;
    [SerializeField] private float distanceWeight = 0.5f;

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

    // Перебирає всі столи й комоди кімнати і повертає той, що має найбільший бал.
    private MRUKAnchor FindBestSurface(MRUKRoom room, Vector3 headPosition, float floorY)
    {
        MRUKAnchor best = null;
        float bestScore = float.MinValue;

        foreach (MRUKAnchor candidate in room.Anchors)
        {
            if (!candidate.HasAnyLabel(CandidateLabels))
                continue;

            TopSurface top = GetTopSurface(candidate);
            float height = top.center.y - floorY;
            string rejectReason = GetRejectReason(room, top, height);

            if (rejectReason != null)
            {
                Debug.Log($"[TableSurfacePlacer] {candidate.name} ({candidate.Label}): skipped, {rejectReason}");
                continue;
            }

            float score = Score(candidate, top, height, headPosition);
            Debug.Log($"[TableSurfacePlacer] {candidate.name} ({candidate.Label}): height {height:F2} m, " +
                      $"top {top.width:F2}x{top.depth:F2} m, score {score:F2}");

            if (score > bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }

        return best;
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

    private float Score(MRUKAnchor candidate, TopSurface top, float height, Vector3 headPosition)
    {
        float labelScore = candidate.HasAnyLabel(MRUKAnchor.SceneLabels.TABLE) ? tableScore : storageScore;
        float heightScore = 1f - Mathf.Clamp01(Mathf.Abs(height - idealHeight) / idealHeight);
        float distance = Vector3.Distance(Flat3(top.center), Flat3(headPosition));
        float distanceScore = 1f - Mathf.Clamp01(distance / maxUsefulDistance);

        return labelScore + heightWeight * heightScore + distanceWeight * distanceScore;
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
