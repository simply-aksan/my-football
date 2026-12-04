using UnityEngine;
using UnityEngine.UI;
using PitchLegend.Simulation;

namespace PitchLegend.UI
{
    public class TacticalPitchView : MonoBehaviour
    {
        private RectTransform _pitchArea;
        private readonly RectTransform[] _homeDots = new RectTransform[11];
        private readonly RectTransform[] _awayDots = new RectTransform[11];
        private RectTransform _userRing;
        private RectTransform _ballDot;
        private Image _bannerBg;
        private Text _bannerText;

        public static TacticalPitchView Build(Transform parent, Color homeColor, Color awayColor)
        {
            Image pitchImg = UIStyle.CreatePanel("TacticalPitch", parent, Color.white, false);
            pitchImg.sprite = UIStyle.PitchSprite;
            pitchImg.preserveAspect = false;

            LayoutElement le = pitchImg.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 460f;
            le.preferredHeight = 480f;

            TacticalPitchView view = pitchImg.gameObject.AddComponent<TacticalPitchView>();
            view.Initialize(pitchImg.rectTransform, homeColor, awayColor);
            return view;
        }

        private void Initialize(RectTransform area, Color homeColor, Color awayColor)
        {
            _pitchArea = area;

            for (int i = 0; i < 11; i++)
            {
                _homeDots[i] = CreateDot($"Home_{i}", homeColor, 26f);
                _awayDots[i] = CreateDot($"Away_{i}", awayColor, 26f);
            }

            // Gold halo highlighting the user's player
            RectTransform ringRt = UIStyle.CreateRect("UserRing", _pitchArea);
            Image ringImg = ringRt.gameObject.AddComponent<Image>();
            ringImg.sprite = UIStyle.RingSprite;
            ringImg.color = UIStyle.AccentGold;
            ringImg.raycastTarget = false;
            ringRt.sizeDelta = new Vector2(46f, 46f);
            _userRing = ringRt;

            // Ball
            _ballDot = CreateDot("Ball", Color.white, 18f);

            // Event Callout Banner
            _bannerBg = UIStyle.CreatePanel("EventBanner", _pitchArea, new Color(0.05f, 0.08f, 0.14f, 0.88f), true);
            _bannerBg.rectTransform.anchorMin = new Vector2(0.18f, 0.40f);
            _bannerBg.rectTransform.anchorMax = new Vector2(0.82f, 0.60f);
            _bannerBg.rectTransform.offsetMin = Vector2.zero;
            _bannerBg.rectTransform.offsetMax = Vector2.zero;

            _bannerText = UIStyle.CreateText("BannerText", _bannerBg.transform, "", 36, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.StretchFill(_bannerText.rectTransform);
            _bannerBg.gameObject.SetActive(false);
        }

        private RectTransform CreateDot(string name, Color col, float size)
        {
            RectTransform rt = UIStyle.CreateRect(name, _pitchArea);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = UIStyle.CircleSprite;
            img.color = col;
            img.raycastTarget = false;
            rt.sizeDelta = new Vector2(size, size);
            return rt;
        }

        public void Sync(MatchSimulator sim)
        {
            if (sim == null || _pitchArea == null) return;

            for (int i = 0; i < 11; i++)
            {
                SetNormalizedPos(_homeDots[i], sim.HomePositions[i]);
                SetNormalizedPos(_awayDots[i], sim.AwayPositions[i]);
            }

            if (sim.UserOnPitch)
            {
                _userRing.gameObject.SetActive(true);
                Vector2 userPos = sim.Context.userIsHome
                    ? sim.HomePositions[sim.UserDotIndex]
                    : sim.AwayPositions[sim.UserDotIndex];
                SetNormalizedPos(_userRing, userPos);
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.12f;
                _userRing.localScale = new Vector3(pulse, pulse, 1f);
            }
            else
            {
                _userRing.gameObject.SetActive(false);
            }

            SetNormalizedPos(_ballDot, sim.BallPosition);

            bool showBanner = sim.BannerTimer > 0f && !string.IsNullOrEmpty(sim.LastBannerText);
            _bannerBg.gameObject.SetActive(showBanner);
            if (showBanner) _bannerText.text = sim.LastBannerText;
        }

        private void SetNormalizedPos(RectTransform rt, Vector2 norm)
        {
            // Keep dots within field margins
            float nx = Mathf.Lerp(0.05f, 0.95f, Mathf.Clamp01(norm.x));
            float ny = Mathf.Lerp(0.08f, 0.92f, Mathf.Clamp01(norm.y));
            rt.anchorMin = new Vector2(nx, ny);
            rt.anchorMax = new Vector2(nx, ny);
            rt.anchoredPosition = Vector2.zero;
        }
    }
}
