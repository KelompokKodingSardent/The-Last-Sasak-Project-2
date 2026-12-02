using System.Collections;
using TheLastSasak.Data;
using UnityEngine;

namespace TheLastSasak.Combat
{
    /// <summary>
    /// Drives slash / thrust / lunge / bow recoil on the Visual child via Quaternion/Vector3 interpolation.
    /// Attach to Root; assign Visual transform (or auto-find child named "Visual").
    /// </summary>
    public class ProceduralWeaponAnimator : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private WeaponType weaponType = WeaponType.Sword;
        [SerializeField] private float defaultDuration = 0.22f;

        private Quaternion _restRotation;
        private Vector3 _restPosition;
        private Coroutine _anim;

        private void Awake()
        {
            if (visual == null)
            {
                Transform found = transform.Find("Visual");
                visual = found != null ? found : transform;
            }

            _restRotation = visual.localRotation;
            _restPosition = visual.localPosition;
        }

        public void SetWeaponType(WeaponType type) => weaponType = type;

        public void PlayAttack()
        {
            switch (weaponType)
            {
                case WeaponType.Dagger:
                    PlayThrust();
                    break;
                case WeaponType.Spear:
                    PlayLunge();
                    break;
                case WeaponType.Bow:
                case WeaponType.Other:
                    PlayRecoil();
                    break;
                case WeaponType.Axe:
                    PlayHeavySlash();
                    break;
                default:
                    PlaySlash();
                    break;
            }
        }

        public void PlaySlash() => StartAnim(SlashRoutine(defaultDuration, 95f));
        public void PlayHeavySlash() => StartAnim(SlashRoutine(defaultDuration * 1.35f, 130f));
        public void PlayThrust() => StartAnim(ThrustRoutine(0.14f, 0.35f));
        public void PlayLunge() => StartAnim(ThrustRoutine(0.2f, 0.55f));
        public void PlayRecoil() => StartAnim(RecoilRoutine(0.16f, 0.18f));

        private void StartAnim(IEnumerator routine)
        {
            if (_anim != null)
                StopCoroutine(_anim);
            visual.localRotation = _restRotation;
            visual.localPosition = _restPosition;
            _anim = StartCoroutine(routine);
        }

        private IEnumerator SlashRoutine(float duration, float arcDegrees)
        {
            float half = duration * 0.45f;
            Quaternion windup = _restRotation * Quaternion.Euler(0f, 0f, arcDegrees * 0.35f);
            Quaternion follow = _restRotation * Quaternion.Euler(0f, 0f, -arcDegrees);

            float t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                visual.localRotation = Quaternion.Slerp(_restRotation, windup, Mathf.SmoothStep(0f, 1f, t / half));
                yield return null;
            }

            t = 0f;
            float swing = duration - half;
            while (t < swing)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, t / swing);
                visual.localRotation = Quaternion.Slerp(windup, follow, u);
                yield return null;
            }

            yield return ReturnToRest(0.08f);
            _anim = null;
        }

        private IEnumerator ThrustRoutine(float duration, float distance)
        {
            Vector3 tip = _restPosition + visual.localRotation * Vector3.forward * distance;
            float t = 0f;
            while (t < duration * 0.55f)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, t / (duration * 0.55f));
                visual.localPosition = Vector3.Lerp(_restPosition, tip, u);
                visual.localRotation = Quaternion.Slerp(_restRotation, _restRotation * Quaternion.Euler(12f, 0f, 0f), u);
                yield return null;
            }

            t = 0f;
            float ret = duration * 0.45f;
            Vector3 peak = visual.localPosition;
            while (t < ret)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, t / ret);
                visual.localPosition = Vector3.Lerp(peak, _restPosition, u);
                visual.localRotation = Quaternion.Slerp(visual.localRotation, _restRotation, u);
                yield return null;
            }

            visual.localPosition = _restPosition;
            visual.localRotation = _restRotation;
            _anim = null;
        }

        private IEnumerator RecoilRoutine(float duration, float distance)
        {
            Vector3 back = _restPosition - visual.localRotation * Vector3.forward * distance;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float wave = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / duration));
                visual.localPosition = Vector3.Lerp(_restPosition, back, wave);
                visual.localRotation = Quaternion.Slerp(_restRotation, _restRotation * Quaternion.Euler(-8f, 0f, 0f), wave);
                yield return null;
            }

            visual.localPosition = _restPosition;
            visual.localRotation = _restRotation;
            _anim = null;
        }

        private IEnumerator ReturnToRest(float duration)
        {
            Quaternion fromRot = visual.localRotation;
            Vector3 fromPos = visual.localPosition;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, t / duration);
                visual.localRotation = Quaternion.Slerp(fromRot, _restRotation, u);
                visual.localPosition = Vector3.Lerp(fromPos, _restPosition, u);
                yield return null;
            }

            visual.localRotation = _restRotation;
            visual.localPosition = _restPosition;
        }
    }
}
