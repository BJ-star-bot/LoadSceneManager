using System.Collections;
using game.loadscene;
using game.scene;
using UnityEngine;

// 通过“剧本/剧情/对话”等事件触发与按钮相同的传送逻辑
// 将本组件挂到一个场景常驻或任意可寻址的物体上
// 然后在对话（Dialogue System 的 Sequencer: SendMessage）、Timeline、动画事件等地方调用下列公共方法
namespace Game.SceneLoad
{
    public class LoadSceneEventTrigger : MonoBehaviour
    {
        [Header("目标场景 (与按钮一致)")]
        public SceneIds sceneId;

        [Header("加载 UI 场景 (可选)")]
        public bool loadUIScene = true;

        [Header("延迟(秒)")]
        public float delay = 0f;

        // 无参触发：供对话系统 SendMessage("Teleport")、Timeline、动画事件直接调用
        public void Teleport()
        {
            StartCoroutine(TeleportRoutine(sceneId));
        }

        // 通过场景名触发：SendMessage("TeleportByName", "Library")
        public void TeleportByName(string targetSceneName)
        {
            var id = SceneMapping.GetSceneId(targetSceneName);
            StartCoroutine(TeleportRoutine(id));
        }

        // 通过场景枚举的 int 值触发：SendMessage("TeleportById", 3)
        public void TeleportById(int id)
        {
            StartCoroutine(TeleportRoutine((SceneIds)id));
        }

        private IEnumerator TeleportRoutine(SceneIds target)
        {
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            if (LoadSceneManager.Instance != null)
            {
                Debug.Log("loading");
                LoadSceneManager.Instance.LoadScene(target, loadUIScene);
            }
            else
            {
                Debug.LogError("LoadSceneManager instance not found!");
            }
        }
    }
}

