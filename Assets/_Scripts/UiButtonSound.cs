using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class UiButtonSound : MonoBehaviour, IPointerDownHandler, ISubmitHandler
{
    private Button button;

    internal static void Attach(Button target)
    {
        if (target.GetComponent<UiButtonSound>() == null && target.GetComponentInParent<Card>(true) == null)
            target.gameObject.AddComponent<UiButtonSound>();
    }

    private void Awake() => button = GetComponent<Button>();

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) PlayIfInteractable();
    }

    public void OnSubmit(BaseEventData eventData) => PlayIfInteractable();

    private void PlayIfInteractable()
    {
        if (button.IsInteractable())
            GameFeedback.Play(GameFeedback.Sound.ButtonTap, volumeScale: 0.72f);
    }
}