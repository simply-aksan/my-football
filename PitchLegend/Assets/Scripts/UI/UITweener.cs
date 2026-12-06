using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PitchLegend.UI
{
    public class ButtonPunch : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool PlaySound = true;
        private Vector3 _targetScale = Vector3.one;
        private bool _hovering;

        private void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Mathf.Clamp01(Time.unscaledDeltaTime * 24f));
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovering = true;
            _targetScale = new Vector3(1.018f, 1.018f, 1f);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _targetScale = new Vector3(0.955f, 0.935f, 1f);
            if (PlaySound) UISoundFX.PlayClick();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _targetScale = _hovering ? new Vector3(1.015f, 1.015f, 1f) : Vector3.one;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovering = false;
            _targetScale = Vector3.one;
        }
    }

    // Subtle AAA game CTA breathing pulse (motion-safe < 2.5% amplitude)
    public class PulseGlow : MonoBehaviour
    {
        public float Speed = 2.8f;
        public float ScaleAmp = 0.018f;
        public float AlphaMin = 0.72f;
        public float AlphaMax = 1.0f;
        public bool AnimateAlpha = false;
        private Graphic _graphic;

        private void Awake() => _graphic = GetComponent<Graphic>();

        private void Update()
        {
            float s = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Speed);
            if (ScaleAmp > 0f)
            {
                float sc = 1f + (s - 0.5f) * 2f * ScaleAmp;
                transform.localScale = new Vector3(sc, sc, 1f);
            }
            if (AnimateAlpha && _graphic != null)
            {
                Color c = _graphic.color;
                c.a = Mathf.Lerp(AlphaMin, AlphaMax, s);
                _graphic.color = c;
            }
        }
    }

    // Diagonal light-sweep gloss highlight for Hero CTA buttons & Legend cards
    public class SheenSweep : MonoBehaviour
    {
        public float Period = 3.6f;
        public float SweepDuration = 0.65f;
        private RectTransform _bar;

        public void Init(RectTransform bar) => _bar = bar;

        private void Update()
        {
            if (_bar == null) return;
            float cycle = Time.unscaledTime % Period;
            if (cycle <= SweepDuration)
            {
                float t = cycle / SweepDuration;
                float x = Mathf.Lerp(-0.35f, 1.35f, t);
                _bar.anchorMin = new Vector2(x - 0.14f, 0f);
                _bar.anchorMax = new Vector2(x + 0.14f, 1f);
                _bar.gameObject.SetActive(true);
            }
            else if (_bar.gameObject.activeSelf)
            {
                _bar.gameObject.SetActive(false);
            }
        }
    }

    public class PanelFadeIn : MonoBehaviour
    {
        private CanvasGroup _cg;
        private float _elapsed;
        private const float Duration = 0.16f;

        private void Awake()
        {
            _cg = GetComponent<CanvasGroup>();
            if (_cg == null) _cg = gameObject.AddComponent<CanvasGroup>();
        }

        private void OnEnable()
        {
            Play();
        }

        public void Play()
        {
            if (_cg == null) _cg = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
            _elapsed = 0f;
            _cg.alpha = 0.12f;
        }

        private void Update()
        {
            if (_cg == null || _elapsed >= Duration) return;
            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / Duration);
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);
            _cg.alpha = Mathf.Clamp01(0.12f + easeOut * 0.88f);
        }
    }

    public class SmoothProgressBar : MonoBehaviour
    {
        private RectTransform _fillRt;
        private float _targetValue = 1f;
        private float _currentValue = 1f;

        public void Init(RectTransform fillRt, float initial)
        {
            _fillRt = fillRt;
            _currentValue = Mathf.Clamp01(initial);
            _targetValue = _currentValue;
            Apply();
        }

        public void SetTarget(float norm)
        {
            _targetValue = Mathf.Clamp01(norm);
        }

        private void Update()
        {
            if (_fillRt == null) return;
            if (Mathf.Abs(_currentValue - _targetValue) < 0.002f)
            {
                if (_currentValue != _targetValue) { _currentValue = _targetValue; Apply(); }
                return;
            }
            _currentValue = Mathf.Lerp(_currentValue, _targetValue, Mathf.Clamp01(Time.unscaledDeltaTime * 10f));
            Apply();
        }

        private void Apply()
        {
            _fillRt.anchorMax = new Vector2(_currentValue, 1f);
        }
    }

    public class DesktopPortraitPreviewController : MonoBehaviour
    {
        private static readonly Vector2Int[] Presets =
        {
            new Vector2Int(405, 720),
            new Vector2Int(486, 864),
            new Vector2Int(540, 960)
        };

#pragma warning disable CS0414
        private int _presetIdx = 1; // 486x864 fits safely on 1080p laptops with taskbar!
#pragma warning restore CS0414
        public System.Action OnEscapePressed;

        private void Start()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "--ui-audit-capture") return;
            int maxH = Screen.currentResolution.height > 0 ? Screen.currentResolution.height - 96 : 900;
            if (maxH < 864) _presetIdx = 0;
            ApplyPreset();
