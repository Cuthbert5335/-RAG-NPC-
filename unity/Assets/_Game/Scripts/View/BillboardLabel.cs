using UnityEngine;

namespace FPSDemo.View
{
    /// <summary>
    /// 让世界空间 TextMeshPro 标牌始终水平朝向主相机（只绕 Y 轴转，不倾斜、不镜像）。
    /// </summary>
    public class BillboardLabel : MonoBehaviour
    {
        private Camera m_cam;

        private void LateUpdate()
        {
            if (m_cam == null) m_cam = Camera.main;
            if (m_cam == null) return;

            Vector3 toCam = m_cam.transform.position - transform.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(-toCam); // TMP 正面朝 -Z
        }
    }
}
