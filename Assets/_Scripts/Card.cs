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

    public void Setup(int id, string word, GameManager manager)
    {
        _cardId = id;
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

        CreateAndAnimateGhost();
    }

    private void CreateAndAnimateGhost()
    {
        Canvas rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas == null) return;

        GameObject ghostObj = new GameObject("GhostCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        ghostObj.transform.SetParent(rootCanvas.transform, false);
        ghostObj.transform.SetAsLastSibling();

        RectTransform ghostRect = ghostObj.GetComponent<RectTransform>();
        RectTransform myRect = GetComponent<RectTransform>();
        
        ghostRect.sizeDelta = myRect.sizeDelta;
        ghostRect.pivot = myRect.pivot;
        ghostRect.position = myRect.position;

        Image myImg = GetComponent<Image>();
        Image ghostImg = ghostObj.GetComponent<Image>();
        ghostImg.raycastTarget = false;
        if (myImg != null)
        {
            ghostImg.sprite = myImg.sprite;
            ghostImg.color = myImg.color;
            ghostImg.type = myImg.type;
        }

        if (wordText != null)
        {
            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(ghostObj.transform, false);
            RectTransform txtRect = txtObj.GetComponent<RectTransform>();
            RectTransform myTxtRect = wordText.GetComponent<RectTransform>();

            txtRect.anchorMin = myTxtRect.anchorMin; txtRect.anchorMax = myTxtRect.anchorMax;
            txtRect.offsetMin = myTxtRect.offsetMin; txtRect.offsetMax = myTxtRect.offsetMax;
            txtRect.sizeDelta = myTxtRect.sizeDelta;

            TextMeshProUGUI ghostTxt = txtObj.GetComponent<TextMeshProUGUI>();
            ghostTxt.raycastTarget = false;
            ghostTxt.text = wordText.text;
            ghostTxt.font = wordText.font;
            ghostTxt.fontSize = wordText.fontSize;
            ghostTxt.color = wordText.color;
            ghostTxt.alignment = wordText.alignment;
            ghostTxt.fontStyle = wordText.fontStyle;
        }

        Vector3 centerPos = new Vector3(Screen.width / 2f, Screen.height / 2f, 0f);
        
        Sequence seq = DOTween.Sequence().SetLink(ghostObj);
        seq.Append(ghostObj.transform.DOMove(centerPos, 0.6f).SetEase(Ease.InOutQuad));
        seq.Join(ghostObj.transform.DORotate(new Vector3(0, 0, 360), 0.6f, RotateMode.FastBeyond360).SetEase(Ease.InOutQuad));
        seq.Append(ghostObj.transform.DOScale(Vector3.one * 1.2f, 0.2f).SetEase(Ease.OutBack));
        seq.Append(ghostObj.transform.DOScale(Vector3.zero, 0.3f).SetEase(Ease.InBack));
        
        seq.OnComplete(() => {
            Destroy(ghostObj);
        });
    }

    public int GetID()
    {
        return _cardId;
    }
}