#endif
        }

        private void Update()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.F1))
            {
                _presetIdx = (_presetIdx + 1) % Presets.Length;
                ApplyPreset();
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                OnEscapePressed?.Invoke();
            }
#endif
        }

        private void ApplyPreset()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            Vector2Int p = Presets[_presetIdx];
            Screen.SetResolution(p.x, p.y, FullScreenMode.Windowed);
#endif
        }
    }

    // Locks wide/maximized desktop windows to a crisp centered 9:16 (1080x1920) mobile viewport,
    // while allowing native portrait phones (9:16, 9:19.5, 9:20) to fill edge-to-edge cleanly.
    public class ResponsivePortraitViewport : MonoBehaviour
    {
        private CanvasScaler _scaler;
        private RectTransform _safeRoot;
        private Image _bezelFrame;
        private GameObject _wideHint;
        private int _lastW = -1;
        private int _lastH = -1;

        public void Init(CanvasScaler scaler, RectTransform safeRoot, Image bezelFrame)
        {
            _scaler = scaler;
            _safeRoot = safeRoot;
            _bezelFrame = bezelFrame;
        }

        public void SetWideHint(GameObject hintGo)
        {
            _wideHint = hintGo;
            UpdateWideHintVisibility();
        }

        public void ApplyNow()
        {
            _lastW = -1;
            _lastH = -1;
            Update();
        }

        private void Update()
        {
            if (_safeRoot == null || _scaler == null) return;
            int w = Screen.width;
            int h = Screen.height;
            if (w <= 0 || h <= 0) return;
            if (w == _lastW && h == _lastH) return;
            _lastW = w;
            _lastH = h;

            float aspect = (float)w / h;
            bool isWideDesktop = aspect > 0.585f;

            if (isWideDesktop)
            {
                _scaler.matchWidthOrHeight = 1f; // Locks logical canvas height to 1920
                _safeRoot.anchorMin = new Vector2(0.5f, 0f);
                _safeRoot.anchorMax = new Vector2(0.5f, 1f);
                _safeRoot.pivot = new Vector2(0.5f, 0.5f);
                _safeRoot.anchoredPosition = Vector2.zero;
                _safeRoot.sizeDelta = new Vector2(1080f, 0f);

                if (_bezelFrame != null)
                {
                    _bezelFrame.gameObject.SetActive(true);
                    _bezelFrame.transform.SetSiblingIndex(_safeRoot.GetSiblingIndex());
                    _bezelFrame.rectTransform.anchorMin = new Vector2(0.5f, 0f);
                    _bezelFrame.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                    _bezelFrame.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    _bezelFrame.rectTransform.anchoredPosition = Vector2.zero;
                    _bezelFrame.rectTransform.sizeDelta = new Vector2(1086f, 0f);
                }
            }
            else
            {
                _scaler.matchWidthOrHeight = 0f; // Locks logical canvas width to 1080
                Rect safe = Screen.safeArea;
                if (safe.width > 0 && safe.height > 0)
                {
                    _safeRoot.anchorMin = new Vector2(safe.x / w, safe.y / h);
                    _safeRoot.anchorMax = new Vector2((safe.x + safe.width) / w, (safe.y + safe.height) / h);
                }
                else
                {
                    _safeRoot.anchorMin = Vector2.zero;
                    _safeRoot.anchorMax = Vector2.one;
                }
                _safeRoot.pivot = new Vector2(0.5f, 0.5f);
                _safeRoot.offsetMin = Vector2.zero;
                _safeRoot.offsetMax = Vector2.zero;

                if (_bezelFrame != null) _bezelFrame.gameObject.SetActive(false);
            }

            UpdateWideHintVisibility();
            Canvas.ForceUpdateCanvases();
        }

        private void UpdateWideHintVisibility()
        {
            if (_wideHint == null || Screen.height <= 0) return;
            float aspect = (float)Screen.width / Screen.height;
            _wideHint.SetActive(aspect > 0.72f);
        }
    }
}
