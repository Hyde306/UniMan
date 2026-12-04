using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace Yoshida
{
    /// <summary>
    /// どのシーンからでも使える、シーン移動・リスタート・一時停止の関数まとめ。
    /// 例: Yoshida_SceneUtility.LoadScene("title");
    /// </summary>
    public static class Yoshida_SceneUtility
    {
        public static bool IsPaused => Time.timeScale == 0f;

        /// <summary>ゲームを止める（Time.timeScale = 0）。</summary>
        public static void Pause()
        {
            Time.timeScale = 0f;
        }

        /// <summary>止めたゲームを再開する（Time.timeScale = 1）。</summary>
        public static void Resume()
        {
            Time.timeScale = 1f;
        }

        /// <summary>
        /// 名前を指定してシーンを読み込む。止まっていた時間も元に戻す。
        /// エディターでは Build Settings に入っていないシーンも読み込める（警告を出す）。
        /// </summary>
        public static bool LoadScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogWarning("[Yoshida] 移動先のシーン名が空です。インスペクターで設定してください。");
                return false;
            }

            sceneName = sceneName.Trim();
            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Resume();
                SceneManager.LoadScene(sceneName);
                return true;
            }

#if UNITY_EDITOR
            string scenePath = FindScenePathInProject(sceneName);
            if (scenePath != null)
            {
                Debug.LogWarning($"[Yoshida] シーン「{sceneName}」が Build Settings に入っていません。エディターでは読み込みますが、ビルド後は動かないので追加してください。");
                Resume();
                EditorSceneManager.LoadSceneInPlayMode(scenePath, new LoadSceneParameters(LoadSceneMode.Single));
                return true;
            }
#endif

            Debug.LogError($"[Yoshida] シーン「{sceneName}」を読み込めません。名前が合っているか、Build Settings のシーン一覧に入っているか確認してください。");
            return false;
        }

        /// <summary>今のシーンを最初からやり直す。</summary>
        public static void ReloadCurrentScene()
        {
            Scene current = SceneManager.GetActiveScene();
            Resume();

            if (current.buildIndex >= 0)
            {
                SceneManager.LoadScene(current.buildIndex);
                return;
            }

#if UNITY_EDITOR
            // Build Settings に入っていないシーンでもエディター上ではやり直せるようにする。
            EditorSceneManager.LoadSceneInPlayMode(current.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(current.name);
#endif
        }

        /// <summary>ゲームを終了する（エディターでは再生を止める）。</summary>
        public static void QuitGame()
        {
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

#if UNITY_EDITOR
        private static string FindScenePathInProject(string sceneName)
        {
            string fileName = System.IO.Path.GetFileNameWithoutExtension(sceneName);
            foreach (string guid in AssetDatabase.FindAssets(fileName + " t:Scene"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == fileName)
                {
                    return path;
                }
            }

            return null;
        }
#endif
    }
}
