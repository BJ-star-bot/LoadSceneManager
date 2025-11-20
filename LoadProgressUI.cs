using System.Collections;
using UnityEngine;

namespace game.loadscene
{
    /// <summary>
    /// 加载进度驱动器：分阶段加权 + “假加载”叠加模式
    /// 显示与数值更新通过 TransitionController 完成。
    /// </summary>
    public class LoadingProgressUI : MonoBehaviour
    {
        [Header("Transition Controller（拖引用）")]
        public TransitionController tc;

        [Header("阶段权重（总和≈1，可按需调整）")]
        [Range(0f, 1f)] public float W_FADEIN    = 0.05f;
        [Range(0f, 1f)] public float W_CLEANUP   = 0.10f;
        [Range(0f, 1f)] public float W_DOWNLOAD  = 0.00f;
        [Range(0f, 1f)] public float W_LOADSCENE = 0.75f;
        [Range(0f, 1f)] public float W_FINALIZE  = 0.10f;

        [Header("平滑速度（越大越“跟得上”）")]
        public float smoothSpeed = 0.8f;

        [Header("假加载（叠加模式）")]
        public bool  enableFakeProgress      = true;
        [Tooltip("每秒增加的假进度（0~1），例如 0.03 = 每秒 +3%")]
        public float fakeRatePerSecond       = 0.03f;
        [Tooltip("激活场景前假进度的封顶值，避免提前达到100%")]
        public float fakeCapBeforeActivation = 0.98f;
        [Tooltip("显示值的最小可见速度（保证进度条一直在动）")]
        public float minVisualRatePerSecond  = 0.02f;

        private float _real;      // 真实进度
        private float _fake;      // 累积假进度
        private float _display;   // 展示值
        private bool  _activated; // 是否已激活场景

        private Coroutine _fakeCo;
        private float _lastUpdateTime;

        void Awake()
        {
            if (!tc) tc = GetComponentInChildren<TransitionController>(true);
        }

        public void Begin()
        {
            _real = _fake = _display = 0f;
            _activated = false;
            _lastUpdateTime = Time.unscaledTime;
            tc?.SetProgress(0f);
            tc?.ShowProgressUI(true);

            if (enableFakeProgress)
            {
                if (_fakeCo != null) StopCoroutine(_fakeCo);
                _fakeCo = StartCoroutine(FakeProgressDriver());
            }
        }

        public void End()
        {
            if (_fakeCo != null) StopCoroutine(_fakeCo);
            _fakeCo = null;
            tc?.ShowProgressUI(false);
        }

        public IEnumerator DrivePreloadPhases(bool doCleanup)
        {
            SetReal(W_FADEIN);
            if (doCleanup)
            {
                var unload = Resources.UnloadUnusedAssets();
                while (!unload.isDone)
                {
                    SetReal(W_FADEIN + unload.progress * W_CLEANUP);
                    yield return null;
                }
                SetReal(W_FADEIN + W_CLEANUP);
            }
            else
                SetReal(W_FADEIN);

            SetReal(W_FADEIN + W_CLEANUP + W_DOWNLOAD);
        }

        public IEnumerator DriveSceneLoad(AsyncOperation sceneOp)
        {
            float start = W_FADEIN + W_CLEANUP + W_DOWNLOAD;
            float size  = W_LOADSCENE;

            while (sceneOp.progress < 0.9f)
            {
                float norm = Mathf.Clamp01(sceneOp.progress / 0.9f);
                float target = start + norm * size;
                _real = Mathf.MoveTowards(_real, target, Time.unscaledDeltaTime * smoothSpeed);
                UpdateDisplay();
                yield return null;
            }
            SetReal(start + size);
        }

        public IEnumerator FinalizeAfterActivation(float duration = 0.2f)
        {
            _activated = true;
            float start = W_FADEIN + W_CLEANUP + W_DOWNLOAD + W_LOADSCENE;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                SetReal(start + Mathf.Clamp01(t / duration) * W_FINALIZE);
                yield return null;
            }
            SetReal(1f);
        }

        private IEnumerator FakeProgressDriver()
        {
            while (true)
            {
                _fake += fakeRatePerSecond * Time.unscaledDeltaTime;
                if (!_activated && _fake > fakeCapBeforeActivation)
                    _fake = fakeCapBeforeActivation;
                UpdateDisplay();
                yield return null;
            }
        }

        private void SetReal(float v)
        {
            _real = Mathf.Clamp01(v);
            UpdateDisplay();
        }

        // 显示值 = 真实进度 + 假进度（叠加）
        private void UpdateDisplay()
        {
            // 基础目标：真实 + 假进度
            float target = Mathf.Clamp01(_real + _fake);

            // 计算时间步长，确保“最小可见速度”按秒计生效
            float now = Time.unscaledTime;
            float dt  = Mathf.Max(0f, now - _lastUpdateTime);
            _lastUpdateTime = now;

            // 进度条“保底向前”：即使 target 不动，也以最小速度推进，但不超过封顶
            float cap = _activated ? 1f : fakeCapBeforeActivation;
            float minStep = minVisualRatePerSecond * dt;

            // 单调递增：取较大者（目标 or 保底推进）
            _display = Mathf.Min(cap, Mathf.Max(target, _display + minStep));

            tc?.SetProgress(_display);
        }
    }
}
