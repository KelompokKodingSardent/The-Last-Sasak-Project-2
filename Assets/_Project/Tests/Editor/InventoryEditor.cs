// using System;
// using System.Reflection;
// using UnityEditor;
// using UnityEngine;
// using TheLastSasak.Items.Artifact;
// using TheLastSasak.Items.Definitions;
// using TheLastSasak.Items.Inventory;

// namespace TheLastSasak.EditorTools
// {
//     [CustomEditor(typeof(Inventory))]
//     public class InventoryEditor : Editor
//     {
//         public override void OnInspectorGUI()
//         {
//             DrawDefaultInspector();

//             Inventory inventory = (Inventory)target;

//             EditorGUILayout.Space(10);
//             EditorGUILayout.LabelField("Runtime Inventory Inspector (Editor Only)", EditorStyles.boldLabel);

//             if (!Application.isPlaying)
//             {
//                 EditorGUILayout.HelpBox(
//                     "Masuk ke Play Mode untuk melihat isi tas secara real-time dan melakukan Quick Equip tanpa HUD.",
//                     MessageType.Info);
//                 return;
//             }

//             if (inventory.Controller == null)
//             {
//                 EditorGUILayout.HelpBox("InventoryController belum terinisialisasi.", MessageType.Warning);
//                 return;
//             }

//             var rawSlots = inventory.Controller.GetSlots();
//             int rawCount = rawSlots != null ? rawSlots.Count : 0;
//             int occupiedCount = 0;

//             EditorGUILayout.BeginVertical("box");

//             if (rawSlots != null)
//             {
//                 for (int i = 0; i < rawSlots.Count; i++)
//                 {
//                     if (!TryExtractSlotData(rawSlots[i], out ItemDefinitionSO itemDef, out int quantity))
//                     {
//                         continue;
//                     }

//                     occupiedCount++;

//                     EditorGUILayout.BeginHorizontal("helpbox");

//                     EditorGUILayout.BeginVertical();
//                     EditorGUILayout.LabelField(
//                         $"[{occupiedCount}] {itemDef.DisplayName}  (x{quantity})",
//                         EditorStyles.boldLabel);
//                     EditorGUILayout.LabelField(
//                         $"ID: {itemDef.ItemId}  |  Kategori: {itemDef.Category}",
//                         EditorStyles.miniLabel);
//                     EditorGUILayout.EndVertical();

//                     if (itemDef is ArtifactDefinitionSO artifactDef)
//                     {
//                         if (GUILayout.Button("Equip Artefak", GUILayout.Width(95), GUILayout.Height(30)))
//                         {
//                             TryQuickEquipArtifact(inventory.gameObject, artifactDef);
//                         }
//                     }

//                     EditorGUILayout.EndHorizontal();
//                 }
//             }

//             if (occupiedCount == 0)
//             {
//                 EditorGUILayout.LabelField(
//                     rawCount > 0
//                         ? $"Ada {rawCount} slot di memori, namun format data slot belum terbaca."
//                         : "Tas saat ini kosong (0 slot di InventoryController).",
//                     EditorStyles.centeredGreyMiniLabel);
//             }

//             EditorGUILayout.Space(4);
//             EditorGUILayout.LabelField(
//                 $"Kapasitas Terpakai: {rawCount} / {inventory.Capacity} slot",
//                 EditorStyles.miniBoldLabel);

//             EditorGUILayout.EndVertical();

//             Repaint();
//         }

//         private static void TryQuickEquipArtifact(GameObject playerObj, ArtifactDefinitionSO artifact)
//         {
//             ArtifactController artifactCtrl = playerObj.GetComponent<ArtifactController>();
//             if (artifactCtrl == null)
//             {
//                 Debug.LogWarning("[InventoryEditor] Komponen ArtifactController tidak ditemukan pada object ini.");
//                 return;
//             }

//             for (int slotIndex = 0; slotIndex < 4; slotIndex++)
//             {
//                 if (artifactCtrl.TryEquipArtifact(slotIndex, artifact))
//                 {
//                     Debug.Log($"[InventoryEditor] Berhasil equip '{artifact.DisplayName}' ke slot artefak {slotIndex}.");
//                     return;
//                 }
//             }

//             Debug.LogWarning($"[InventoryEditor] Gagal equip '{artifact.DisplayName}' (slot penuh atau sudah terpasang).");
//         }

//         private static bool TryExtractSlotData(object slotObj, out ItemDefinitionSO definition, out int quantity)
//         {
//             definition = null;
//             quantity = 0;

//             if (slotObj == null) return false;

//             const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
//             Type type = slotObj.GetType();

//             // 1. Cari properti atau field bertipe ItemDefinitionSO apa pun namanya
//             foreach (PropertyInfo prop in type.GetProperties(flags))
//             {
//                 if (prop.GetIndexParameters().Length == 0 && typeof(ItemDefinitionSO).IsAssignableFrom(prop.PropertyType))
//                 {
//                     definition = prop.GetValue(slotObj) as ItemDefinitionSO;
//                     if (definition != null) break;
//                 }
//             }

//             if (definition == null)
//             {
//                 foreach (FieldInfo field in type.GetFields(flags))
//                 {
//                     if (typeof(ItemDefinitionSO).IsAssignableFrom(field.FieldType))
//                     {
//                         definition = field.GetValue(slotObj) as ItemDefinitionSO;
//                         if (definition != null) break;
//                     }
//                 }
//             }

//             // 2. Cari jumlah item (prioritaskan nama Quantity/Count/Amount/Stack)
//             foreach (PropertyInfo prop in type.GetProperties(flags))
//             {
//                 if (prop.GetIndexParameters().Length == 0 && prop.PropertyType == typeof(int) && IsQuantityName(prop.Name))
//                 {
//                     quantity = (int)prop.GetValue(slotObj);
//                     break;
//                 }
//             }

//             if (quantity <= 0)
//             {
//                 foreach (FieldInfo field in type.GetFields(flags))
//                 {
//                     if (field.FieldType == typeof(int) && IsQuantityName(field.Name))
//                     {
//                         quantity = (int)field.GetValue(slotObj);
//                         break;
//                     }
//                 }
//             }

//             return definition != null && quantity > 0;
//         }

//         private static bool IsQuantityName(string memberName)
//         {
//             string lower = memberName.ToLowerInvariant();
//             return lower.Contains("quant") || lower.Contains("count") || lower.Contains("amount") || lower.Contains("stack");
//         }
//     }
// }