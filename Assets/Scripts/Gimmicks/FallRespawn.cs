using UnityEngine;

namespace MarbleGimmicks
{
    /// <summary>
    /// サンプルシーン用：一定高度以下に落下したボールをリスポーン地点に戻す。
    /// </summary>
    public class FallRespawn : MonoBehaviour
    {
        public Transform respawnPoint;
        public float fallThresholdY = -8f;

        private void Update()
        {
            if (transform.position.y < fallThresholdY)
            {
                Respawn();
            }
        }

        public void Respawn()
        {
            Vector3 targetPos = respawnPoint != null ? respawnPoint.position : new Vector3(0f, 1.5f, 0f);
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.position = targetPos;
            }
            transform.position = targetPos;
        }
    }
}
