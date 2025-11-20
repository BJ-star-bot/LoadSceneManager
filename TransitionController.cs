// TransitionController.cs
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace game.loadscene
{
    /// <summary>
    /// 负责场景切换时的可视化过渡效果：
    /// 1) 黑幕淡入/淡出
    /// 2) 可选的加载进度UI（Slider + 百分比文本）
    /// 注意：本脚本只负责显示，不发起场景加载。
    /// </summary>
    public class TransitionController : MonoBehaviour
    {
        [Header("Fade(黑幕)")]
        [SerializeField] private Image fadeImage;         // 全屏Image，颜色=黑色、初始Alpha建议0
        [SerializeField] private float fadeDuration = 0.35f;
        [SerializeField] private AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        [Header("Loading UI（可选）")]
        [SerializeField] private CanvasGroup progressGroup;   // 包一层CanvasGroup，初始Alpha=0, 交互关
        [SerializeField] private Slider progressSlider;       // Min=0, Max=1
        [SerializeField] private TMP_Text percentText;        // 加载数值

        public bool IsFading { get; private set; }

        #region 绑定/初始化
        /// <summary>
        /// 运行时绑定进度UI（如果你不想在Inspector里拖）
        /// </summary>
        public void BindProgressUI(CanvasGroup group, Slider slider, TMP_Text percent)
        {
            progressGroup = group;
            progressSlider = slider;
            percentText = percent;
            InitProgressUI();
        }

        private void InitProgressUI()
        {
            if (progressGroup)
            {
                progressGroup.alpha = 0f;
                progressGroup.interactable = false;
                progressGroup.blocksRaycasts = false;
                if (!progressGroup.gameObject.activeSelf) progressGroup.gameObject.SetActive(true);
            }
            if (progressSlider) progressSlider.value = 0f;
            if (percentText) percentText.text = "0%";
        }

        private void Awake()
        {
            if (!fadeImage)
            {
                var img = GetComponentInChildren<Image>(true);
                if (img) fadeImage = img; // 兜底
            }
            InitProgressUI();
            EnsureHiddenAtAwake();
        }
        #endregion

        #region Fade API
        /// <summary> 黑幕淡入（由透明->黑） </summary>
        public Coroutine FadeIn()
        {
            if (!fadeImage) return null;
            return StartCoroutine(FadeRoutine(0f, 1f, fadeDuration));
        }

        /// <summary> 黑幕淡出（由黑->透明） </summary>
        public Coroutine FadeOut()
        {
            if (!fadeImage) return null;
            return StartCoroutine(FadeRoutine(1f, 0f, fadeDuration));
        }

        private IEnumerator FadeRoutine(float from, float to, float duration)
        {
            if (!fadeImage) yield break;
            IsFading = true;

            // 确保激活
            if (!fadeImage.gameObject.activeSelf) fadeImage.gameObject.SetActive(true);

            Color c = fadeImage.color;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = fadeCurve.Evaluate(Mathf.Clamp01(t / duration));
                float a = Mathf.Lerp(from, to, k);
                fadeImage.color = new Color(c.r, c.g, c.b, a);
                yield return null;
            }
            fadeImage.color = new Color(c.r, c.g, c.b, to);
            IsFading = false;
        }
        #endregion

        #region 进度UI API
        /// <summary> 显示/隐藏 进度UI（覆盖在黑幕上） </summary>
        public void ShowProgressUI(bool show, float fade = 0.12f)
        {
            if (!progressGroup) return;
            StopCoroutineSafe(ref _fadeProgressCo);
            _fadeProgressCo = StartCoroutine(FadeCanvasGroup(progressGroup, progressGroup.alpha, show ? 1f : 0f, fade, show));
        }

        /// <summary> 设置进度 0~1 </summary>
        public void SetProgress(float v)
        {
            float clamped = Mathf.Clamp01(v);
            if (progressSlider) progressSlider.value = clamped;
            if (percentText) percentText.text = Mathf.RoundToInt(clamped * 100f) + "%";
        }

        private Coroutine _fadeProgressCo;
        private IEnumerator FadeCanvasGroup(CanvasGroup g, float from, float to, float dur, bool interactableWhenDone)
        {
            if (!g) yield break;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                g.alpha = Mathf.Lerp(from, to, t / dur);
                yield return null;
            }
            g.alpha = to;
            bool on = to > 0.99f;
            g.interactable = on && interactableWhenDone;
            g.blocksRaycasts = g.interactable;
        }
        #endregion

        private void StopCoroutineSafe(ref Coroutine co)
        {
            if (co != null) { StopCoroutine(co); co = null; }
        }
        private void EnsureHiddenAtAwake()
{
    // 黑幕：强制透明
    if (fadeImage)
    {
        var c = fadeImage.color;
        fadeImage.color = new Color(c.r, c.g, c.b, 0f);
        if (!fadeImage.gameObject.activeSelf) fadeImage.gameObject.SetActive(true); // 保持激活，用alpha控制可见
    }

    // 进度组：强制隐藏 & 不拦截
    if (progressGroup)
    {
        progressGroup.alpha = 0f;
        progressGroup.interactable = false;
        progressGroup.blocksRaycasts = false;
        if (!progressGroup.gameObject.activeSelf) progressGroup.gameObject.SetActive(true);
    }

    // 进度值重置
    if (progressSlider) progressSlider.value = 0f;
    if (percentText)    percentText.text = "0%";
}
    }
}
