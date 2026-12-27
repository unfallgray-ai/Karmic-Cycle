using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KarmicCycle.Presentation
{
    // 单场景切换释放上个场景的相机、输入、表现对象与会话。
    public sealed class GameBootstrap : MonoBehaviour
    {
        public const string Boot = "Assets/KarmicCycle/Scenes/Boot.unity";
        public const string World = "Assets/KarmicCycle/Scenes/JourneyWorld.unity";

        private void Start() => Open(World);

        public static AsyncOperation ReturnToTitle() => Open(Boot);

        private static AsyncOperation Open(string scene)
        {
#if UNITY_EDITOR
            if (!Application.CanStreamedLevelBeLoaded(scene))
                return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                    scene, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            if (!Application.CanStreamedLevelBeLoaded(scene))
                throw new InvalidOperationException("构建场景列表缺少 " + scene);
            return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
        }
    }
}
