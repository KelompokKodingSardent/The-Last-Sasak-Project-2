using UnityEngine;

namespace TheLastSasak.World.Spawning
{
    /// <summary>
    /// Per-enemy spawn grace + indicator (§24.2). Blocks Attack Tokens, projectiles, and damage while active.
    /// Must live in its own MonoBehaviour file so prefab serialization keeps a valid script GUID.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemySpawnLifecycle : MonoBehaviour
    {
        float _graceRemaining;
        float _visualRemaining;
        Transform _indicator;
        Renderer _indicatorRenderer;
        MaterialPropertyBlock _mpb;
        Color _indicatorColor = new Color(1f, 0.25f, 0.12f, 0.85f);
        bool _active;

        public bool IsInSpawnGrace => _active && _graceRemaining > 0f;
        public float GraceRemaining => Mathf.Max(0f, _graceRemaining);
        public bool IsShowingSpawnVisual => _active && _visualRemaining > 0f;

        public void Begin(float graceSeconds, float visualSeconds, Color indicatorColor, float indicatorHeight)
        {
            _graceRemaining = Mathf.Max(0f, graceSeconds);
            _visualRemaining = Mathf.Max(0f, visualSeconds);
            _indicatorColor = indicatorColor;
            _active = _graceRemaining > 0f || _visualRemaining > 0f;
            EnsureIndicator(indicatorHeight);
            UpdateIndicatorVisual(1f);
        }

        void Update()
        {
            if (!_active)
                return;

            float dt = Time.deltaTime;
            if (_graceRemaining > 0f)
                _graceRemaining -= dt;
            if (_visualRemaining > 0f)
                _visualRemaining -= dt;

            if (_visualRemaining > 0f)
            {
                float t = Mathf.Clamp01(_visualRemaining / SpawnFairnessValidator.SpawnVisualDurationSeconds);
                UpdateIndicatorVisual(t);
            }
            else
            {
                HideIndicator();
            }

            if (_graceRemaining <= 0f && _visualRemaining <= 0f)
            {
                _active = false;
                HideIndicator();
            }
        }

        void OnDisable()
        {
            _graceRemaining = 0f;
            _visualRemaining = 0f;
            _active = false;
            HideIndicator();
        }

        void EnsureIndicator(float height)
        {
            if (_indicator != null)
            {
                _indicator.gameObject.SetActive(true);
                return;
            }

            Transform existing = transform.Find("SpawnFairnessIndicator");
            if (existing != null)
            {
                _indicator = existing;
                _indicatorRenderer = existing.GetComponent<Renderer>();
                _indicator.gameObject.SetActive(true);
                return;
            }

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "SpawnFairnessIndicator";
            Collider col = go.GetComponent<Collider>();
            if (col != null)
                Destroy(col);

            _indicator = go.transform;
            _indicator.SetParent(transform, false);
            _indicator.localPosition = new Vector3(0f, Mathf.Max(0.5f, height) * 0.5f, 0f);
            _indicator.localScale = new Vector3(0.85f, Mathf.Max(0.5f, height) * 0.5f, 0.85f);

            _indicatorRenderer = go.GetComponent<Renderer>();
            if (_indicatorRenderer != null)
            {
                _mpb = new MaterialPropertyBlock();
                _indicatorRenderer.GetPropertyBlock(_mpb);
                if (_indicatorRenderer.sharedMaterial != null &&
                    _indicatorRenderer.sharedMaterial.HasProperty("_BaseColor"))
                {
                    _mpb.SetColor("_BaseColor", _indicatorColor);
                }
                else if (_indicatorRenderer.sharedMaterial != null &&
                         _indicatorRenderer.sharedMaterial.HasProperty("_Color"))
                {
                    _mpb.SetColor("_Color", _indicatorColor);
                }

                _indicatorRenderer.SetPropertyBlock(_mpb);
            }
        }

        void UpdateIndicatorVisual(float normalizedRemaining)
        {
            if (_indicator == null)
                return;

            float pulse = 0.85f + 0.25f * Mathf.Sin(Time.time * 14f);
            float scale = Mathf.Lerp(0.35f, 1f, normalizedRemaining) * pulse;
            Vector3 baseScale = _indicator.localScale;
            _indicator.localScale = new Vector3(
                Mathf.Max(0.2f, 0.85f * scale),
                baseScale.y,
                Mathf.Max(0.2f, 0.85f * scale));

            if (_indicatorRenderer == null)
                return;

            Color c = _indicatorColor;
            c.a = Mathf.Clamp01(_indicatorColor.a * normalizedRemaining);
            if (_mpb == null)
                _mpb = new MaterialPropertyBlock();
            _indicatorRenderer.GetPropertyBlock(_mpb);
            if (_indicatorRenderer.sharedMaterial != null &&
                _indicatorRenderer.sharedMaterial.HasProperty("_BaseColor"))
                _mpb.SetColor("_BaseColor", c);
            else if (_indicatorRenderer.sharedMaterial != null &&
                     _indicatorRenderer.sharedMaterial.HasProperty("_Color"))
                _mpb.SetColor("_Color", c);
            _indicatorRenderer.SetPropertyBlock(_mpb);
        }

        void HideIndicator()
        {
            if (_indicator != null)
                _indicator.gameObject.SetActive(false);
        }
    }
}
