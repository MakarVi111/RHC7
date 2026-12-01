using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace RHC7
{
    /// <summary>
    /// In-scene main menu. The menu uses the real hall as a cinematic background,
    /// then fades into the prep-game camera when the player starts the shift.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Scene")]
        public Camera menuCamera;
        public GameFlow gameFlow;
        public Volume menuVolume;

        [Header("Camera")]
        public Vector3 menuViewPosition = new Vector3(-2.75f, 1.72f, -2.15f);
        public Vector3 menuViewTarget = new Vector3(0.25f, 1.02f, 0.55f);
        public float menuFov = 46f;
        public float driftAmount = 0.10f;
        public float driftSpeed = 0.06f;

        [Header("Fonts")]
        public TMP_FontAsset titleFont;
        public TMP_FontAsset bodyFont;
        public TMP_FontAsset smallFont;

        [Header("Splash")]
        public Sprite splashSeal;
        public Vector3 splashViewPosition = new Vector3(-5.8f, 2.2f, -3.6f);
        public Vector3 splashViewTarget = new Vector3(0.4f, 1.02f, 0.9f);
        public float splashFov = 55f;
        public float splashDuration = 5.4f;

        private Canvas _canvas;
        private CanvasGroup _menuGroup;
        private CanvasGroup _splashGroup;
        private GameObject _splashRoot;
        private GameObject _settingsPanel;
        private GameObject _controlsPanel;
        private GameObject _lorePanel;
        private Image _fade;
        private bool _menuActive;
        private bool _busy;
        private Vector3 _basePosition;
        private Quaternion _baseRotation;
        private Vector3 _baseTarget;
        private Slider _volumeSlider;
        private TMP_Text _volumeValue;
        private Button _qualityButton;
        private TMP_Text _qualityValue;
        private Button _fullscreenButton;
        private TMP_Text _fullscreenValue;
        private AudioSource _clickSource;
        private AudioSource _splashAudio;
        private PrepNoteUI _prepNote;
        private int _qualityLevel;
        private bool _fullscreen;
        private TextMeshProUGUI _splashOverline;
        private TextMeshProUGUI _splashTitle;
        private TextMeshProUGUI _splashSubtitle;
        private TextMeshProUGUI _splashLab;
        private TextMeshProUGUI _splashMeta;
        private TextMeshProUGUI _splashSkip;
        private Image _splashLine;
        private Image _splashSweep;
        private Image _splashFlicker;
        private RawImage _splashGrain;
        private RectTransform _splashTopBar;
        private RectTransform _splashBottomBar;
        private Vector2 _splashOverlineBase;
        private Vector2 _splashTitleBase;
        private Vector2 _splashSubtitleBase;
        private Vector2 _splashLabBase;
        private bool _splashActive = true;
        private bool _splashEnding;
        private bool _skipSplash;
        private float _splashElapsed;

        private static readonly Color Cream = new Color(0.92f, 0.87f, 0.73f, 1f);
        private static readonly Color Brass = new Color(0.72f, 0.55f, 0.29f, 1f);
        private static readonly Color Muted = new Color(0.60f, 0.54f, 0.42f, 1f);
        private static readonly Color Ink = new Color(0.035f, 0.040f, 0.035f, 0.90f);

        private void Awake()
        {
            if (menuCamera == null) menuCamera = Camera.main;
            if (gameFlow == null)
            {
                var flows = Object.FindObjectsByType<GameFlow>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (flows.Length > 0) gameFlow = flows[0];
            }
            if (menuVolume == null)
            {
                var volumes = Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var v in volumes)
                {
                    if (v.name == "MenuPostFX") { menuVolume = v; break; }
                }
            }

            if (gameFlow != null) gameFlow.enabled = false;
            foreach (var c in Object.FindObjectsByType<BoneCleaningV2>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.enabled = false;
            foreach (var c in Object.FindObjectsByType<ToolShelfInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.enabled = false;
            _prepNote = Object.FindFirstObjectByType<PrepNoteUI>();
            if (_prepNote != null) _prepNote.enabled = false;

            LoadSettings();
            BuildAudio();
            BuildUI();
            BuildSplash();
            _menuActive = false;
            _menuGroup.alpha = 0f;
            _menuGroup.interactable = false;
            _menuGroup.blocksRaycasts = false;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        private void Start()
        {
            if (menuCamera != null)
            {
                _basePosition = menuViewPosition;
                _baseTarget = menuViewTarget;
                _baseRotation = Quaternion.LookRotation((menuViewTarget - menuViewPosition).normalized);
                menuCamera.transform.position = splashViewPosition;
                menuCamera.transform.rotation = Quaternion.LookRotation((splashViewTarget - splashViewPosition).normalized);
                menuCamera.fieldOfView = splashFov;
            }
            if (_splashAudio != null && _splashAudio.clip != null) _splashAudio.Play();
            StartCoroutine(SplashRoutine());
        }

        private void Update()
        {
            if (_splashActive && !_splashEnding)
            {
                _splashElapsed += Time.unscaledDeltaTime;
                if (_splashElapsed > 0.9f &&
                    (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape)))
                    _skipSplash = true;
                return;
            }
            if (!_menuActive || _busy) return;
            if (Input.GetKeyDown(KeyCode.Escape) &&
                ((_settingsPanel != null && _settingsPanel.activeSelf) ||
                 (_controlsPanel != null && _controlsPanel.activeSelf) ||
                 (_lorePanel != null && _lorePanel.activeSelf)))
                ClosePanels();
        }

        private void LateUpdate()
        {
            if (!_menuActive || _busy || menuCamera == null) return;

            float t = Time.unscaledTime;
            Vector3 right = _baseRotation * Vector3.right;
            Vector3 up = _baseRotation * Vector3.up;
            Vector3 position = _basePosition
                + right * (Mathf.Sin(t * driftSpeed) * driftAmount)
                + up * (Mathf.Sin(t * driftSpeed * 0.73f) * driftAmount * 0.35f);
            Vector3 target = _baseTarget
                + right * (Mathf.Sin(t * driftSpeed * 0.61f) * driftAmount * 0.6f)
                + up * (Mathf.Sin(t * driftSpeed * 0.41f) * driftAmount * 0.2f);

            menuCamera.transform.position = position;
            menuCamera.transform.rotation = Quaternion.LookRotation((target - position).normalized);
        }

        private void LoadSettings()
        {
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat("RHC7_Volume", 0.85f));
            _qualityLevel = PlayerPrefs.GetInt("RHC7_Quality", QualitySettings.GetQualityLevel());
            if (QualitySettings.names.Length > 0)
            {
                _qualityLevel = Mathf.Clamp(_qualityLevel, 0, QualitySettings.names.Length - 1);
                QualitySettings.SetQualityLevel(_qualityLevel, true);
            }
            _fullscreen = PlayerPrefs.GetInt("RHC7_Fullscreen", Screen.fullScreen ? 1 : 0) == 1;
            Screen.fullScreen = _fullscreen;
        }

        private void BuildAudio()
        {
            var audioGo = new GameObject("MenuClicks", typeof(AudioSource));
            audioGo.transform.SetParent(transform, false);
            _clickSource = audioGo.GetComponent<AudioSource>();
            _clickSource.playOnAwake = false;
            _clickSource.spatialBlend = 0f;
            _clickSource.volume = 0.30f;
            _clickSource.clip = CreateClickClip();

            var splashGo = new GameObject("SplashAudio", typeof(AudioSource));
            splashGo.transform.SetParent(transform, false);
            _splashAudio = splashGo.GetComponent<AudioSource>();
            _splashAudio.playOnAwake = false;
            _splashAudio.spatialBlend = 0f;
            _splashAudio.volume = 0.50f;
            _splashAudio.clip = CreateSplashScore();
        }

        private static AudioClip CreateSplashScore()
        {
            const int rate = 44100;
            const float length = 6.0f;
            int samples = Mathf.RoundToInt(rate * length);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / rate;
                float master = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((length - t) / 0.85f);

                float padEnv = Mathf.Clamp01(t / 0.85f) * Mathf.Clamp01((5.55f - t) / 0.85f);
                float pad = (Mathf.Sin(2f * Mathf.PI * 110.00f * t) * 0.030f
                    + Mathf.Sin(2f * Mathf.PI * 130.81f * t) * 0.022f
                    + Mathf.Sin(2f * Mathf.PI * 164.81f * t) * 0.018f) * padEnv;
                float drone = Mathf.Sin(2f * Mathf.PI * 41f * t) * 0.035f * padEnv;

                float impact = 0f;
                float impactT = t - 0.88f;
                if (impactT > 0f)
                {
                    float env = Mathf.Exp(-impactT * 3.6f);
                    float freq = Mathf.Lerp(58f, 34f, Mathf.Clamp01(impactT / 1.4f));
                    impact = (Mathf.Sin(2f * Mathf.PI * freq * impactT) * 0.32f
                        + Mathf.Sin(2f * Mathf.PI * freq * 2f * impactT) * 0.10f) * env * 0.55f;
                }

                float shimmer = 0f;
                float shimmerT = t - 1.28f;
                if (shimmerT > 0f)
                {
                    float env = Mathf.Exp(-shimmerT * 5.5f);
                    shimmer = (Mathf.Sin(2f * Mathf.PI * 1760f * shimmerT) * 0.018f
                        + Mathf.Sin(2f * Mathf.PI * 2637f * shimmerT) * 0.012f) * env;
                }

                data[i] = Mathf.Clamp((pad + drone + impact + shimmer) * master, -0.85f, 0.85f);
            }
            var clip = AudioClip.Create("RHC7_SplashScore", samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateClickClip()
        {
            int rate = 44100;
            int samples = Mathf.RoundToInt(rate * 0.045f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / rate;
                float envelope = Mathf.Exp(-t * 90f);
                float tone = Mathf.Sin(2f * Mathf.PI * 1800f * t) * 0.55f
                    + Mathf.Sin(2f * Mathf.PI * 940f * t) * 0.25f;
                data[i] = tone * envelope * 0.22f;
            }
            var clip = AudioClip.Create("MenuClick", samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void BuildUI()
        {
            EnsureEventSystem();

            var canvasGo = new GameObject("MainMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var root = CreateRect("MenuRoot", canvasGo.transform);
            Stretch(root);
            _menuGroup = root.gameObject.AddComponent<CanvasGroup>();

            var backdrop = CreateRect("Backdrop", root);
            Stretch(backdrop);
            var backdropImage = backdrop.gameObject.AddComponent<Image>();
            backdropImage.sprite = CreateGradientSprite();
            backdropImage.color = Color.white;
            backdropImage.raycastTarget = false;
            backdropImage.type = Image.Type.Simple;

            var titleScrim = CreateRect("TitleScrim", root);
            titleScrim.anchorMin = new Vector2(0f, 1f);
            titleScrim.anchorMax = new Vector2(0f, 1f);
            titleScrim.pivot = new Vector2(0f, 1f);
            titleScrim.sizeDelta = new Vector2(790f, 440f);
            titleScrim.anchoredPosition = Vector2.zero;
            var titleScrimImage = titleScrim.gameObject.AddComponent<Image>();
            titleScrimImage.sprite = CreateGradientSprite();
            titleScrimImage.color = new Color(1f, 1f, 1f, 0.9f);
            titleScrimImage.raycastTarget = false;

            var left = CreateRect("LeftColumn", root);
            left.anchorMin = new Vector2(0f, 0f);
            left.anchorMax = new Vector2(0f, 1f);
            left.pivot = new Vector2(0f, 0.5f);
            left.sizeDelta = new Vector2(820f, 0f);
            left.anchoredPosition = Vector2.zero;

            var title = CreateText(left, "Title", "РХЦ-7", ResolveFont(titleFont), 132f, Cream, TextAlignmentOptions.Left);
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(0f, 1f);
            titleRect.pivot = new Vector2(0f, 1f);
            titleRect.sizeDelta = new Vector2(700f, 170f);
            titleRect.anchoredPosition = new Vector2(108f, -104f);
            title.characterSpacing = 8f;
            title.fontStyle = FontStyles.Normal;
            var shadow = title.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            shadow.effectDistance = new Vector2(3f, -3f);

            var subtitle = CreateText(left, "Subtitle", "МУЗЕЙНАЯ ПРЕПАРАЦИЯ", ResolveFont(smallFont), 27f, Brass, TextAlignmentOptions.Left);
            var subtitleRect = subtitle.rectTransform;
            subtitleRect.anchorMin = new Vector2(0f, 1f);
            subtitleRect.anchorMax = new Vector2(0f, 1f);
            subtitleRect.pivot = new Vector2(0f, 1f);
            subtitleRect.sizeDelta = new Vector2(680f, 40f);
            subtitleRect.anchoredPosition = new Vector2(112f, -264f);
            subtitle.characterSpacing = 9f;
            var subtitleShadow = subtitle.gameObject.AddComponent<Shadow>();
            subtitleShadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            subtitleShadow.effectDistance = new Vector2(2f, -2f);

            var description = CreateText(left, "Description", "РЕСТАВРАЦИОННЫЙ ХРАНИТЕЛЬНЫЙ ЦЕНТР № 7\nЛАБОРАТОРИЯ ПРЕПАРАЦИИ · 1934", ResolveFont(smallFont), 14f, Muted, TextAlignmentOptions.Left);
            var descRect = description.rectTransform;
            descRect.anchorMin = new Vector2(0f, 1f);
            descRect.anchorMax = new Vector2(0f, 1f);
            descRect.pivot = new Vector2(0f, 1f);
            descRect.sizeDelta = new Vector2(660f, 42f);
            descRect.anchoredPosition = new Vector2(112f, -306f);
            description.characterSpacing = 2f;
            description.lineSpacing = -8f;
            var descriptionShadow = description.gameObject.AddComponent<Shadow>();
            descriptionShadow.effectColor = new Color(0f, 0f, 0f, 0.60f);
            descriptionShadow.effectDistance = new Vector2(1f, -1f);

            var divider = CreateRect("Divider", left);
            divider.anchorMin = new Vector2(0f, 1f);
            divider.anchorMax = new Vector2(0f, 1f);
            divider.pivot = new Vector2(0f, 1f);
            divider.sizeDelta = new Vector2(190f, 2f);
            divider.anchoredPosition = new Vector2(112f, -362f);
            divider.gameObject.AddComponent<Image>().color = Brass;

            CreateMenuButton(left, "Play", "НАЧАТЬ СМЕНУ", new Vector2(112f, -414f), StartGame);
            CreateMenuButton(left, "About", "О ЛАБОРАТОРИИ", new Vector2(112f, -488f), OpenLore);
            CreateMenuButton(left, "Controls", "УПРАВЛЕНИЕ", new Vector2(112f, -562f), OpenControls);
            CreateMenuButton(left, "Settings", "НАСТРОЙКИ", new Vector2(112f, -636f), OpenSettings);
            CreateMenuButton(left, "Exit", "ВЫХОД", new Vector2(112f, -710f), QuitGame);

            var footer = CreateText(left, "Footer", "© 2026 · КОМАНДА 53842 · ПРОДВИНУТЫЙ УРОВЕНЬ", ResolveFont(smallFont), 14f, Muted, TextAlignmentOptions.Left);
            var footerRect = footer.rectTransform;
            footerRect.anchorMin = new Vector2(0f, 0f);
            footerRect.anchorMax = new Vector2(0f, 0f);
            footerRect.pivot = new Vector2(0f, 0f);
            footerRect.sizeDelta = new Vector2(650f, 24f);
            footerRect.anchoredPosition = new Vector2(112f, 54f);
            footer.characterSpacing = 2f;

            BuildSettingsPanel(root);
            BuildControlsPanel(root);
            BuildLorePanel(root);
            BuildFadeCanvas(canvasGo.transform);
        }

        private void BuildSettingsPanel(RectTransform root)
        {
            _settingsPanel = CreateModal(root, "SettingsPanel", new Vector2(820f, 560f), "НАСТРОЙКИ");
            var panel = _settingsPanel.transform.Find("Panel");

            var volumeLabel = CreateText(panel, "VolumeLabel", "ГРОМКОСТЬ", ResolveFont(bodyFont), 20f, Cream, TextAlignmentOptions.Left);
            volumeLabel.rectTransform.sizeDelta = new Vector2(280f, 50f);
            volumeLabel.rectTransform.anchoredPosition = new Vector2(-200f, 120f);

            var sliderRect = CreateRect("VolumeSlider", panel);
            sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
            sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
            sliderRect.pivot = new Vector2(0.5f, 0.5f);
            sliderRect.sizeDelta = new Vector2(260f, 30f);
            sliderRect.anchoredPosition = new Vector2(95f, 120f);
            _volumeSlider = BuildSlider(sliderRect, AudioListener.volume);

            _volumeValue = CreateText(panel, "VolumeValue", Mathf.RoundToInt(AudioListener.volume * 100f) + "%", ResolveFont(smallFont), 18f, Muted, TextAlignmentOptions.Right);
            _volumeValue.rectTransform.anchoredPosition = new Vector2(280f, 120f);
            _volumeSlider.onValueChanged.AddListener(v =>
            {
                AudioListener.volume = Mathf.Clamp01(v);
                _volumeValue.text = Mathf.RoundToInt(v * 100f) + "%";
                PlayerPrefs.SetFloat("RHC7_Volume", v);
                PlayerPrefs.Save();
            });

            var qualityLabel = CreateText(panel, "QualityLabel", "КАЧЕСТВО ГРАФИКИ", ResolveFont(bodyFont), 20f, Cream, TextAlignmentOptions.Left);
            qualityLabel.rectTransform.sizeDelta = new Vector2(280f, 50f);
            qualityLabel.rectTransform.anchoredPosition = new Vector2(-200f, 40f);

            _qualityButton = CreateSmallButton(panel, "QualityButton", QualityLabel(_qualityLevel), new Vector2(190f, 40f), new Vector2(250f, 46f));
            _qualityValue = _qualityButton.GetComponentInChildren<TMP_Text>();
            _qualityButton.onClick.AddListener(() =>
            {
                PlayClick();
                _qualityLevel = (_qualityLevel + 1) % QualitySettings.names.Length;
                QualitySettings.SetQualityLevel(_qualityLevel, true);
                PlayerPrefs.SetInt("RHC7_Quality", _qualityLevel);
                PlayerPrefs.Save();
                _qualityValue.text = QualityLabel(_qualityLevel);
            });

            var fullscreenLabel = CreateText(panel, "FullscreenLabel", "ПОЛНЫЙ ЭКРАН", ResolveFont(bodyFont), 20f, Cream, TextAlignmentOptions.Left);
            fullscreenLabel.rectTransform.sizeDelta = new Vector2(280f, 50f);
            fullscreenLabel.rectTransform.anchoredPosition = new Vector2(-200f, -40f);

            _fullscreenButton = CreateSmallButton(panel, "FullscreenButton", _fullscreen ? "ВКЛ" : "ВЫКЛ", new Vector2(190f, -40f), new Vector2(160f, 46f));
            _fullscreenValue = _fullscreenButton.GetComponentInChildren<TMP_Text>();
            _fullscreenButton.onClick.AddListener(() =>
            {
                PlayClick();
                _fullscreen = !_fullscreen;
                Screen.fullScreen = _fullscreen;
                PlayerPrefs.SetInt("RHC7_Fullscreen", _fullscreen ? 1 : 0);
                PlayerPrefs.Save();
                _fullscreenValue.text = _fullscreen ? "ВКЛ" : "ВЫКЛ";
            });

            var back = CreateSmallButton(panel, "Back", "НАЗАД", new Vector2(0f, -210f), new Vector2(200f, 48f));
            back.onClick.AddListener(() => { PlayClick(); ClosePanels(); });

            _settingsPanel.SetActive(false);
        }

        private void BuildControlsPanel(RectTransform root)
        {
            _controlsPanel = CreateModal(root, "ControlsPanel", new Vector2(820f, 560f), "УПРАВЛЕНИЕ");
            var panel = _controlsPanel.transform.Find("Panel");

            string text = "ЛКМ — открыть ящик, взять кость, выбрать инструмент\n"
                + "ЗАЖАТЬ ЛКМ — очищать кость выбранным инструментом\n"
                + "ПКМ / СКМ — вращать кость\n"
                + "КОЛЕСО МЫШИ — приблизить или отдалить кость\n"
                + "КНОПКА «СБРОС ВИДА» — вернуть исходный ракурс\n"
                + "1 / 2 / 3 — быстрый выбор инструмента (необязательно)";

            var body = CreateText(panel, "ControlsText", text, ResolveFont(bodyFont), 21f, Cream, TextAlignmentOptions.TopLeft);
            var bodyRect = body.rectTransform;
            bodyRect.anchorMin = new Vector2(0.5f, 0.5f);
            bodyRect.anchorMax = new Vector2(0.5f, 0.5f);
            bodyRect.pivot = new Vector2(0.5f, 0.5f);
            bodyRect.sizeDelta = new Vector2(680f, 300f);
            bodyRect.anchoredPosition = new Vector2(0f, 20f);
            body.lineSpacing = 18f;

            var back = CreateSmallButton(panel, "Back", "НАЗАД", new Vector2(0f, -210f), new Vector2(200f, 48f));
            back.onClick.AddListener(() => { PlayClick(); ClosePanels(); });

            _controlsPanel.SetActive(false);
        }

        private void BuildLorePanel(RectTransform root)
        {
            _lorePanel = CreateModal(root, "LorePanel", new Vector2(820f, 580f), "О ЛАБОРАТОРИИ");
            var panel = _lorePanel.transform.Find("Panel");

            if (splashSeal != null)
            {
                var sealRect = CreateRect("LoreSeal", panel);
                sealRect.anchorMin = new Vector2(0.5f, 0.5f);
                sealRect.anchorMax = new Vector2(0.5f, 0.5f);
                sealRect.pivot = new Vector2(0.5f, 0.5f);
                sealRect.sizeDelta = new Vector2(104f, 104f);
                sealRect.anchoredPosition = new Vector2(0f, 108f);
                var sealImage = sealRect.gameObject.AddComponent<Image>();
                sealImage.sprite = splashSeal;
                sealImage.preserveAspect = true;
                sealImage.raycastTarget = false;
            }

            var heading = CreateText(panel, "LoreHeading",
                "РХЦ — РЕСТАВРАЦИОННЫЙ ХРАНИТЕЛЬНЫЙ ЦЕНТР № 7",
                ResolveFont(bodyFont), 19f, Brass, TextAlignmentOptions.Center);
            var headingRect = heading.rectTransform;
            headingRect.anchorMin = new Vector2(0.5f, 0.5f);
            headingRect.anchorMax = new Vector2(0.5f, 0.5f);
            headingRect.pivot = new Vector2(0.5f, 0.5f);
            headingRect.sizeDelta = new Vector2(700f, 40f);
            headingRect.anchoredPosition = new Vector2(0f, 32f);

            var body = CreateText(panel, "LoreBody",
                "ЦЕНТР № 7 · ЛАБОРАТОРИЯ ПРЕПАРАЦИИ · 1934\n\n"
                + "Мы готовим ископаемые остатки к музейному хранению:\n"
                + "снимаем породу, укрепляем кость и определяем вид.",
                ResolveFont(bodyFont), 18f, Cream, TextAlignmentOptions.Center);
            var bodyRect = body.rectTransform;
            bodyRect.anchorMin = new Vector2(0.5f, 0.5f);
            bodyRect.anchorMax = new Vector2(0.5f, 0.5f);
            bodyRect.pivot = new Vector2(0.5f, 0.5f);
            bodyRect.sizeDelta = new Vector2(700f, 150f);
            bodyRect.anchoredPosition = new Vector2(0f, -70f);
            body.lineSpacing = 10f;

            var back = CreateSmallButton(panel, "Back", "НАЗАД", new Vector2(0f, -225f), new Vector2(200f, 48f));
            back.onClick.AddListener(() => { PlayClick(); ClosePanels(); });

            _lorePanel.SetActive(false);
        }

        private void BuildFadeCanvas(Transform parent)
        {
            var fadeCanvasGo = new GameObject("FadeCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            fadeCanvasGo.transform.SetParent(transform, false);
            var canvas = fadeCanvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            var scaler = fadeCanvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var fadeRect = CreateRect("Fade", fadeCanvasGo.transform);
            Stretch(fadeRect);
            _fade = fadeRect.gameObject.AddComponent<Image>();
            _fade.color = new Color(0f, 0f, 0f, 0f);
            _fade.raycastTarget = false;
        }

        private void BuildSplash()
        {
            var splashCanvasGo = new GameObject("SplashCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            splashCanvasGo.transform.SetParent(transform, false);
            var canvas = splashCanvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;
            var scaler = splashCanvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var root = CreateRect("SplashRoot", splashCanvasGo.transform);
            Stretch(root);
            _splashRoot = root.gameObject;
            _splashGroup = root.gameObject.AddComponent<CanvasGroup>();

            var dim = CreateRect("SplashDim", root);
            Stretch(dim);
            var dimImage = dim.gameObject.AddComponent<Image>();
            dimImage.color = new Color(0.008f, 0.012f, 0.010f, 0.30f);
            dimImage.raycastTarget = true;

            var scrim = CreateRect("SplashCenterScrim", root);
            Stretch(scrim);
            var scrimImage = scrim.gameObject.AddComponent<Image>();
            scrimImage.sprite = CreateCenterScrimSprite();
            scrimImage.color = new Color(0f, 0f, 0f, 0.72f);
            scrimImage.raycastTarget = false;

            var vignette = CreateRect("SplashVignette", root);
            Stretch(vignette);
            var vignetteImage = vignette.gameObject.AddComponent<Image>();
            vignetteImage.sprite = CreateVignetteSprite();
            vignetteImage.color = Color.white;
            vignetteImage.raycastTarget = false;

            _splashTopBar = CreateRect("SplashTopBar", root);
            _splashTopBar.anchorMin = new Vector2(0f, 1f);
            _splashTopBar.anchorMax = new Vector2(1f, 1f);
            _splashTopBar.pivot = new Vector2(0.5f, 1f);
            _splashTopBar.sizeDelta = new Vector2(0f, 0f);
            _splashTopBar.anchoredPosition = Vector2.zero;
            var topImage = _splashTopBar.gameObject.AddComponent<Image>();
            topImage.color = new Color(0f, 0f, 0f, 0.92f);
            topImage.raycastTarget = false;

            _splashBottomBar = CreateRect("SplashBottomBar", root);
            _splashBottomBar.anchorMin = new Vector2(0f, 0f);
            _splashBottomBar.anchorMax = new Vector2(1f, 0f);
            _splashBottomBar.pivot = new Vector2(0.5f, 0f);
            _splashBottomBar.sizeDelta = new Vector2(0f, 0f);
            _splashBottomBar.anchoredPosition = Vector2.zero;
            var bottomImage = _splashBottomBar.gameObject.AddComponent<Image>();
            bottomImage.color = new Color(0f, 0f, 0f, 0.92f);
            bottomImage.raycastTarget = false;

            _splashOverline = CreateText(root, "SplashOverline", "МУЗЕЙНАЯ ПРЕПАРАЦИЯ", ResolveFont(smallFont), 17f, new Color(0.82f, 0.66f, 0.38f, 1f), TextAlignmentOptions.Center);
            Centre(_splashOverline.rectTransform, new Vector2(900f, 30f), new Vector2(0f, 255f));
            _splashOverline.characterSpacing = 10f;
            var overlineShadow = _splashOverline.gameObject.AddComponent<Shadow>();
            overlineShadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            overlineShadow.effectDistance = new Vector2(2f, -2f);
            _splashOverlineBase = _splashOverline.rectTransform.anchoredPosition;

            _splashTitle = CreateText(root, "SplashTitle", "РХЦ-7", ResolveFont(titleFont), 150f, Cream, TextAlignmentOptions.Center);
            Centre(_splashTitle.rectTransform, new Vector2(1000f, 190f), new Vector2(0f, 90f));
            _splashTitle.characterSpacing = 4f;
            var titleShadow = _splashTitle.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            titleShadow.effectDistance = new Vector2(3f, -3f);
            _splashTitleBase = _splashTitle.rectTransform.anchoredPosition;

            var rule = CreateRect("SplashRule", root);
            Centre(rule, new Vector2(420f, 2f), new Vector2(0f, -30f));
            var ruleImage = rule.gameObject.AddComponent<Image>();
            ruleImage.color = Brass;
            ruleImage.raycastTarget = false;
            _splashLine = ruleImage;
            _splashLine.rectTransform.localScale = new Vector3(0f, 1f, 1f);

            _splashSubtitle = CreateText(root, "SplashSubtitle", "РЕСТАВРАЦИОННЫЙ\nХРАНИТЕЛЬНЫЙ ЦЕНТР № 7", ResolveFont(bodyFont), 26f, Cream, TextAlignmentOptions.Center);
            Centre(_splashSubtitle.rectTransform, new Vector2(900f, 80f), new Vector2(0f, -80f));
            _splashSubtitle.characterSpacing = 5f;
            _splashSubtitle.lineSpacing = -8f;
            var subtitleShadow = _splashSubtitle.gameObject.AddComponent<Shadow>();
            subtitleShadow.effectColor = new Color(0f, 0f, 0f, 0.60f);
            subtitleShadow.effectDistance = new Vector2(2f, -2f);
            _splashSubtitleBase = _splashSubtitle.rectTransform.anchoredPosition;

            _splashLab = CreateText(root, "SplashLab", "ЛАБОРАТОРИЯ ПРЕПАРАЦИИ · 1934", ResolveFont(smallFont), 15f, new Color(0.72f, 0.66f, 0.52f, 1f), TextAlignmentOptions.Center);
            Centre(_splashLab.rectTransform, new Vector2(900f, 28f), new Vector2(0f, -165f));
            _splashLab.characterSpacing = 3f;
            var labShadow = _splashLab.gameObject.AddComponent<Shadow>();
            labShadow.effectColor = new Color(0f, 0f, 0f, 0.60f);
            labShadow.effectDistance = new Vector2(2f, -2f);
            _splashLabBase = _splashLab.rectTransform.anchoredPosition;

            _splashMeta = CreateText(root, "SplashMeta", "АРХИВ · 1934", ResolveFont(smallFont), 12f, Muted, TextAlignmentOptions.Left);
            var metaRect = _splashMeta.rectTransform;
            metaRect.anchorMin = new Vector2(0f, 0f);
            metaRect.anchorMax = new Vector2(0f, 0f);
            metaRect.pivot = new Vector2(0f, 0.5f);
            metaRect.sizeDelta = new Vector2(500f, 24f);
            metaRect.anchoredPosition = new Vector2(48f, 40f);
            _splashMeta.characterSpacing = 3f;

            _splashSkip = CreateText(root, "SplashSkip", "ПРОПУСТИТЬ · ПРОБЕЛ / КЛИК", ResolveFont(smallFont), 13f, Cream, TextAlignmentOptions.Right);
            var skipRect = _splashSkip.rectTransform;
            skipRect.anchorMin = new Vector2(1f, 0f);
            skipRect.anchorMax = new Vector2(1f, 0f);
            skipRect.pivot = new Vector2(1f, 0.5f);
            skipRect.sizeDelta = new Vector2(600f, 24f);
            skipRect.anchoredPosition = new Vector2(-48f, 40f);
            _splashSkip.characterSpacing = 3f;

            var sweepRect = CreateRect("SplashSweep", root);
            Centre(sweepRect, new Vector2(260f, 700f), new Vector2(-1100f, 60f));
            sweepRect.localRotation = Quaternion.Euler(0f, 0f, -12f);
            _splashSweep = sweepRect.gameObject.AddComponent<Image>();
            _splashSweep.sprite = CreateSweepSprite();
            _splashSweep.color = new Color(1f, 0.92f, 0.72f, 0f);
            _splashSweep.raycastTarget = false;

            var grainRect = CreateRect("SplashGrain", root);
            Stretch(grainRect);
            _splashGrain = grainRect.gameObject.AddComponent<RawImage>();
            _splashGrain.texture = CreateNoiseTexture(128);
            _splashGrain.color = new Color(1f, 1f, 1f, 0.008f);
            _splashGrain.uvRect = new Rect(0f, 0f, 8f, 4.5f);
            _splashGrain.raycastTarget = false;

            var flickerRect = CreateRect("SplashFlicker", root);
            Stretch(flickerRect);
            _splashFlicker = flickerRect.gameObject.AddComponent<Image>();
            _splashFlicker.color = new Color(0f, 0f, 0f, 1f);
            _splashFlicker.raycastTarget = false;

            SetTextAlpha(_splashOverline, 0f);
            SetTextAlpha(_splashTitle, 0f);
            SetTextAlpha(_splashSubtitle, 0f);
            SetTextAlpha(_splashLab, 0f);
            SetTextAlpha(_splashMeta, 0f);
            SetTextAlpha(_splashSkip, 0f);
        }

        private IEnumerator SplashRoutine()
        {
            if (_splashRoot == null) yield break;

            _splashGroup.alpha = 1f;
            _splashGroup.interactable = true;
            _splashGroup.blocksRaycasts = true;
            float duration = Mathf.Max(4.6f, splashDuration);
            float t = 0f;
            Quaternion startRot = Quaternion.LookRotation((splashViewTarget - splashViewPosition).normalized);
            Quaternion endRot = Quaternion.LookRotation((menuViewTarget - menuViewPosition).normalized);

            while (t < duration && !_skipSplash)
            {
                t += Time.unscaledDeltaTime;
                _splashElapsed = t;

                float barT = EaseOutCubic(Mathf.Clamp01(t / 0.60f));
                float barHeight = Mathf.Lerp(0f, 92f, barT);
                _splashTopBar.sizeDelta = new Vector2(0f, barHeight);
                _splashBottomBar.sizeDelta = new Vector2(0f, barHeight);

                float metaT = EaseOutCubic(Mathf.Clamp01((t - 0.45f) / 0.50f));
                SetTextAlpha(_splashMeta, metaT * 0.80f);

                float overT = EaseOutCubic(Mathf.Clamp01((t - 0.55f) / 0.60f));
                SetTextAlpha(_splashOverline, overT);
                _splashOverline.characterSpacing = Mathf.Lerp(14f, 8f, overT);
                _splashOverline.rectTransform.anchoredPosition = _splashOverlineBase + new Vector2(0f, -8f * (1f - overT));

                float titleT = EaseOutCubic(Mathf.Clamp01((t - 0.70f) / 0.75f));
                SetTextAlpha(_splashTitle, titleT);
                _splashTitle.characterSpacing = Mathf.Lerp(18f, 4f, titleT);
                _splashTitle.rectTransform.anchoredPosition = _splashTitleBase + new Vector2(0f, -12f * (1f - titleT));
                _splashTitle.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.03f, 1f, titleT);

                float ruleT = EaseOutCubic(Mathf.Clamp01((t - 1.15f) / 0.45f));
                _splashLine.rectTransform.localScale = new Vector3(ruleT, 1f, 1f);

                float subT = EaseOutCubic(Mathf.Clamp01((t - 1.30f) / 0.58f));
                SetTextAlpha(_splashSubtitle, subT);
                _splashSubtitle.characterSpacing = Mathf.Lerp(9f, 5f, subT);
                _splashSubtitle.rectTransform.anchoredPosition = _splashSubtitleBase + new Vector2(0f, -8f * (1f - subT));

                float labT = EaseOutCubic(Mathf.Clamp01((t - 1.55f) / 0.50f));
                SetTextAlpha(_splashLab, labT);
                _splashLab.rectTransform.anchoredPosition = _splashLabBase + new Vector2(0f, -6f * (1f - labT));

                float skipT = EaseOutCubic(Mathf.Clamp01((t - 2.55f) / 0.50f));
                float skipPulse = 0.78f + 0.10f * Mathf.Sin(Time.unscaledTime * 1.8f);
                SetTextAlpha(_splashSkip, skipT * skipPulse);

                float sweepT = Mathf.Clamp01((t - 2.15f) / 0.75f);
                if (sweepT > 0f && sweepT < 1f)
                {
                    float sweepEase = EaseInOutCubic(sweepT);
                    _splashSweep.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-1100f, 1100f, sweepEase), 60f);
                    _splashSweep.color = new Color(1f, 0.92f, 0.72f, Mathf.Sin(sweepT * Mathf.PI) * 0.09f);
                }
                else
                {
                    _splashSweep.color = new Color(1f, 0.92f, 0.72f, 0f);
                }

                float flicker = 0f;
                if (t < 0.10f)
                {
                    flicker = 1f;
                }
                else if (t < 0.40f)
                {
                    float n = Mathf.PerlinNoise(t * 42f, 9.1f);
                    flicker = Mathf.Lerp(1f, 0f, Mathf.Clamp01((t - 0.10f) / 0.30f)) * (0.70f + 0.30f * n);
                }
                _splashFlicker.color = new Color(0f, 0f, 0f, Mathf.Clamp01(flicker));

                Rect grainUv = _splashGrain.uvRect;
                grainUv.x = Mathf.Repeat(Time.unscaledTime * 0.55f, 1f);
                grainUv.y = Mathf.Repeat(Time.unscaledTime * 0.37f, 1f);
                _splashGrain.uvRect = grainUv;

                if (menuCamera != null)
                {
                    float camP = EaseInOutCubic(Mathf.Clamp01((t - 0.10f) / Mathf.Max(0.1f, duration - 0.60f)));
                    Vector3 pos = Vector3.Lerp(splashViewPosition, menuViewPosition, camP);
                    Vector3 target = Vector3.Lerp(splashViewTarget, menuViewTarget, camP);
                    pos += Vector3.up * (Mathf.Sin(camP * Mathf.PI) * 0.025f);
                    float fov = Mathf.Lerp(splashFov, menuFov, camP) - Mathf.Sin(camP * Mathf.PI) * 1.2f;
                    Quaternion rot = Quaternion.Slerp(startRot, endRot, camP);
                    menuCamera.transform.position = pos;
                    menuCamera.transform.rotation = rot;
                    menuCamera.fieldOfView = fov;
                }

                yield return null;
            }

            _splashEnding = true;
            Vector3 fadeFrom = menuCamera != null ? menuCamera.transform.position : menuViewPosition;
            Quaternion fadeFromRot = menuCamera != null ? menuCamera.transform.rotation : Quaternion.identity;
            float fadeFromFov = menuCamera != null ? menuCamera.fieldOfView : menuFov;

            float fade = 0.75f;
            for (float f = 0f; f < fade; f += Time.unscaledDeltaTime)
            {
                float k = EaseInOutCubic(Mathf.Clamp01(f / fade));
                _splashGroup.alpha = 1f - k;
                _menuGroup.alpha = k;

                float outBar = Mathf.Lerp(92f, 0f, k);
                _splashTopBar.sizeDelta = new Vector2(0f, outBar);
                _splashBottomBar.sizeDelta = new Vector2(0f, outBar);

                if (_splashAudio != null) _splashAudio.volume = Mathf.Lerp(0.50f, 0f, k);

                if (menuCamera != null)
                {
                    menuCamera.transform.position = Vector3.Lerp(fadeFrom, menuViewPosition, k);
                    menuCamera.transform.rotation = Quaternion.Slerp(fadeFromRot, _baseRotation, k);
                    menuCamera.fieldOfView = Mathf.Lerp(fadeFromFov, menuFov, k);
                }
                yield return null;
            }

            if (menuCamera != null)
            {
                menuCamera.transform.position = menuViewPosition;
                menuCamera.transform.rotation = _baseRotation;
                menuCamera.fieldOfView = menuFov;
            }
            if (_splashAudio != null)
            {
                _splashAudio.Stop();
                _splashAudio.volume = 0.50f;
            }
            _fade.color = Color.clear;
            _splashGroup.alpha = 0f;
            _splashGroup.interactable = false;
            _splashGroup.blocksRaycasts = false;
            _splashRoot.SetActive(false);
            _menuGroup.alpha = 1f;
            _menuGroup.interactable = true;
            _menuGroup.blocksRaycasts = true;
            _splashActive = false;
            _menuActive = true;
        }

        private static float EaseOutCubic(float x)
        {
            x = Mathf.Clamp01(x);
            return 1f - Mathf.Pow(1f - x, 3f);
        }

        private static float EaseInOutCubic(float x)
        {
            x = Mathf.Clamp01(x);
            return x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) * 0.5f;
        }

        private static void SetTextAlpha(TMP_Text text, float alpha)
        {
            if (text == null) return;
            Color c = text.color;
            c.a = alpha;
            text.color = c;
        }

        private static void Centre(RectTransform rect, Vector2 size, Vector2 position)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static Sprite CreateVignetteSprite()
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "SplashVignette";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = ((float)x / (size - 1) - 0.5f) * 2f;
                    float ny = ((float)y / (size - 1) - 0.5f) * 2f;
                    float d = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny) / 1.414f);
                    float a = Mathf.Clamp01((d - 0.18f) / 0.82f);
                    a = a * a * 0.82f;
                    pixels[y * size + x] = new Color32(0, 0, 0, (byte)(a * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        private static Sprite CreateSweepSprite()
        {
            const int width = 128;
            const int height = 64;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = "SplashSweep";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float vertical = Mathf.Sin((float)y / (height - 1) * Mathf.PI);
                for (int x = 0; x < width; x++)
                {
                    float nx = (float)x / (width - 1) * 2f - 1f;
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(nx)), 2.4f);
                    alpha *= 0.35f + 0.65f * vertical;
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        private static Sprite CreateCenterScrimSprite()
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "SplashCenterScrim";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = ((float)y / (size - 1) - 0.5f) * 2f;
                float vertical = Mathf.Exp(-(ny * ny) / 0.20f);
                for (int x = 0; x < size; x++)
                {
                    float nx = ((float)x / (size - 1) - 0.5f) * 2f;
                    float horizontal = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - Mathf.Abs(nx)));
                    float alpha = vertical * horizontal * 0.92f;
                    pixels[y * size + x] = new Color32(0, 0, 0, (byte)(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        private static Texture2D CreateNoiseTexture(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "SplashGrain";
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            uint state = 0x9E3779B9u;
            for (int i = 0; i < pixels.Length; i++)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                byte v = (byte)(state & 0xFFu);
                pixels[i] = new Color32(v, v, v, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private GameObject CreateModal(RectTransform root, string name, Vector2 size, string title)
        {
            var backdrop = CreateRect(name, root);
            Stretch(backdrop);
            var dim = backdrop.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.62f);
            dim.raycastTarget = true;

            var panel = CreateRect("Panel", backdrop);
            panel.anchorMin = new Vector2(0.5f, 0.5f);
            panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = size;
            panel.anchoredPosition = Vector2.zero;
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.color = new Color(0.045f, 0.050f, 0.045f, 0.98f);

            AddBorder(panel, new Vector2(0f, size.y * 0.5f - 2f), new Vector2(size.x, 4f));
            AddBorder(panel, new Vector2(0f, -size.y * 0.5f + 2f), new Vector2(size.x, 4f));
            AddBorder(panel, new Vector2(-size.x * 0.5f + 2f, 0f), new Vector2(4f, size.y));
            AddBorder(panel, new Vector2(size.x * 0.5f - 2f, 0f), new Vector2(4f, size.y));

            var titleText = CreateText(panel, "PanelTitle", title, ResolveFont(titleFont), 34f, Brass, TextAlignmentOptions.Center);
            titleText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            titleText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            titleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            titleText.rectTransform.sizeDelta = new Vector2(600f, 56f);
            titleText.rectTransform.anchoredPosition = new Vector2(0f, -38f);
            titleText.characterSpacing = 5f;

            return backdrop.gameObject;
        }

        private void AddBorder(RectTransform panel, Vector2 position, Vector2 size)
        {
            var border = CreateRect("Border", panel);
            border.anchorMin = new Vector2(0.5f, 0.5f);
            border.anchorMax = new Vector2(0.5f, 0.5f);
            border.pivot = new Vector2(0.5f, 0.5f);
            border.sizeDelta = size;
            border.anchoredPosition = position;
            border.gameObject.AddComponent<Image>().color = new Color(0.55f, 0.42f, 0.20f, 0.55f);
            border.GetComponent<Image>().raycastTarget = false;
        }

        private Button CreateMenuButton(Transform parent, string name, string text, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            var rect = CreateRect(name, parent);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(482f, 62f);
            rect.anchoredPosition = position;

            var background = rect.gameObject.AddComponent<Image>();
            background.color = Ink;
            background.raycastTarget = true;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.55f, 1.30f, 0.85f, 1f);
            colors.pressedColor = new Color(1.95f, 1.55f, 0.95f, 1f);
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(() => { PlayClick(); action(); });

            var accent = CreateRect("Accent", rect);
            accent.anchorMin = new Vector2(0f, 0f);
            accent.anchorMax = new Vector2(0f, 1f);
            accent.pivot = new Vector2(0f, 0.5f);
            accent.sizeDelta = new Vector2(4f, 0f);
            accent.anchoredPosition = Vector2.zero;
            var accentImage = accent.gameObject.AddComponent<Image>();
            accentImage.color = Brass;
            accentImage.raycastTarget = false;

            var label = CreateText(rect, "Label", text, ResolveFont(bodyFont), 23f, Cream, TextAlignmentOptions.MidlineLeft);
            var labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(26f, 0f);
            labelRect.offsetMax = new Vector2(-18f, 0f);
            label.characterSpacing = 2f;
            label.raycastTarget = false;

            return button;
        }

        private Button CreateSmallButton(Transform parent, string name, string text, Vector2 position, Vector2 size)
        {
            var rect = CreateRect(name, parent);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            var background = rect.gameObject.AddComponent<Image>();
            background.color = new Color(0.115f, 0.110f, 0.085f, 1f);
            background.raycastTarget = true;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.6f, 1.35f, 0.9f, 1f);
            colors.pressedColor = new Color(2f, 1.6f, 1f, 1f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            var label = CreateText(rect, "Label", text, ResolveFont(bodyFont), 19f, Cream, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            label.characterSpacing = 2f;
            label.raycastTarget = false;

            var underline = CreateRect("Underline", rect);
            underline.anchorMin = new Vector2(0f, 0f);
            underline.anchorMax = new Vector2(1f, 0f);
            underline.pivot = new Vector2(0.5f, 0f);
            underline.sizeDelta = new Vector2(0f, 2f);
            underline.anchoredPosition = new Vector2(0f, 1f);
            var underlineImage = underline.gameObject.AddComponent<Image>();
            underlineImage.color = new Color(Brass.r, Brass.g, Brass.b, 0.5f);
            underlineImage.raycastTarget = false;
            return button;
        }

        private Slider BuildSlider(RectTransform rect, float value)
        {
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.value = value;

            var background = CreateRect("Background", rect);
            background.anchorMin = new Vector2(0f, 0.5f);
            background.anchorMax = new Vector2(1f, 0.5f);
            background.pivot = new Vector2(0.5f, 0.5f);
            background.sizeDelta = new Vector2(0f, 8f);
            background.anchoredPosition = Vector2.zero;
            var bgImage = background.gameObject.AddComponent<Image>();
            bgImage.color = new Color(0.12f, 0.12f, 0.10f, 1f);
            bgImage.raycastTarget = false;

            var fillArea = CreateRect("Fill Area", rect);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.pivot = new Vector2(0.5f, 0.5f);
            fillArea.sizeDelta = new Vector2(-10f, 8f);
            fillArea.anchoredPosition = Vector2.zero;

            var fill = CreateRect("Fill", fillArea);
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(1f, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = Brass;
            fillImage.raycastTarget = false;

            var handleArea = CreateRect("Handle Slide Area", rect);
            handleArea.anchorMin = new Vector2(0f, 0f);
            handleArea.anchorMax = new Vector2(1f, 1f);
            handleArea.offsetMin = new Vector2(10f, 0f);
            handleArea.offsetMax = new Vector2(-10f, 0f);

            var handle = CreateRect("Handle", handleArea);
            handle.anchorMin = new Vector2(0f, 0.5f);
            handle.anchorMax = new Vector2(0f, 0.5f);
            handle.pivot = new Vector2(0.5f, 0.5f);
            handle.sizeDelta = new Vector2(18f, 30f);
            handle.anchoredPosition = Vector2.zero;
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = Cream;
            handleImage.raycastTarget = true;

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            return slider;
        }

        private TextMeshProUGUI CreateText(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions alignment)
        {
            var rect = CreateRect(name, parent);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private TMP_FontAsset ResolveFont(TMP_FontAsset font)
        {
            if (font != null) return font;
            if (TMP_Settings.defaultFontAsset != null) return TMP_Settings.defaultFontAsset;
            return null;
        }

        private static Sprite CreateGradientSprite()
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "MenuGradient";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / (size - 1);
                    float ny = (float)y / (size - 1);
                    float left = Mathf.Clamp01(1f - nx / 0.64f);
                    float bottom = Mathf.Clamp01(1f - ny / 0.36f);
                    float alpha = 0.58f * Mathf.Pow(left, 1.25f) + 0.10f * Mathf.Pow(bottom, 1.4f) + 0.03f;
                    alpha = Mathf.Clamp01(alpha);
                    pixels[y * size + x] = new Color32(18, 20, 18, (byte)(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private static string QualityLabel(int level)
        {
            string[] names = QualitySettings.names;
            if (names == null || names.Length == 0) return "—";
            level = Mathf.Clamp(level, 0, names.Length - 1);
            switch (names[level])
            {
                case "Very Low": return "ОЧЕНЬ НИЗКОЕ";
                case "Low": return "НИЗКОЕ";
                case "Medium": return "СРЕДНЕЕ";
                case "High": return "ВЫСОКОЕ";
                case "Very High": return "ОЧЕНЬ ВЫСОКОЕ";
                case "Ultra": return "УЛЬТРА";
                default: return names[level].ToUpperInvariant();
            }
        }

        private void OpenSettings()
        {
            if (_controlsPanel != null) _controlsPanel.SetActive(false);
            if (_lorePanel != null) _lorePanel.SetActive(false);
            _settingsPanel.SetActive(true);
            _volumeSlider.SetValueWithoutNotify(AudioListener.volume);
            _volumeValue.text = Mathf.RoundToInt(AudioListener.volume * 100f) + "%";
            _qualityValue.text = QualityLabel(_qualityLevel);
            _fullscreenValue.text = _fullscreen ? "ВКЛ" : "ВЫКЛ";
        }

        private void OpenControls()
        {
            if (_settingsPanel != null) _settingsPanel.SetActive(false);
            if (_lorePanel != null) _lorePanel.SetActive(false);
            _controlsPanel.SetActive(true);
        }

        private void OpenLore()
        {
            if (_settingsPanel != null) _settingsPanel.SetActive(false);
            if (_controlsPanel != null) _controlsPanel.SetActive(false);
            if (_lorePanel != null) _lorePanel.SetActive(true);
        }

        private void ClosePanels()
        {
            if (_settingsPanel != null) _settingsPanel.SetActive(false);
            if (_controlsPanel != null) _controlsPanel.SetActive(false);
            if (_lorePanel != null) _lorePanel.SetActive(false);
        }

        private void StartGame()
        {
            if (_busy) return;
            StartCoroutine(StartGameRoutine());
        }

        private IEnumerator StartGameRoutine()
        {
            _busy = true;
            _menuGroup.interactable = false;
            _menuGroup.blocksRaycasts = false;
            _fade.raycastTarget = true;

            for (float t = 0f; t < 0.38f; t += Time.unscaledDeltaTime)
            {
                _fade.color = new Color(0f, 0f, 0f, Mathf.Clamp01(t / 0.38f));
                yield return null;
            }
            _fade.color = Color.black;

            _menuActive = false;
            if (menuVolume != null) menuVolume.weight = 0f;
            if (gameFlow != null) gameFlow.enabled = true;
            if (_prepNote != null) _prepNote.enabled = true;
            yield return null;
            yield return new WaitForSecondsRealtime(0.12f);

            _menuGroup.alpha = 0f;
            _menuGroup.gameObject.SetActive(false);

            for (float t = 0f; t < 0.65f; t += Time.unscaledDeltaTime)
            {
                _fade.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(t / 0.65f));
                yield return null;
            }
            _fade.color = new Color(0f, 0f, 0f, 0f);
            _fade.raycastTarget = false;
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void PlayClick()
        {
            if (_clickSource != null && _clickSource.clip != null)
                _clickSource.PlayOneShot(_clickSource.clip, 0.7f);
        }
    }
}
