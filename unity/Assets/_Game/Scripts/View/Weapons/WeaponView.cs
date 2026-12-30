using System.Collections;
using UnityEngine;

namespace FPSDemo.View
{
    /// 单把武器的表现：拔枪 / 收枪 / 换弹，全部程序化（无骨骼模型也能用）
    /// 只动本地变换，不改任何逻辑数值；时长一律外部传入（来自 WeaponData）
    public class WeaponView : MonoBehaviour
    {
        [SerializeField] private Transform m_model;     // 枪模型（动它，不动父节点）
        [SerializeField] private Transform m_muzzle;    // 枪口
        [SerializeField] private Transform m_magazine;  // 弹夹（可空）

        private Vector3 m_restPos;
        private Quaternion m_restRot;
        private Coroutine m_routine;

        public Transform Muzzle => m_muzzle;

        private void Awake()
        {
            if (m_model == null) m_model = transform;
            m_restPos = m_model.localPosition;
            m_restRot = m_model.localRotation;
        }

        public void Show() { gameObject.SetActive(true); }

        public void Hide()
        {
            StopAnim();
            gameObject.SetActive(false);
        }

        /// 拔枪：从下方抬起（时长固定，属于手感调料）
        public void PlayEquip(float duration = 0.3f)
        {
            StopAnim();
            m_routine = StartCoroutine(EquipRoutine(duration));
        }

        /// 换弹：下压前倾 → 中段 → 回位；duration 传入剩余换弹时间
        public void PlayReload(float duration)
        {
            StopAnim();
            m_routine = StartCoroutine(ReloadRoutine(duration));
        }

        private void StopAnim()
        {
            if (m_routine != null) { StopCoroutine(m_routine); m_routine = null; }
            m_model.localPosition = m_restPos;
            m_model.localRotation = m_restRot;
        }

        private IEnumerator EquipRoutine(float d)
        {
            Vector3 from = m_restPos + Vector3.down * 0.25f;
            Quaternion fromRot = m_restRot * Quaternion.Euler(45f, 0f, 0f);
            for (float t = 0f; t < d; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / d);
                m_model.localPosition = Vector3.Lerp(from, m_restPos, k);
                m_model.localRotation = Quaternion.Slerp(fromRot, m_restRot, k);
                yield return null;
            }
            m_routine = null;
        }

        private IEnumerator ReloadRoutine(float duration)
        {
            const float tilt = 45f, drop = 0.06f;
            float up = Mathf.Max(0.12f, duration * 0.25f);   // 抬起/回位各占 25%
            float hold = Mathf.Max(0f, duration - up * 2f);  // 中间保持

            Vector3 downPos = m_restPos + Vector3.down * drop;
            Quaternion downRot = m_restRot * Quaternion.Euler(tilt, 0f, 0f);

            for (float t = 0f; t < up; t += Time.deltaTime)   // 下压
            {
                float k = Mathf.Clamp01(t / up);
                m_model.localPosition = Vector3.Lerp(m_restPos, downPos, k);
                m_model.localRotation = Quaternion.Slerp(m_restRot, downRot, k);
                yield return null;
            }

            if (m_magazine != null) yield return MagazineRoutine(hold);  // 弹夹戏份
            else yield return new WaitForSeconds(hold);

            for (float t = 0f; t < up; t += Time.deltaTime)   // 回位
            {
                float k = Mathf.Clamp01(t / up);
                m_model.localPosition = Vector3.Lerp(downPos, m_restPos, k);
                m_model.localRotation = Quaternion.Slerp(downRot, m_restRot, k);
                yield return null;
            }
            m_model.localPosition = m_restPos;
            m_model.localRotation = m_restRot;
            m_routine = null;
        }

        /// 弹夹：脱出 → 空档 → 推入
        private IEnumerator MagazineRoutine(float hold)
        {
            Vector3 magRest = m_magazine.localPosition;
            float outTime = hold * 0.3f, inTime = hold * 0.3f;

            for (float t = 0f; t < outTime; t += Time.deltaTime)
            {
                m_magazine.localPosition = magRest + Vector3.down * 0.08f * (t / outTime);
                yield return null;
            }
            m_magazine.gameObject.SetActive(false);
            yield return new WaitForSeconds(Mathf.Max(0f, hold - outTime - inTime));

            m_magazine.gameObject.SetActive(true);
            for (float t = 0f; t < inTime; t += Time.deltaTime)
            {
                m_magazine.localPosition = magRest + Vector3.down * 0.08f * (1f - t / inTime);
                yield return null;
            }
            m_magazine.localPosition = magRest;
        }
    }
}