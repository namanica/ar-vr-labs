using System.Collections.Generic;
using UnityEngine;

// Інфо-картка: коли з'являється, стає над своїм предметом і повертається лицем до гравця.
// Малюється поверх стін і меблів, тому завжди читається повністю.
public class InfoCard : MonoBehaviour
{
    [SerializeField] private Transform target;   // предмет, про який картка
    [SerializeField] private Transform head;     // CenterEyeAnchor
    [SerializeField] private float gap = 0.1f;   // відступ між верхом предмета і низом картки

    // Картки, які зараз видно: за ними тост дізнається, чи зайняте місце над предметом.
    private static readonly List<InfoCard> VisibleCards = new List<InfoCard>();

    private float HalfHeight => ((RectTransform)transform).rect.height * transform.lossyScale.y * 0.5f;

    // Висота верхнього краю картки цього предмета, якщо картка зараз відкрита.
    public static bool TryGetVisibleTop(Transform item, out float top)
    {
        foreach (InfoCard card in VisibleCards)
        {
            if (card.target != item)
                continue;

            top = card.transform.position.y + card.HalfHeight;
            return true;
        }

        top = 0f;
        return false;
    }

    private void Awake()
    {
        UiOnTop.Apply(gameObject);
    }

    private void OnEnable()
    {
        // Межі всіх мешів предмета, щоб знайти його верх.
        Bounds bounds = new Bounds(target.position, Vector3.zero);
        foreach (Renderer r in target.GetComponentsInChildren<Renderer>())
            bounds.Encapsulate(r.bounds);

        transform.position = new Vector3(bounds.center.x, bounds.max.y + gap + HalfHeight, bounds.center.z);
        VisibleCards.Add(this);
    }

    private void OnDisable()
    {
        VisibleCards.Remove(this);
    }

    private void LateUpdate()
    {
        // Повертаємо картку до гравця тільки навколо вертикальної осі.
        Vector3 fromHead = transform.position - head.position;
        fromHead.y = 0f;
        if (fromHead.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(fromHead, Vector3.up);
    }
}