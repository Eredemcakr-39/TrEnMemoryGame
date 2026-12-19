using DG.Tweening;
using TrEnMemoryGame.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class UiButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, ISubmitHandler
{
    private const float PressScaleFactor = 0.955f;
    private const float PressAlphaFactor = 0.89f;
    private const float PressDuration = 0.075f;
    private const float ReleaseDuration = 0.115f;

    private Button button;
    private CanvasGroup canvasGroup;
    private Vector3 restScale = Vector3.one;
    private float restAlpha = 1f;
    private bool managesOwnScale;
    private bool isBackdropCatcher;
    private bool isPressed;
    private bool feedbackActive;

    internal static void Attach(Button target)
    {
        if (target.GetComponent<UiButtonFeedback>() == null && target.GetComponentInParent<Card>(true) == null)
            target.gameObject.AddComponent<UiButtonFeedback>();
    }

    private void Awake()
    {
        button = GetComponent<Button>();
        managesOwnScale = GetComponentInParent<BottomNavigationBar>(true) != null;

        var rt = transform as RectTransform;
        isBackdropCatcher = gameObject.name == "Dismiss Area" ||
            (rt != null && rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one && transform.childCount == 0);

        restScale = transform.localScale;
        if (isBackdropCatcher) return;

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        restAlpha = canvasGroup.alpha;

        if (button.targetGraphic != null && button.transition == Selectable.Transition.ColorTint)
        {
            var colors = button.colors;
            colors.pressedColor = colors.normalColor;
            button.colors = colors;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || button == null || !button.IsInteractable())
            return;

        Press();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) Release();
    }

    public void OnPointerExit(PointerEventData eventData) => Release();

    public void OnSubmit(BaseEventData eventData)
    {
        if (button == null || !button.IsInteractable()) return;

        GameFeedback.Play(GameFeedback.Sound.ButtonTap);
        GameFeedback.Haptic(GameFeedback.HapticType.LightTap);
        if (isBackdropCatcher) return;

        BeginFeedback();
        DOTween.Kill(this);
        var seq = DOTween.Sequence().SetUpdate(true).SetId(this).SetLink(gameObject);
        if (!managesOwnScale && !GameFeedback.ReducedMotion)
        {
            seq.Join(transform.DOScale(restScale * PressScaleFactor, 0.06f).SetEase(Ease.OutQuad));
            seq.Append(transform.DOScale(restScale, 0.10f).SetEase(Ease.OutBack));
        }
        if (canvasGroup != null)
        {
            seq.Insert(0f, canvasGroup.DOFade(restAlpha * PressAlphaFactor, 0.06f).SetEase(Ease.OutQuad));
            seq.Insert(0.06f, canvasGroup.DOFade(restAlpha, 0.10f).SetEase(Ease.OutQuad));
        }
        seq.OnComplete(RestoreRestState);
    }

    private void OnDisable()
    {
        DOTween.Kill(this);
        isPressed = false;
        RestoreRestState();
    }

    private void BeginFeedback()
    {
        if (feedbackActive || isBackdropCatcher) return;
        if (!managesOwnScale) restScale = transform.localScale;
        if (canvasGroup != null) restAlpha = canvasGroup.alpha;
        feedbackActive = true;
    }

    private void RestoreRestState()
    {
        if (!feedbackActive) return;
        if (!managesOwnScale) transform.localScale = restScale;
        if (canvasGroup != null) canvasGroup.alpha = restAlpha;
        feedbackActive = false;
    }

    private void Press()
    {
        if (!isPressed)
        {
            BeginFeedback();
            isPressed = true;
        }

        DOTween.Kill(this);
        if (!isBackdropCatcher)
        {
            if (!managesOwnScale && !GameFeedback.ReducedMotion)
                transform.DOScale(restScale * PressScaleFactor, PressDuration).SetEase(Ease.OutQuad).SetUpdate(true).SetId(this).SetLink(gameObject);

            if (canvasGroup != null)
                canvasGroup.DOFade(restAlpha * PressAlphaFactor, PressDuration).SetEase(Ease.OutQuad).SetUpdate(true).SetId(this).SetLink(gameObject);
        }

        GameFeedback.Play(GameFeedback.Sound.ButtonTap);
        GameFeedback.Haptic(GameFeedback.HapticType.LightTap);
    }

    private void Release()
    {
        if (!isPressed) return;
        isPressed = false;

        DOTween.Kill(this);
        if (isBackdropCatcher) return;

        var release = DOTween.Sequence().SetUpdate(true).SetId(this).SetLink(gameObject);
        if (!managesOwnScale && !GameFeedback.ReducedMotion)
            release.Join(transform.DOScale(restScale, ReleaseDuration).SetEase(Ease.OutBack));

        if (canvasGroup != null)
            release.Join(canvasGroup.DOFade(restAlpha, ReleaseDuration).SetEase(Ease.OutQuad));
        release.OnComplete(RestoreRestState);
    }
}
