using Oculus.Interaction;
using UnityEngine;

// Місце для чашки на підносі біля чайника: чашка, поставлена сюди, наповнюється чаєм.
public class TeaSlot : MonoBehaviour
{
    [SerializeField] private SnapInteractable slot;

    private void OnEnable()
    {
        slot.WhenSelectingInteractorViewAdded += HandleCupPlaced;
    }

    private void OnDisable()
    {
        slot.WhenSelectingInteractorViewAdded -= HandleCupPlaced;
    }

    private static void HandleCupPlaced(IInteractorView interactor)
    {
        if (interactor is not Component component)
            return;

        TeaCup cup = component.GetComponentInChildren<TeaCup>();
        if (cup != null)
            cup.Fill();
    }
}
