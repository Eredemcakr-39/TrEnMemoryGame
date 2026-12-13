using UnityEngine;
using TMPro;
using UnityEngine.UI;
using DG.Tweening;

public class Card : MonoBehaviour
{
    [Header("UI Referanslari")]
    public TextMeshProUGUI wordText;
    public GameObject cardBack;
    public Button cardButton;

    private int _cardId;
    private bool _isMatched = false;
    private GameManager _gameManager;
    private CanvasGroup _canvasGroup;

    public bool isHalfOpen = false;

    private void Awake()
    {
        _canvasGroup = GetComponent<CanvasGroup>();
        if (_canvasGroup == null)
            _canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void Setup(int id, string word, GameManager manager, TMP_FontAsset wordFont = null, bool preferWordFont = false)
    {
        _cardId = id;
        if (wordFont != null && (preferWordFont || !wordText.font.HasCharacters(word)))
        {
            wordText.font = wordFont;
            wordText.margin = new Vector4(6f, 3f, 6f, 3f);
        }
        wordText.text = word;
        _gameManager = manager;
        _isMatched = false;
        isHalfOpen = false;

        cardBack.SetActive(true);
        cardButton.interactable = true;
        
        if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = 1f;
            _canvasGroup.interactable = true;
            _canvasGroup.blocksRaycasts = true;
        }

        transform.localScale = Vector3.one;
        transform.localRotation = Quaternion.identity;
        gameObject.SetActive(true);
    }

    public void OnCardClicked()
    {
        if ((!cardBack.activeSelf && !isHalfOpen) || _isMatched) return;

        _gameManager.CardClicked(this);
    }

    public void OpenCard()
    {
        if (cardBack.activeSelf)
        {
            transform.DORotate(new Vector3(0, 90, 0), 0.15f).SetLink(gameObject).OnComplete(() => {
                cardBack.SetActive(false);
                transform.DORotate(new Vector3(0, 0, 0), 0.15f).SetLink(gameObject);
            });
        }
    }

    public void CloseCard()
    {
        if (!cardBack.activeSelf)
        {
            transform.DORotate(new Vector3(0, 90, 0), 0.15f).SetLink(gameObject).OnComplete(() => {
                cardBack.SetActive(true);
                transform.DORotate(new Vector3(0, 0, 0), 0.15f).SetLink(gameObject);
            });
        }
    }

    internal void FlashMismatch()
    {
        if (GameFeedback.ReducedMotion || !TryGetComponent(out Image face)) return;
        Color original = face.color;
        face.color = new Color32(255, 160, 156, 255);
        face.DOColor(original, .32f).SetLink(gameObject);
    }

    public void SetHalfOpen()
    {
        cardBack.SetActive(false);
        isHalfOpen = true;
    }

    public void Match()
    {
        _isMatched = true;
        cardButton.interactable = false;

        if (_canvasGroup != null)
        {
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.alpha = 0f; // Hide real card, keep grid spacing
        }
    }

    internal RectTransform CopyMatchFace(RectTransform layer)
    {
        var original = (RectTransform)transform;
        var image = new GameObject("Collected Card", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.gameObject.layer = layer.gameObject.layer;
        var face = image.rectTransform;
        face.SetParent(layer, false);
        face.position = original.TransformPoint(original.rect.center);
        face.sizeDelta = Vector2.Scale(original.rect.size, new Vector2(
            Mathf.Abs(original.lossyScale.x / layer.lossyScale.x), Mathf.Abs(original.lossyScale.y / layer.lossyScale.y)));
        image.raycastTarget = false;
        if (TryGetComponent(out Image art))
        {
            image.sprite = art.sprite;
            image.color = art.color;
            image.type = art.type;
            image.preserveAspect = art.preserveAspect;
            image.pixelsPerUnitMultiplier = art.pixelsPerUnitMultiplier;
        }

        if (wordText != null)
        {
            var label = Instantiate(wordText, face, false);
            label.rectTransform.SetAsLastSibling();
            label.raycastTarget = false;
        }
        return face;
    }

    public int GetID()
    {
        return _cardId;
    }
}
