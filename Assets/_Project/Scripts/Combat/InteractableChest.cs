using System.Collections;
using TheLastSasak.Data;
using TheLastSasak.Systems.Progression;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace TheLastSasak.Combat
{
    /// <summary>
    /// Root-side chest interactable. Visual lid opens procedurally; logic stays on Root.
    /// Compatible with PlayerInteract via base Interactable.
    /// Drop resolution routes through <see cref="LootEconomyManager"/> (T-94).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class InteractableChest : Interactable
    {
        [SerializeField] private Transform lidVisual;
        [SerializeField] private string playerTag = "Player";
        [SerializeField] private float openAngle = -110f;
        [SerializeField] private float openDuration = 0.35f;

        [FormerlySerializedAs("dropTableId")]
        [SerializeField] private string dropTableId;

        [Header("T-94 Drop Table")]
        [SerializeField] private DropTableSO dropTable;
        [SerializeField] private bool resolveLootOnOpen = true;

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

            if (resolveLootOnOpen)
            {
                LootEconomyManager loot = LootEconomyManager.Instance != null
                    ? LootEconomyManager.Instance
                    : Object.FindFirstObjectByType<LootEconomyManager>();

                if (loot != null)
                {
                    if (dropTable != null)
                        loot.ResolveAndApplyDropTable(dropTable, transform.position, StampAcquireSource.Chest);
                    else
                        loot.TryOpenChest(this);
                }
            }

            onOpened?.Invoke();
            if (lidVisual != null)
                StartCoroutine(OpenLidRoutine());
        }

        public void TryInteract()
        {
            if (_playerInRange)
                Open();
        }

        public void BindDropTable(DropTableSO table)
        {
            dropTable = table;
            if (table != null && !string.IsNullOrWhiteSpace(table.id))
                dropTableId = table.id;
        }

        public string DropTableId =>
            dropTable != null && !string.IsNullOrWhiteSpace(dropTable.id)
                ? dropTable.id
                : dropTableId;

        public DropTableSO ResolvedDropTable => dropTable;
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
