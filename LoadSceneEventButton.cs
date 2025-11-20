using game.loadscene;
using game.scene;
using UnityEngine;
using UnityEngine.UI;


namespace Game.SceneLoad
{
    public class LoadSceneEventButton : MonoBehaviour
    {
        public SceneIds sceneId;
        void Start()
        {
            Button button = GetComponent<Button>();
            if (button != null)
            {
                button.onClick.AddListener(OnButtonClick);
            }
        }
        private void OnButtonClick()
        {
            if (LoadSceneManager.Instance != null)
            {
                LoadSceneManager.Instance.LoadScene(sceneId);
            }
            else
            {
                Debug.LogError("LoadSceneManager instance not found!");
            }
        }

    }
}
