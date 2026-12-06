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
        private RectTransform _ballTrailDot;
        private RectTransform _ballDot;
        private Image _goalFlashImg;
        private Image _bannerBg;
        private Text _bannerText;
        private bool _usingCustomStadiumArt;

        public static TacticalPitchView Build(Transform parent, Color homeColor, Color awayColor)
        {
            Sprite customStadium = UIStyle.LoadArtSprite("pitch_stadium_2d");
            Image pitchImg = UIStyle.CreatePanel("TacticalPitch", parent, Color.white, false);
            pitchImg.sprite = customStadium != null ? customStadium : UIStyle.PitchSprite;
            pitchImg.preserveAspect = false;

            LayoutElement le = pitchImg.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 520f;
            le.preferredHeight = 540f;

            TacticalPitchView view = pitchImg.gameObject.AddComponent<TacticalPitchView>();
            view.Initialize(pitchImg.rectTransform, homeColor, awayColor, customStadium != null);
            return view;
        }

        private void Initialize(RectTransform area, Color homeColor, Color awayColor, bool customStadium)
        {
            _pitchArea = area;
            _usingCustomStadiumArt = customStadium;

            for (int i = 0; i < 11; i++)
            {
                _homeDots[i] = CreateJerseyDot($"Home_{i}", homeColor, (i + 1).ToString(), 30f);
                _awayDots[i] = CreateJerseyDot($"Away_{i}", awayColor, (i + 1).ToString(), 30f);
            }

            // Gold halo highlighting the user's player
            RectTransform ringRt = UIStyle.CreateRect("UserRing", _pitchArea);
            Image ringImg = ringRt.gameObject.AddComponent<Image>();
            ringImg.sprite = UIStyle.RingSprite;
            ringImg.color = UIStyle.AccentGold;
            ringImg.raycastTarget = false;
            ringRt.sizeDelta = new Vector2(52f, 52f);
            _userRing = ringRt;

            // Ball motion trail + ball
            _ballTrailDot = CreateSimpleDot("BallTrail", new Color(1f, 0.96f, 0.72f, 0.45f), 16f);
            _ballDot = CreateSimpleDot("Ball", Color.white, 19f);

            // Goal Celebration Flash Overlay
            _goalFlashImg = UIStyle.CreatePanel("GoalFlash", _pitchArea, new Color(1f, 0.85f, 0.25f, 0f), false);
            _goalFlashImg.raycastTarget = false;
            UIStyle.StretchFill(_goalFlashImg.rectTransform);

            // Event Callout Banner
            _bannerBg = UIStyle.CreatePanel("EventBanner", _pitchArea, new Color(0.05f, 0.08f, 0.15f, 0.92f), true);
            _bannerBg.rectTransform.anchorMin = new Vector2(0.15f, 0.39f);
            _bannerBg.rectTransform.anchorMax = new Vector2(0.85f, 0.61f);
            _bannerBg.rectTransform.offsetMin = Vector2.zero;
            _bannerBg.rectTransform.offsetMax = Vector2.zero;

            _bannerText = UIStyle.CreateText("BannerText", _bannerBg.transform, "", 36, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.StretchFill(_bannerText.rectTransform);
            _bannerBg.gameObject.SetActive(false);
        }

        private RectTransform CreateJerseyDot(string name, Color col, string jerseyNum, float size)
        {
            // Dark outline disc for sharp contrast over lush grass
            RectTransform outer = UIStyle.CreateRect(name, _pitchArea);
            Image outerImg = outer.gameObject.AddComponent<Image>();
            outerImg.sprite = UIStyle.CircleSprite;
            outerImg.color = new Color(0.05f, 0.08f, 0.14f, 0.95f);
            outerImg.raycastTarget = false;
            outer.sizeDelta = new Vector2(size + 5f, size + 5f);

            RectTransform inner = UIStyle.CreateRect("Fill", outer);
            Image innerImg = inner.gameObject.AddComponent<Image>();
            innerImg.sprite = UIStyle.CircleSprite;
            innerImg.color = col;
            innerImg.raycastTarget = false;
            UIStyle.StretchFill(inner, 2.5f, 2.5f, 2.5f, 2.5f);

            float lum = col.r * 0.299f + col.g * 0.587f + col.b * 0.114f;
            Color txtCol = lum > 0.65f ? UIStyle.BgCanvas : Color.white;
            Text num = UIStyle.CreateText("Num", inner, jerseyNum, 15, txtCol, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.StretchFill(num.rectTransform);

            return outer;
        }

        private RectTransform CreateSimpleDot(string name, Color col, float size)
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

            if (sim.UserOnPitch && !sim.Context.isManagerMatch)
            {
                _userRing.gameObject.SetActive(true);
                Vector2 userPos = sim.Context.userIsHome
                    ? sim.HomePositions[sim.UserDotIndex]
                    : sim.AwayPositions[sim.UserDotIndex];
                SetNormalizedPos(_userRing, userPos);
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 6.5f) * 0.14f;
                _userRing.localScale = new Vector3(pulse, pulse, 1f);
            }
            else
            {
                _userRing.gameObject.SetActive(false);
            }

            SetNormalizedPos(_ballTrailDot, sim.PrevBallPosition);
            SetNormalizedPos(_ballDot, sim.BallPosition);

            if (_goalFlashImg != null)
            {
                float alpha = sim.GoalFlashTimer > 0f ? Mathf.Clamp01(sim.GoalFlashTimer * 0.32f) : 0f;
                _goalFlashImg.color = new Color(1f, 0.88f, 0.25f, alpha);
            }

            bool showBanner = sim.BannerTimer > 0f && !string.IsNullOrEmpty(sim.LastBannerText);
            _bannerBg.gameObject.SetActive(showBanner);
            if (showBanner) _bannerText.text = sim.LastBannerText;
        }

        private void SetNormalizedPos(RectTransform rt, Vector2 norm)
        {
            // Keep dots cleanly inside the turf lines (inset further when stadium stands surround pitch)
            float minX = _usingCustomStadiumArt ? 0.12f : 0.05f;
            float maxX = _usingCustomStadiumArt ? 0.88f : 0.95f;
            float minY = _usingCustomStadiumArt ? 0.16f : 0.08f;
            float maxY = _usingCustomStadiumArt ? 0.84f : 0.92f;

            float nx = Mathf.Lerp(minX, maxX, Mathf.Clamp01(norm.x));
            float ny = Mathf.Lerp(minY, maxY, Mathf.Clamp01(norm.y));
            rt.anchorMin = new Vector2(nx, ny);
            rt.anchorMax = new Vector2(nx, ny);
            rt.anchoredPosition = Vector2.zero;
        }
    }
}
