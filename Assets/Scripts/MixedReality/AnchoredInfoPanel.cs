using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

// Інформаційне вікно грамофона, закріплене поруч з ним просторовим якорем (OVRSpatialAnchor).
// Перший запуск: вікно стає над грамофоном, на цьому місці створюється якір,
// він зберігається на пристрої, а його UUID записується в PlayerPrefs.
// Наступні запуски: якір завантажується за UUID (Local Persistence), і вікно ставиться
// за його збереженими координатами. Якщо грамофон тепер стоїть деінде (інша кімната),
// старий якір стирається, а над грамофоном створюється новий.
public class AnchoredInfoPanel : MonoBehaviour
{
    private const string AnchorPrefsKey = "Lab6.GramophoneCard.Anchor";
    private const string PositionFormat = "F2";
    private const string RestoredState = "restored after restart";
    private const string SavedState = "saved for the next launch";
    private const string FailedState = "could not be saved";

    [SerializeField] private TMP_Text bodyText;
    [TextArea]
    [SerializeField] private string description =
        "Vintage 1920s record player from the cozy game room, placed on your real table by the Scene API.";
    [Tooltip("Наскільки збережений якір може відрізнятися від місця над грамофоном (м).")]
    [SerializeField] private float maxAnchorOffset = 0.3f;

    private OVRSpatialAnchor anchor;
    private string anchorState = FailedState;

    // Віртуальна сітка кімнати (EffectMesh) не перекриває вікно.
    private void Awake()
    {
        UiOnTop.Apply(gameObject);
    }

    // Викликає TableSurfacePlacer, коли Scene API завантажив кімнату й поставив грамофон.
    public async void Place(Pose besideObjectPose)
    {
        bool restored = await TryRestoreAnchor(besideObjectPose.position);
        if (!restored)
        {
            transform.SetPositionAndRotation(besideObjectPose.position, besideObjectPose.rotation);
            await CreateAndSaveAnchor();
        }

        ShowText();
    }

    private async Task<bool> TryRestoreAnchor(Vector3 expectedPosition)
    {
        string saved = PlayerPrefs.GetString(AnchorPrefsKey, string.Empty);
        if (!Guid.TryParse(saved, out Guid uuid))
            return false;

        var unboundAnchors = new List<OVRSpatialAnchor.UnboundAnchor>();
        var loadResult = await OVRSpatialAnchor.LoadUnboundAnchorsAsync(new[] { uuid }, unboundAnchors);

        if (!loadResult.Success || unboundAnchors.Count == 0)
        {
            Debug.LogWarning($"[AnchoredInfoPanel] Saved anchor {uuid} not found ({loadResult.Status})");
            ForgetSavedAnchor();
            return false;
        }

        OVRSpatialAnchor.UnboundAnchor unbound = unboundAnchors[0];
        if (!unbound.Localized && !await unbound.LocalizeAsync())
        {
            Debug.LogWarning($"[AnchoredInfoPanel] Could not localize anchor {uuid}");
            return false;
        }

        if (unbound.TryGetPose(out Pose pose))
            transform.SetPositionAndRotation(pose.position, pose.rotation);

        // BindTo треба викликати в тому ж кадрі, що й AddComponent.
        anchor = gameObject.AddComponent<OVRSpatialAnchor>();
        unbound.BindTo(anchor);

        float offset = Vector3.Distance(pose.position, expectedPosition);
        if (offset > maxAnchorOffset)
        {
            Debug.Log($"[AnchoredInfoPanel] Anchor {uuid} is {offset:F2} m away from the gramophone, re-anchoring");
            await EraseCurrentAnchor();
            return false;
        }

        anchorState = RestoredState;
        Debug.Log($"[AnchoredInfoPanel] Restored anchor {uuid} at {transform.position}");
        return true;
    }

    private async Task CreateAndSaveAnchor()
    {
        anchorState = FailedState;
        anchor = gameObject.AddComponent<OVRSpatialAnchor>();

        if (!await anchor.WhenLocalizedAsync())
        {
            Debug.LogWarning("[AnchoredInfoPanel] Anchor was not created/localized");
            return;
        }

        var saveResult = await anchor.SaveAnchorAsync();
        if (!saveResult.Success)
        {
            Debug.LogWarning($"[AnchoredInfoPanel] Save failed: {saveResult.Status}");
            return;
        }

        PlayerPrefs.SetString(AnchorPrefsKey, anchor.Uuid.ToString());
        PlayerPrefs.Save();
        anchorState = SavedState;
        Debug.Log($"[AnchoredInfoPanel] Saved anchor {anchor.Uuid} at {transform.position}");
    }

    // Стирає якір зі сховища й знімає компонент, щоб на його місці можна було створити новий.
    private async Task EraseCurrentAnchor()
    {
        OVRSpatialAnchor oldAnchor = anchor;
        anchor = null;
        oldAnchor.enabled = false;

        await oldAnchor.EraseAnchorAsync();
        ForgetSavedAnchor();
        Destroy(oldAnchor);

        // Destroy спрацьовує в кінці кадру, а на об'єкті може бути лише один OVRSpatialAnchor.
        while (GetComponent<OVRSpatialAnchor>() != null)
            await Task.Yield();
    }

    // Опис грамофона + світові координати картки та стан якоря одним абзацом.
    private void ShowText()
    {
        Vector3 p = transform.position;
        string position = $"({p.x.ToString(PositionFormat)}, {p.y.ToString(PositionFormat)}, {p.z.ToString(PositionFormat)})";
        bodyText.text = $"{description} This card is pinned above it with a spatial anchor at {position}, {anchorState}.";
    }

    private static void ForgetSavedAnchor()
    {
        PlayerPrefs.DeleteKey(AnchorPrefsKey);
        PlayerPrefs.Save();
    }

}
