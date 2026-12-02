using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace TheLastSasak.Combat
{
    /// <summary>
    /// Root-side chest interactable. Visual lid opens procedurally; logic stays on Root.
    /// Compatible with PlayerInteract via base Interactable.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class InteractableChest : Interactable
    {
        [SerializeField] private Transform lidVisual;
        [SerializeField] private string playerTag = "Player";
        [SerializeField] private float openAngle = -110f;
        [SerializeField] private float openDuration = 0.35f;
        [SerializeField] private string dropTableId;
        [SerializeField] private UnityEvent onOpened;

        private bool _playerInRange;
        private bool _opened;
        private Quaternion _closedRotation;

        private void Awake()
        {
            if (string.IsNullOrWhiteSpace(Prompt))
                Prompt = "Open Chest";

            if (lidVisual == null)
            {
                Transform visual = transform.Find("Visual");
                if (visual != null)
                    lidVisual = visual.Find("Lid");
            }

            if (lidVisual != null)
                _closedRotation = lidVisual.localRotation;

            Collider col = GetComponent<Collider>();
            col.isTrigger = true;

            OnInteract.AddListener(Open);
        }

        private void OnDestroy()
        {
            OnInteract.RemoveListener(Open);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag(playerTag) || other.GetComponentInParent<PlayerMotor>() != null)
                _playerInRange = true;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag(playerTag) || other.GetComponentInParent<PlayerMotor>() != null)
                _playerInRange = false;
        }

        public new void Interact()
        {
            if (_playerInRange)
                base.Interact();
        }

        public void Open()
        {
            if (_opened)
                return;

            _opened = true;
            onOpened?.Invoke();
            if (lidVisual != null)
                StartCoroutine(OpenLidRoutine());
        }

        public void TryInteract()
        {
            if (_playerInRange)
                Open();
        }

        public string DropTableId => dropTableId;
        public bool IsOpened => _opened;

        private IEnumerator OpenLidRoutine()
        {
            Quaternion openRot = _closedRotation * Quaternion.Euler(openAngle, 0f, 0f);
            float t = 0f;
            while (t < openDuration)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, t / openDuration);
                lidVisual.localRotation = Quaternion.Slerp(_closedRotation, openRot, u);
                yield return null;
            }

            lidVisual.localRotation = openRot;
        }
    }
}
