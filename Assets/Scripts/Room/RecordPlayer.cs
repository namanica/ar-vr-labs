using Oculus.Interaction;
using UnityEngine;

// Грамофон: коли платівка стає в snap-зону, грає її мелодію і повідомляє сервер.
public class RecordPlayer : MonoBehaviour
{
    private const string NowPlayingPrefix = "Now playing: ";

    [SerializeField] private SnapInteractable snapZone;
    [SerializeField] private AudioSource speaker;
    [SerializeField] private RoomEventReporter reporter;

    private AudioClip defaultClip;

    private void Awake()
    {
        defaultClip = speaker.clip;
    }

    private void OnEnable()
    {
        snapZone.WhenSelectingInteractorViewAdded += HandleRecordPlaced;
        snapZone.WhenSelectingInteractorViewRemoved += HandleRecordRemoved;
    }

    private void OnDisable()
    {
        snapZone.WhenSelectingInteractorViewAdded -= HandleRecordPlaced;
        snapZone.WhenSelectingInteractorViewRemoved -= HandleRecordRemoved;
    }

    private void HandleRecordPlaced(IInteractorView interactor)
    {
        VinylRecord record = FindRecord(interactor);
        if (record == null)
            return;

        speaker.clip = record.Clip;
        speaker.Play();
        // Snap-зона - дочірній об'єкт грамофона, тост показуємо над самим грамофоном.
        Transform gramophone = transform.parent != null ? transform.parent : transform;
        reporter.Report(RoomEventType.TrackPlayed, record.Title, NowPlayingPrefix + record.Title, gramophone);
    }

    private void HandleRecordRemoved(IInteractorView interactor)
    {
        if (FindRecord(interactor) == null)
            return;

        speaker.Stop();
        speaker.clip = defaultClip;
    }

    private static VinylRecord FindRecord(IInteractorView interactor)
    {
        return interactor is Component component ? component.GetComponentInParent<VinylRecord>() : null;
    }
}
