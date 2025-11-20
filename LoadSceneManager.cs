// LoadSceneManager.cs
using Base.Single;
using game.scene;
using Spine;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace game.loadscene
{
    /// <summary>
    /// 场景加载管理器，负责处理场景切换、过渡效果和UI场景管理
    /// </summary>
    public class LoadSceneManager : MonoSingleton<LoadSceneManager>
    {
        // 事件：场景切换开始/结束
        public event Action OnSceneChangeBegin;
        public event Action OnSceneChangeEnd;

        // 状态标志
        private bool isLoading;
        private bool isLoadingUI;

        // 当前场景信息
        private string m_CurrentSceneName;
        private List<string> m_CurrentAdditionSceneNames;
        private const string UI_SCENE_NAME = "UIScene"; // UI场景名称

        // 需要卸载的场景列表
        public List<string> sceneUnload = new List<string>();

        // 过渡控制器
        private TransitionController _transitionController;

        // ★ 新增：加载 UI 上的进度驱动器（拆分出的脚本）
        private LoadingProgressUI _loadingUI;

        // Resources 下过渡UI预制体路径（若场景中没有TC，会从这里实例化）
        [Header("过渡UI（从 Resources 加载，若场景中已有将自动复用）")]
        public string transitionCanvasPath = "UI/Canvas_TransitionScene";

        void Awake()
        {
            // 初始化附加场景列表
            m_CurrentAdditionSceneNames = new List<string>();
            // 初始化过渡控制器
            InitializeTransitionController();
            DontDestroyOnLoad(gameObject); // 新增改动：把加载场景管理器加入DDOL
        }

        /// <summary>
        /// 初始化过渡控制器（优先复用场景里已有实例，否则从 Resources 实例化）
        /// </summary>
        private void InitializeTransitionController()
        {
            // 场景中是否已经有 TransitionController（包括隐藏的）
            _transitionController = FindObjectOfType<TransitionController>(true);
            if (_transitionController == null)
            {
                // 没有则从 Resources 实例化
                if (!string.IsNullOrEmpty(transitionCanvasPath))
                {
                    var prefab = Resources.Load<GameObject>(transitionCanvasPath);
                    if (prefab != null)
                    {
                        var go = Instantiate(prefab);
                        // 确保实例激活（UI 以 alpha 控制显隐，不用 SetActive 关闭）
                        if (!go.activeSelf) go.SetActive(true);

                        DontDestroyOnLoad(go);
                        _transitionController = go.GetComponentInChildren<TransitionController>(true);
                        if (_transitionController == null)
                        {
                            // 兜底（一般不会发生）：至少保证有组件以便调用Fade
                            _transitionController = go.AddComponent<TransitionController>();
                        }
                    }
                    else
                    {
                        Debug.LogWarning($"[LoadSceneManager] 未在 Resources/{transitionCanvasPath} 找到过渡UI预制体，黑幕/进度条将不可用。");
                    }
                }
            }

            // ★ 新增：获取同一预制体上的 LoadingProgressUI（可在 TC 的父级或本级）
            if (_transitionController != null)
            {
                _loadingUI = _transitionController.GetComponentInParent<LoadingProgressUI>()
                              ?? _transitionController.GetComponent<LoadingProgressUI>();

                // 初始强制隐藏（防止没调用就出现加载页）
                // 这里使用 TC 的接口做兜底，可选
                _transitionController.ShowProgressUI(false);
            }
        }

        public void ForceLoadingEnd()
        {
            isLoading = false;
            isLoadingUI = false;
        }

        /// <summary>
        /// 加载指定场景
        /// </summary>
        /// <param name="sceneId">场景ID</param>
        /// <param name="loadUIScene">是否加载UI场景，默认为true</param>
        public void LoadScene(SceneIds sceneId, bool loadUIScene = true)
        {
            if (isLoading) return;

            isLoading = true;
            OnSceneChangeBegin?.Invoke();

            // 开始加载场景协程
            StartCoroutine(StartLoadingScene(sceneId, loadUIScene));
        }

        /// <summary>
        /// 加载UI场景
        /// </summary>
        public void LoadUIScene()
        {
            if (isLoadingUI) return;
            isLoadingUI = true;

            // 检查UI场景是否已加载
            bool isLoaded = SceneManager.GetSceneByName(UI_SCENE_NAME).isLoaded;
            if (!isLoaded)
            {
                // 异步加载UI场景
                var loadOp = SceneManager.LoadSceneAsync(UI_SCENE_NAME, LoadSceneMode.Additive);
                loadOp.completed += _ =>
                {
                    isLoadingUI = false;
                };
            }
            else
            {
                isLoadingUI = false;
            }
        }

        /// <summary>
        /// 卸载不需要的场景
        /// </summary>
        public void UnloadScenes()
        {
            if (sceneUnload != null)
            {
                for (int i = 0; i < sceneUnload.Count; i++)
                {
                    var sceneName = sceneUnload[i];
                    if (SceneManager.GetSceneByName(sceneName).isLoaded)
                    {
                        SceneManager.UnloadSceneAsync(sceneName);
                    }
                }
                sceneUnload.Clear();
            }
        }

        /// <summary>
        /// 显示场景切换过渡效果（黑幕淡入）
        /// </summary>
        private IEnumerator ShowTransition()
        {
            if (_transitionController != null)
            {
                // 确保进度UI初始为隐藏（仅黑幕）
                _transitionController.ShowProgressUI(false);
                yield return _transitionController.FadeIn();
            }
            else
            {
                yield return null;
            }
        }

        /// <summary>
        /// 隐藏场景切换过渡效果（黑幕淡出）
        /// </summary>
        private IEnumerator HideTransition()
        {
            if (_transitionController != null)
            {
                yield return _transitionController.FadeOut();
            }
            else
            {
                yield return null;
            }
        }

        /// 场景加载主协程（带进度条；进度推进已拆分到 LoadingProgressUI）
  
        private IEnumerator StartLoadingScene(SceneIds sceneId, bool loadUIScene = true)
        {
            // 1) 先黑幕淡入
            yield return ShowTransition();

            string targetSceneName = SceneMapping.GetSceneName(sceneId);
            if (sceneId == SceneIds.startScene || SceneMapping.ContainsScene(sceneId))
            {
                // 2) 打开进度UI（显示在黑幕上方）—— 交给 LoadingProgressUI
                _loadingUI?.Begin();

                // 3) 前置阶段（给起步值 + 清理未使用资源）
                if (_loadingUI != null)
                    yield return _loadingUI.DrivePreloadPhases(doCleanup: true);

                // 4) 异步加载主场景（先不激活）
                var sceneOp = SceneManager.LoadSceneAsync(targetSceneName, LoadSceneMode.Single);
                sceneOp.allowSceneActivation = false; // 规范：progress 最大到 0.9，等我们手动激活

                // 5) 主体进度（0~0.9 映射到分配权重区间）
                if (_loadingUI != null)
                    yield return _loadingUI.DriveSceneLoad(sceneOp);
                else
                    while (sceneOp.progress < 0.9f) yield return null; // 兜底

                // 可选：小停顿让玩家确实看到“接近完成”
                yield return new WaitForSeconds(0.05f);

                // 6) 允许激活 -> 真正切换到目标场景
                sceneOp.allowSceneActivation = true;
                yield return sceneOp;

                // 7) 收尾阶段（把进度补到 100%）
                if (_loadingUI != null)
                    yield return _loadingUI.FinalizeAfterActivation(0.2f);

                // 8) 更新当前场景信息
                m_CurrentSceneName = targetSceneName;
                m_CurrentAdditionSceneNames?.Clear();

                // 9) 根据需要加载UI场景；并确保主场景为Active
                if (loadUIScene)
                {
                    LoadUIScene();
                    SceneManager.SetActiveScene(SceneManager.GetSceneByName(targetSceneName));
                }

                // 10) 关闭进度UI，黑幕淡出
                _loadingUI?.End();
                yield return HideTransition();

                // TODO  临时强制更新光照，实际场景中只要有烘焙数据就好
                {
                    LightProbes.Tetrahedralize();
                    LightmapSettings.lightProbes = LightmapSettings.lightProbes;
                    RenderSettings.ambientIntensity = 1.0f;
                }
                StartCoroutine(EnvUtil.RefreshEnvironmentAtEndOfFrame()); // 更新skybox，EnvUtil是静态类，脚本同名

                isLoading = false;
                OnSceneChangeEnd?.Invoke();
            }
            else
            {
                Debug.LogError($"[LoadSceneManager] SceneId {sceneId} 未配置。");
                isLoading = false;
                OnSceneChangeEnd?.Invoke();
            }
        }
    }
}
