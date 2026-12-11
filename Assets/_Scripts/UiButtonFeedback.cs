using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class UiButtonFeedback : MonoBehaviour, IPointerDownHandler, ISubmitHandler
{
    private Button button;

    internal static void Attach(Button target)
    {
        if (target.GetComponent<UiButtonFeedback>() == null && target.GetComponentInParent<Card>(true) == null)
            target.gameObject.AddComponent<UiButtonFeedback>();
    }

    private void Awake()
    {
        button = GetComponent<Button>();
        if (button.targetGraphic == null) return;

        var colors = button.colors;
        if (button.transition == Selectable.Transition.None)
        {
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = .06f;
            button.transition = Selectable.Transition.ColorTint;
        }

        if (button.transition == Selectable.Transition.ColorTint)
        {
            var normal = colors.normalColor;
            colors.pressedColor = new Color(normal.r * .89f, normal.g * .94f, normal.b * .97f, normal.a);
            button.colors = colors;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) Pulse();
    }

    public void OnSubmit(BaseEventData eventData) => Pulse();

    private void Pulse()
    {
        if (button.IsInteractable()) GameFeedback.ButtonHaptic();
    }
}

