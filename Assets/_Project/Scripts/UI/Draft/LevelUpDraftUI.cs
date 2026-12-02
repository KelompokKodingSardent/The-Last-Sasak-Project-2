using System.Collections.Generic;
using TheLastSasak.Core;
using TheLastSasak.Systems.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastSasak.UI.Draft
{
    /// <summary>
    /// Level-Up Draft UI (Re-make §27 / T-92).
    /// Must remain responsive while gameplay is paused — all animation/input uses unscaled time.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LevelUpDraftUI : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private BuildDraftManager draftManager;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform offerContainer;
        [SerializeField] private Button rerollButton;
        [SerializeField] private Button eliminateModeButton;
        [SerializeField] private Text titleLabel;
        [SerializeField] private Text statusLabel;
        [SerializeField] private GameObject offerButtonPrefab;

        [Header("Behaviour")]
        [SerializeField] private bool hideWhenClosed = true;
        [SerializeField] private float fadeSpeedUnscaled = 8f;

        readonly List<Button> _offerButtons = new List<Button>(4);
        readonly List<Text> _offerLabels = new List<Text>(4);
        bool _eliminateMode;
        float _targetAlpha;

        public bool IsVisible => canvasGroup != null && canvasGroup.alpha > 0.01f;

        void Awake()
        {
            if (draftManager == null)
                draftManager = BuildDraftManager.Instance != null
                    ? BuildDraftManager.Instance
                    : FindFirstObjectByType<BuildDraftManager>();

            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = gameObject.AddComponent<CanvasGroup>();

            EnsureRuntimeUi();
            SetVisibleImmediate(false);
        }

        void OnEnable()
        {
            BuildDraftManager.OnDraftOpened += HandleDraftOpened;
            BuildDraftManager.OnDraftClosed += HandleDraftClosed;
            BuildDraftManager.OnDraftOffersChanged += HandleOffersChanged;

            if (rerollButton != null)
                rerollButton.onClick.AddListener(HandleRerollClicked);
            if (eliminateModeButton != null)
                eliminateModeButton.onClick.AddListener(HandleEliminateModeClicked);
        }

        void OnDisable()
        {
            BuildDraftManager.OnDraftOpened -= HandleDraftOpened;
            BuildDraftManager.OnDraftClosed -= HandleDraftClosed;
            BuildDraftManager.OnDraftOffersChanged -= HandleOffersChanged;

            if (rerollButton != null)
                rerollButton.onClick.RemoveListener(HandleRerollClicked);
            if (eliminateModeButton != null)
                eliminateModeButton.onClick.RemoveListener(HandleEliminateModeClicked);
        }

        void Update()
        {
            // §27 — UI uses unscaled time while TimeScaleCoordinator holds LevelUpDraft pause.
            float dt = Time.unscaledDeltaTime;
            if (canvasGroup == null)
                return;

            float next = Mathf.MoveTowards(canvasGroup.alpha, _targetAlpha, fadeSpeedUnscaled * dt);
            canvasGroup.alpha = next;
            bool interactive = next > 0.95f;
            canvasGroup.interactable = interactive;
            canvasGroup.blocksRaycasts = next > 0.05f;

        }

        void HandleDraftOpened(BuildDraftManager manager)
        {
            draftManager = manager;
            _eliminateMode = false;
            if (hideWhenClosed)
                gameObject.SetActive(true);
            RefreshAll();
            SetVisible(true);
        }

        void HandleDraftClosed()
        {
            _eliminateMode = false;
            SetVisible(false);
        }

        void HandleOffersChanged()
        {
            RefreshAll();
        }

        void HandleRerollClicked()
        {
            if (draftManager == null)
                return;
            draftManager.TryReroll();
            RefreshStatus();
        }

        void HandleEliminateModeClicked()
        {
            _eliminateMode = !_eliminateMode;
            RefreshStatus();
        }

        void HandleOfferClicked(int index)
        {
            if (draftManager == null)
                return;

            if (_eliminateMode)
            {
                if (draftManager.TryEliminate(index))
                    _eliminateMode = false;
                RefreshAll();
                return;
            }

            draftManager.TrySelectOffer(index);
        }

        public void RefreshAll()
        {
            RefreshOffers();
            RefreshStatus();
            RefreshTitle();
        }

        void RefreshTitle()
        {
            if (titleLabel == null)
                return;
            titleLabel.text = draftManager != null && draftManager.IsDraftOpen
                ? "Level-Up Draft"
                : "Draft";
        }

        void RefreshStatus()
        {
            if (statusLabel == null || draftManager == null)
                return;

            string mode = _eliminateMode ? "ELIMINATE mode — pick a card" : "Select an upgrade";
            statusLabel.text =
                $"{mode}  |  Reroll: {draftManager.RerollsRemaining}  |  Eliminate: {draftManager.EliminatesRemaining}";

            if (rerollButton != null)
                rerollButton.interactable = draftManager.RerollsRemaining > 0;
            if (eliminateModeButton != null)
                eliminateModeButton.interactable = draftManager.EliminatesRemaining > 0;
        }

        void RefreshOffers()
        {
            EnsureOfferButtons(draftManager != null ? draftManager.CurrentOffers.Count : 0);
            if (draftManager == null)
                return;

            IReadOnlyList<DraftOffer> offers = draftManager.CurrentOffers;
            for (int i = 0; i < _offerButtons.Count; i++)
            {
                bool active = i < offers.Count && offers[i].IsValid;
                _offerButtons[i].gameObject.SetActive(active);
                if (!active)
                    continue;

                DraftOffer offer = offers[i];
                if (_offerLabels[i] != null)
                {
                    string guaranteed = offer.IsGuaranteed ? "[G] " : string.Empty;
                    _offerLabels[i].text = $"{guaranteed}{offer.Title}\n{offer.Description}";
                }

                _offerButtons[i].interactable = true;
            }
        }

        void EnsureOfferButtons(int count)
        {
            while (_offerButtons.Count < count)
            {
                int index = _offerButtons.Count;
                Button button = CreateOfferButton(index);
                _offerButtons.Add(button);
                _offerLabels.Add(button.GetComponentInChildren<Text>());
            }
        }

        Button CreateOfferButton(int index)
        {
            GameObject go;
            if (offerButtonPrefab != null)
            {
                go = Instantiate(offerButtonPrefab, offerContainer != null ? offerContainer : transform);
            }
            else
            {
                go = new GameObject($"Offer_{index}", typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(offerContainer != null ? offerContainer : transform, false);
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(280f, 96f);

                GameObject labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                labelGo.transform.SetParent(go.transform, false);
                Text text = labelGo.GetComponent<Text>();
                text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                text.alignment = TextAnchor.MiddleCenter;
                text.color = Color.white;
                text.fontSize = 14;
                RectTransform labelRt = labelGo.GetComponent<RectTransform>();
                labelRt.anchorMin = Vector2.zero;
                labelRt.anchorMax = Vector2.one;
                labelRt.offsetMin = new Vector2(8f, 8f);
                labelRt.offsetMax = new Vector2(-8f, -8f);
            }

            Button button = go.GetComponent<Button>();
            if (button == null)
                button = go.AddComponent<Button>();

            int captured = index;
            button.onClick.AddListener(() => HandleOfferClicked(captured));
            return button;
        }

        void EnsureRuntimeUi()
        {
            if (offerContainer == null)
            {
                GameObject container = new GameObject("Offers", typeof(RectTransform), typeof(VerticalLayoutGroup));
                container.transform.SetParent(transform, false);
                offerContainer = container.GetComponent<RectTransform>();
                VerticalLayoutGroup layout = container.GetComponent<VerticalLayoutGroup>();
                layout.spacing = 8f;
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.childControlHeight = false;
                layout.childControlWidth = true;
            }

            if (titleLabel == null)
                titleLabel = CreateLabel("Title", "Level-Up Draft", 22, new Vector2(0f, 180f));
            if (statusLabel == null)
                statusLabel = CreateLabel("Status", string.Empty, 14, new Vector2(0f, 150f));

            if (rerollButton == null)
                rerollButton = CreateActionButton("RerollButton", "Reroll", new Vector2(-100f, -180f));
            if (eliminateModeButton == null)
                eliminateModeButton = CreateActionButton("EliminateButton", "Eliminate", new Vector2(100f, -180f));
        }

        Text CreateLabel(string name, string value, int size, Vector2 anchoredPos)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(480f, 36f);
            rt.anchoredPosition = anchoredPos;
            Text text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = value;
            return text;
        }

        Button CreateActionButton(string name, string label, Vector2 anchoredPos)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(140f, 40f);
            rt.anchoredPosition = anchoredPos;

            GameObject labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(go.transform, false);
            Text text = labelGo.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.black;
            text.fontSize = 14;
            text.text = label;
            RectTransform labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;

            return go.GetComponent<Button>();
        }

        void SetVisible(bool visible)
        {
            _targetAlpha = visible ? 1f : 0f;
            if (visible && hideWhenClosed)
                gameObject.SetActive(true);
        }

        void SetVisibleImmediate(bool visible)
        {
            _targetAlpha = visible ? 1f : 0f;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = _targetAlpha;
                canvasGroup.interactable = visible;
                canvasGroup.blocksRaycasts = visible;
            }

            if (!visible && hideWhenClosed)
                gameObject.SetActive(false);
        }
    }
}
