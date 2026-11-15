using Oculus.Interaction;
using UnityEngine;

public sealed class ChoiceCard : MonoBehaviour
{
    [SerializeField] private ChoicePanel panel;
    [SerializeField] private int choiceIndex;
    [SerializeField] private RayInteractable ray;
    [SerializeField] private PokeInteractable poke;

    private void OnEnable()
    {
        ray.WhenPointerEventRaised += OnPointerEvent;
        poke.WhenPointerEventRaised += OnPointerEvent;
    }

    private void OnDisable()
    {
        ray.WhenPointerEventRaised -= OnPointerEvent;
        poke.WhenPointerEventRaised -= OnPointerEvent;
    }

    private void OnPointerEvent(PointerEvent pointerEvent)
    {
        if (pointerEvent.Type == PointerEventType.Select)
            Select();
    }

    public void Select()
    {
        if (isActiveAndEnabled)
            panel.SubmitCard(choiceIndex);
    }
}
