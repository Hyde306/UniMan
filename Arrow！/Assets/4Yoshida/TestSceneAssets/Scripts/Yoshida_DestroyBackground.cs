using UnityEngine;

namespace Yoshida.TestScene
{
    /// <summary>
    /// 【旧構成用・新しいシーンでは不要】
    /// 以前はカメラにこれを付けて BackgroundManager を動かしていたが、
    /// 今は Yoshida_BackgroundManager 単体で「生成・スクロール・削除」まで行う。
    /// 付いている場合は、このカメラを BackgroundManager の基準カメラに設定するだけ。
    /// （古いファイルを上書きコピーしてもエラーにならないよう残している。消してもOK）
    /// </summary>
    [AddComponentMenu("")]
    public class Yoshida_DestroyBackground : MonoBehaviour
    {
        [SerializeField] private Yoshida_BackgroundManager manager;

        private void Awake()
        {
            if (manager == null)
            {
                manager = FindFirstObjectByType<Yoshida_BackgroundManager>();
            }

            if (manager != null && TryGetComponent(out UnityEngine.Camera attachedCamera))
            {
                manager.ViewCamera = attachedCamera;
            }
        }
    }
}
