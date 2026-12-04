using UnityEngine;

namespace Yoshida.TestScene
{
    /// <summary>
    /// ずっと回り続ける（のこぎりなど）。付けたオブジェクトならどれでも回る。
    /// BackgroundManager は、これが付いた障害物を「回転しても重ならない円」として配置する。
    /// </summary>
    public class Yoshida_InfiniteRotate : MonoBehaviour
    {
        [Tooltip("1 秒あたりの回転角度（マイナスで逆回転）")]
        [SerializeField] private float rotateSpeed = 180f;

        public float RotateSpeed
        {
            get => rotateSpeed;
            set => rotateSpeed = value;
        }

        private void Update()
        {
            transform.Rotate(0f, 0f, rotateSpeed * Time.deltaTime);
        }
    }
}
