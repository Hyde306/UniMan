using UnityEngine;

//‚Ì‚±‚¬‚è‰ñ‚·—p

namespace Yoshida.TestScene
{
    public class Yoshida_InfiniteRotate : MonoBehaviour
    {
        [SerializeField] private float rotateSpeed = 180f;

        private void Update()
        {
            transform.Rotate(0f, 0f, rotateSpeed * Time.deltaTime);
        }
    }
}
