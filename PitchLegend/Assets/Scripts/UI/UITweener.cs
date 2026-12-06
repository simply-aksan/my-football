using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PitchLegend.UI
{
    public class ButtonPunch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Vector3 _targetScale = Vector3.one;

        private void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Mathf.Clamp01(Time.unscaledDeltaTime * 22f));
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _targetScale = new Vector3(0.95f, 0.95f, 1f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _targetScale = Vector3.one;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _targetScale = Vector3.one;
        }
    }

    public class PanelFadeIn : MonoBehaviour
    {
        private CanvasGroup _cg;
        private float _elapsed;
        private const float Duration = 0.14f;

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
            _cg.alpha = 0.15f;
        }

        private void Update()
        {
            if (_cg == null || _elapsed >= Duration) return;
            _elapsed += Time.unscaledDeltaTime;
            _cg.alpha = Mathf.Clamp01(0.15f + (_elapsed / Duration) * 0.85f);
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
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private static readonly Vector2Int[] Presets =
        {
            new Vector2Int(405, 720),
            new Vector2Int(486, 864),
            new Vector2Int(540, 960)
        };
#endif

#pragma warning disable CS0414
        private int _presetIdx = 1; // 486x864 fits safely on 1080p laptops with taskbar!
#pragma warning restore CS0414
        public System.Action OnEscapePressed;

        private void Start()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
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
}
