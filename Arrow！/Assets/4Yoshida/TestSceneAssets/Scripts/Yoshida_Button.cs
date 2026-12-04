using UnityEngine;

namespace Yoshida.TestScene
{
    /// <summary>
    /// UI の Button の OnClick に登録して使う、シーン移動用スクリプト。どのシーンでも使える。
    /// ・ClickOnButton() … インスペクターの設定どおりに移動（リスタート or sceneName へ移動）
    /// ・LoadScene(string) … OnClick の引数で移動先を直接指定
    /// ・RestartScene() / QuitGame()
    /// </summary>
    public class Yoshida_Button : MonoBehaviour
    {
        [Tooltip("移動先のシーン名（Build Settings に登録した名前）")]
        [SerializeField] private string sceneName;

        [Tooltip("ON にすると sceneName を無視して、今のシーンを最初からやり直す")]
        [SerializeField] private bool restartCurrentScene;

        public void ClickOnButton()
        {
            if (restartCurrentScene)
            {
                RestartScene();
                return;
            }

            LoadScene(sceneName);
        }

        public void LoadScene(string targetSceneName)
        {
            Yoshida_SceneUtility.LoadScene(targetSceneName);
        }

        public void RestartScene()
        {
            Yoshida_SceneUtility.ReloadCurrentScene();
        }

        public void QuitGame()
        {
            Yoshida_SceneUtility.QuitGame();
        }
    }
}
