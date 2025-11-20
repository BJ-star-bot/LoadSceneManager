using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace game.scene
{
    public enum SceneIds
    {
        none = -1,

        startScene,
        uiScene,
        restroom,
        office,
        
        supermarket,
        classroom1F,
        classroom2F,
        roof,
        library,
        hall



    }


    // 场景映射表，需要映射的场景加到build setting中，并保持场景名与string一致
    public static class SceneMapping
    {
        public static readonly Dictionary<SceneIds, string> SceneId2Name = new Dictionary<SceneIds, string>
        {
            { SceneIds.startScene, "StartScene" },
            { SceneIds.uiScene, "UIScene" },
            { SceneIds.office, "Office" },
            { SceneIds.supermarket, "Supermarket" },
            { SceneIds.classroom1F, "Classroom1F" },
            { SceneIds.classroom2F, "Classroom2F" },
            { SceneIds.restroom, "Restroom" },
            { SceneIds.roof, "Roof" },
            { SceneIds.library, "Library" },
            { SceneIds.hall, "Hall" }
        };
        public static readonly Dictionary<SceneIds, string> SceneId2CnName = new Dictionary<SceneIds, string>
        {
            { SceneIds.startScene, "主界面" },
            { SceneIds.uiScene, "UI界面" },
            { SceneIds.office, "办公室" },
            { SceneIds.supermarket, "超市" },
            { SceneIds.classroom1F, "教学楼一楼" },
            { SceneIds.classroom2F, "教学楼二楼" },
            { SceneIds.restroom, "休息室" },
            { SceneIds.roof, "天台" },
            { SceneIds.library, "图书馆" },
            { SceneIds.hall, "演出大厅" }
        };
        // 获取场景名称
        public static string GetSceneName(SceneIds sceneId)
        {
            return SceneId2Name.TryGetValue(sceneId, out string sceneName) ? sceneName : "MainScene";
        }
        // 获取场景中文名称，UI用
        public static string GetSceneCnName(SceneIds sceneIds)
        {
            return SceneId2CnName[sceneIds];
        }

        // 获取场景枚举
        public static SceneIds GetSceneId(string sceneName)
        {
            foreach (var pair in SceneId2Name)
            {
                if (pair.Value.Equals(sceneName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return pair.Key;
                }
            }
            return SceneIds.none;
        }

        // 检查场景是否存在
        public static bool ContainsScene(SceneIds sceneId)
        {
            return SceneId2Name.ContainsKey(sceneId);
        }

        public static bool ContainsScene(string sceneName)
        {
            foreach (var pair in SceneId2Name)
            {
                if (pair.Value.Equals(sceneName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
