# unity_data — Part 102


## `Assets/unity-chan!/Unity-chan! Model/Scenes/Locomotion.unity` (segment 1/2)

```yaml
%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!29 &1
SceneSettings:
  m_ObjectHideFlags: 0
  m_PVSData: 
  m_PVSObjectsArray: []
  m_PVSPortalsArray: []
  m_OcclusionBakeSettings:
    smallestOccluder: 5
    smallestHole: .25
    backfaceThreshold: 100
--- !u!104 &2
RenderSettings:
  m_Fog: 0
  m_FogColor: {r: .5, g: .5, b: .5, a: 1}
  m_FogMode: 3
  m_FogDensity: .00999999978
  m_LinearFogStart: 0
  m_LinearFogEnd: 300
  m_AmbientLight: {r: .200000003, g: .200000003, b: .200000003, a: 1}
  m_SkyboxMaterial: {fileID: 0}
  m_HaloStrength: .5
  m_FlareStrength: 1
  m_FlareFadeSpeed: 3
  m_HaloTexture: {fileID: 0}
  m_SpotCookie: {fileID: 0}
  m_ObjectHideFlags: 0
--- !u!127 &3
LevelGameManager:
  m_ObjectHideFlags: 0
--- !u!157 &4
LightmapSettings:
  m_ObjectHideFlags: 0
  m_LightProbes: {fileID: 0}
  m_Lightmaps: []
  m_LightmapsMode: 1
  m_BakedColorSpace: 0
  m_UseDualLightmapsInForward: 0
  m_LightmapEditorSettings:
    m_Resolution: 50
    m_LastUsedResolution: 0
    m_TextureWidth: 1024
    m_TextureHeight: 1024
    m_BounceBoost: 1
    m_BounceIntensity: 1
    m_SkyLightColor: {r: .860000014, g: .930000007, b: 1, a: 1}
    m_SkyLightIntensity: 0
    m_Quality: 0
    m_Bounces: 1
    m_FinalGatherRays: 1000
    m_FinalGatherContrastThreshold: .0500000007
    m_FinalGatherGradientThreshold: 0
    m_FinalGatherInterpolationPoints: 15
    m_AOAmount: 0
    m_AOMaxDistance: .100000001
    m_AOContrast: 1
    m_LODSurfaceMappingDistance: 1
    m_Padding: 0
    m_TextureCompression: 0
    m_LockAtlas: 0
--- !u!196 &5
NavMeshSettings:
  m_ObjectHideFlags: 0
  m_BuildSettings:
    agentRadius: .5
    agentHeight: 2
    agentSlope: 45
    agentClimb: .400000006
    ledgeDropHeight: 0
    maxJumpAcrossDistance: 0
    accuratePlacement: 0
    minRegionArea: 2
    widthInaccuracy: 16.666666
    heightInaccuracy: 10
  m_NavMesh: {fileID: 0}
--- !u!1 &16110759
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100000, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 16110760}
  m_Layer: 0
  m_Name: Character1_RightShoulder
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &16110760
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400000, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 16110759}
  m_LocalRotation: {x: -.106040277, y: -.697103024, z: -.116250493, w: .699491739}
  m_LocalPosition: {x: -.122454844, y: -.000149767526, z: -.0419936441}
  m_LocalScale: {x: 1.00000107, y: 1.00000095, z: 1.0000006}
  m_Children:
  - {fileID: 728038816}
  m_Father: {fileID: 131941409}
--- !u!1 &40452469
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100002, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 40452470}
  - 114: {fileID: 40452471}
  m_Layer: 0
  m_Name: Character1_LeftArm
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &40452470
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400002, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 40452469}
  m_LocalRotation: {x: 5.96205518e-06, y: .00262676715, z: -.000676907017, w: .999996364}
  m_LocalPosition: {x: -.055540923, y: 5.48925163e-06, z: 9.07868307e-05}
  m_LocalScale: {x: .999999881, y: 1, z: .99999994}
  m_Children:
  - {fileID: 2000175084}
  m_Father: {fileID: 2001749459}
--- !u!114 &40452471
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400000, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 40452469}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: fcb73b690c023734fb267911061a15c6, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  radius: .100000001
--- !u!1 &54214729
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100004, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 54214730}
  m_Layer: 0
  m_Name: Character1_RightHandRing3
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &54214730
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400004, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 54214729}
  m_LocalRotation: {x: -.00904639065, y: .0219172426, z: .0257272851, w: .999387801}
  m_LocalPosition: {x: -.0158935767, y: -.00103255128, z: .000378110388}
  m_LocalScale: {x: 1.00000155, y: 1.00000167, z: 1.00000155}
  m_Children:
  - {fileID: 511496652}
  m_Father: {fileID: 1733394514}
--- !u!1 &61798690
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100006, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 61798691}
  m_Layer: 0
  m_Name: CamPos
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &61798691
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400006, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 61798690}
  m_LocalRotation: {x: .0654031411, y: 0, z: 0, w: .997858942}
  m_LocalPosition: {x: 0, y: 1.25, z: -2}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 496637521}
--- !u!1 &84617116
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100008, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 84617117}
  - 114: {fileID: 84617118}
  m_Layer: 0
  m_Name: Locator_LeftUpLeg_Middle
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &84617117
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400008, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 84617116}
  m_LocalRotation: {x: -.496062458, y: -.503486454, z: -.514882326, w: .485097557}
  m_LocalPosition: {x: -.147532731, y: .00330244587, z: -.00549252145}
  m_LocalScale: {x: 1.00000024, y: 1.00000036, z: 1.00000048}
  m_Children: []
  m_Father: {fileID: 1896850123}
--- !u!114 &84617118
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400002, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 84617116}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: fcb73b690c023734fb267911061a15c6, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  radius: .0700000003
--- !u!1 &93849023
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100010, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 93849024}
  m_Layer: 0
  m_Name: Character1_RightHandPinky1
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &93849024
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400010, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 93849023}
  m_LocalRotation: {x: .955490768, y: .161649793, z: .0494490303, w: -.241788149}
  m_LocalPosition: {x: -.065019004, y: -.0277216043, z: .0103663178}
  m_LocalScale: {x: 1.00000119, y: 1.00000131, z: 1.00000095}
  m_Children:
  - {fileID: 1580782120}
  m_Father: {fileID: 1635959824}
--- !u!1 &102080526
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100012, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 102080527}
  - 114: {fileID: 102080528}
  m_Layer: 0
  m_Name: J_L_Skirt_01
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &102080527
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400012, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 102080526}
  m_LocalRotation: {x: .00222163368, y: .0339482836, z: .021045804, w: .99919951}
  m_LocalPosition: {x: -.141910419, y: -5.14815872e-17, z: -6.52050198e-17}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children:
  - {fileID: 1176255198}
  m_Father: {fileID: 1814955744}
--- !u!114 &102080528
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400004, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 102080526}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 1176255198}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0399999991
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .00999999978
  springForce: {x: 0, y: 0, z: 0}
  colliders:
  - {fileID: 1896850124}
  - {fileID: 323855082}
  - {fileID: 1285769755}
  - {fileID: 84617118}
  debug: 1
  threshold: .00999999978
--- !u!1 &106688571
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100014, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 106688572}
  m_Layer: 0
  m_Name: J_Mune_root_01
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &106688572
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400014, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 106688571}
  m_LocalRotation: {x: 0, y: -0, z: -0, w: 1}
  m_LocalPosition: {x: -3.62123352e-11, y: .0374363996, z: .0395602956}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 446106748}
--- !u!1 &131941408
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100016, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 131941409}
  - 114: {fileID: 131941410}
  m_Layer: 0
  m_Name: Character1_Spine2
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &131941409
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400016, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 131941408}
  m_LocalRotation: {x: -.00722858775, y: -.00163185806, z: .150848016, w: .988529205}
  m_LocalPosition: {x: -.0875935853, y: -.000315297366, z: 3.9951392e-06}
  m_LocalScale: {x: 1.00000024, y: 1.00000036, z: 1.0000006}
  m_Children:
  - {fileID: 2001749459}
  - {fileID: 872681511}
  - {fileID: 16110760}
  m_Father: {fileID: 1348675350}
--- !u!114 &131941410
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400006, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 131941408}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: fcb73b690c023734fb267911061a15c6, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  radius: .150000006
--- !u!1 &139926987
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100018, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 139926988}
  m_Layer: 0
  m_Name: J_L_Sode_B00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &139926988
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400018, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 139926987}
  m_LocalRotation: {x: -.706095457, y: -.0362041853, z: -.035443116, w: .706301808}
  m_LocalPosition: {x: -.0442510433, y: .000252786762, z: -.0377306156}
  m_LocalScale: {x: 1.0000006, y: 1.0000006, z: 1.00000048}
  m_Children:
  - {fileID: 1823065238}
  m_Father: {fileID: 2000175084}
--- !u!1 &152865030
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100020, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 152865031}
  - 114: {fileID: 152865032}
  m_Layer: 0
  m_Name: J_L_Mune_00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &152865031
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400020, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 152865030}
  m_LocalRotation: {x: -.0515884981, y: .537602305, z: -.0331131592, w: .840967238}
  m_LocalPosition: {x: -.029250145, y: .0268476866, z: .000618838298}
  m_LocalScale: {x: .99999994, y: 1, z: .99999994}
  m_Children:
  - {fileID: 190657104}
  m_Father: {fileID: 446106748}
--- !u!114 &152865032
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400008, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 152865030}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 190657104}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .5
  dragForce: .00999999978
  springForce: {x: 0, y: 0, z: 0}
  colliders: []
  debug: 1
  threshold: .00999999978
--- !u!1 &180113802
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100022, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 180113803}
  m_Layer: 0
  m_Name: Character1_RightHandThumb4
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &180113803
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400022, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 180113802}
  m_LocalRotation: {x: .0969804972, y: -.0165148638, z: -.0689279959, w: .992759287}
  m_LocalPosition: {x: -.0262879059, y: .001587632, z: -3.03332836e-05}
  m_LocalScale: {x: 1.00000215, y: 1.00000167, z: 1.00000191}
  m_Children: []
  m_Father: {fileID: 1730589241}
--- !u!1 &185171092
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100024, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 185171093}
  m_Layer: 0
  m_Name: J_R_HairSide_02
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &185171093
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400024, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 185171092}
  m_LocalRotation: {x: -.389522791, y: .590145886, z: -.512844443, w: -.486816764}
  m_LocalPosition: {x: -.0707349703, y: 3.33066888e-17, z: -1.12132524e-16}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 1519256952}
--- !u!1 &190657103
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100026, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 190657104}
  - 114: {fileID: 190657105}
  m_Layer: 0
  m_Name: J_L_Mune_01
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &190657104
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400026, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 190657103}
  m_LocalRotation: {x: .0174838435, y: .999847174, z: 7.44944106e-09, w: 1.30264785e-10}
  m_LocalPosition: {x: -.185683921, y: .00742730778, z: -2.62149687e-18}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children:
  - {fileID: 806692838}
  m_Father: {fileID: 152865031}
--- !u!114 &190657105
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400010, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 190657103}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 806692838}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .5
  dragForce: .00999999978
  springForce: {x: 0, y: 0, z: 0}
  colliders: []
  debug: 1
  threshold: .00999999978
--- !u!1 &219572117
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100028, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 219572118}
  m_Layer: 0
  m_Name: J_L_Sode_D00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &219572118
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400028, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 219572117}
  m_LocalRotation: {x: .614856422, y: .110446326, z: -.0137650995, w: .780745625}
  m_LocalPosition: {x: -.043955069, y: .00271870545, z: .0389880352}
  m_LocalScale: {x: 1.0000006, y: 1.0000006, z: 1.00000048}
  m_Children:
  - {fileID: 961301362}
  m_Father: {fileID: 2000175084}
--- !u!1 &225219450
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100030, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 225219451}
  m_Layer: 0
  m_Name: Character1_LeftHandPinky3
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &225219451
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400030, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 225219450}
  m_LocalRotation: {x: -.0100466656, y: -.0114969825, z: -.00127872545, w: .999882638}
  m_LocalPosition: {x: -.0139107117, y: 2.75870548e-06, z: .000247776305}
  m_LocalScale: {x: 1.00000381, y: 1.00000298, z: 1.00000274}
  m_Children:
  - {fileID: 823528347}
  m_Father: {fileID: 306991932}
--- !u!1 &231672735
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100032, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 231672736}
  m_Layer: 0
  m_Name: J_L_HairTail_06
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &231672736
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400032, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 231672735}
  m_LocalRotation: {x: 0, y: -0, z: -0, w: 1}
  m_LocalPosition: {x: -.15477863, y: 6.88338281e-17, z: 1.22124532e-17}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 1098137669}
--- !u!1 &236662859
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100034, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 236662860}
  - 114: {fileID: 236662861}
  m_Layer: 0
  m_Name: J_R_SusoSide_00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &236662860
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400034, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 236662859}
  m_LocalRotation: {x: .697855055, y: .0937471166, z: -.0608073473, w: .707468927}
  m_LocalPosition: {x: -.0554337017, y: .00173072889, z: -.0986536667}
  m_LocalScale: {x: 1.00000036, y: 1.0000006, z: 1.00000048}
  m_Children:
  - {fileID: 1592711364}
  m_Father: {fileID: 1316907786}
--- !u!114 &236662861
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400012, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 236662859}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 1592711364}
  boneAxis: {x: 1, y: 0, z: 0}
  radius: .0199999996
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .400000006
  springForce: {x: 0, y: 0, z: 0}
  colliders:
  - {fileID: 1285769755}
  - {fileID: 1165093567}
  debug: 1
  threshold: .00999999978
--- !u!1 &266421330
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100036, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 266421331}
  m_Layer: 0
  m_Name: J_R_Skirt_02
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &266421331
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400036, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 266421330}
  m_LocalRotation: {x: -1.98116382e-07, y: .000859502179, z: .999999642, w: 4.70260403e-07}
  m_LocalPosition: {x: -.102915302, y: 1.93545903e-17, z: 3.68866073e-17}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 2069753249}
--- !u!1 &287622078
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100038, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 287622079}
  m_Layer: 0
  m_Name: Character1_RightHandMiddle3
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &287622079
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400038, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 287622078}
  m_LocalRotation: {x: .00456987787, y: .0417777672, z: .00118323299, w: .999115765}
  m_LocalPosition: {x: -.0194158256, y: -.000416646246, z: -.000704658916}
  m_LocalScale: {x: 1.00000167, y: 1.00000155, z: 1.00000131}
  m_Children:
  - {fileID: 2142347640}
  m_Father: {fileID: 1190436544}
--- !u!1 &291678141
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100040, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 291678142}
  m_Layer: 0
  m_Name: J_L_SkirtBack_02
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &291678142
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400040, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 291678141}
  m_LocalRotation: {x: 0, y: -0, z: -0, w: 1}
  m_LocalPosition: {x: -.183334112, y: 4.0133321e-17, z: -2.53643354e-17}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 1434065273}
--- !u!1 &297432898
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100042, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 297432899}
  m_Layer: 0
  m_Name: J_R_Sode_D00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &297432899
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400042, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 297432898}
  m_LocalRotation: {x: -.706032097, y: -.0847084448, z: -.0379655249, w: .70206964}
  m_LocalPosition: {x: -.043953944, y: .00270832144, z: -.0389821976}
  m_LocalScale: {x: .999999881, y: 1.00000119, z: 1.00000024}
  m_Children:
  - {fileID: 1693544286}
  m_Father: {fileID: 1593142586}
--- !u!1 &306991931
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100044, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 306991932}
  m_Layer: 0
  m_Name: Character1_LeftHandPinky2
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &306991932
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400044, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 306991931}
  m_LocalRotation: {x: .0189549588, y: -.0168454386, z: .0227711368, w: .999419034}
  m_LocalPosition: {x: -.0180967804, y: .000132803019, z: -1.44524784e-05}
  m_LocalScale: {x: 1.0000025, y: 1.00000226, z: 1.00000191}
  m_Children:
  - {fileID: 225219451}
  m_Father: {fileID: 881173168}
--- !u!1 &310226524
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100046, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 310226525}
  m_Layer: 0
  m_Name: Character1_LeftHandMiddle2
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &310226525
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400046, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 310226524}
  m_LocalRotation: {x: -.0335776918, y: .0696372315, z: -.0140931662, w: .996907532}
  m_LocalPosition: {x: -.0250631236, y: .00148198544, z: .00379353995}
  m_LocalScale: {x: 1, y: .99999994, z: .999999821}
  m_Children:
  - {fileID: 513668349}
  m_Father: {fileID: 2055437041}
--- !u!1 &318665381
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100048, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 318665382}
  - 114: {fileID: 318665383}
  m_Layer: 0
  m_Name: J_R_SusoFront_00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &318665382
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400048, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 318665381}
  m_LocalRotation: {x: -.000108155284, y: .0073531894, z: -.058960136, w: .998233259}
  m_LocalPosition: {x: -1.42108544e-16, y: -3.5527136e-17, z: -1.7763568e-17}
  m_LocalScale: {x: .999999464, y: .999999464, z: .999999642}
  m_Children:
  - {fileID: 2088354532}
  m_Father: {fileID: 1768823275}
--- !u!114 &318665383
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400014, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 318665381}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 2088354532}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .400000006
  springForce: {x: 0, y: 0, z: 0}
  colliders:
  - {fileID: 1285769755}
  - {fileID: 1165093567}
  debug: 1
  threshold: .00999999978
--- !u!1 &323855080
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100050, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 323855081}
  - 114: {fileID: 323855082}
  m_Layer: 0
  m_Name: Character1_LeftLeg
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &323855081
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400050, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 323855080}
  m_LocalRotation: {x: -2.55804525e-06, y: 1.28542808e-06, z: .016447844, w: .999864757}
  m_LocalPosition: {x: -.351676226, y: -.00801926665, z: .00521542784}
  m_LocalScale: {x: .999999702, y: .999999762, z: .999999642}
  m_Children:
  - {fileID: 1430505861}
  m_Father: {fileID: 1896850123}
--- !u!114 &323855082
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400016, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 323855080}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: fcb73b690c023734fb267911061a15c6, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  radius: .150000006
--- !u!1 &342618531
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100052, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 342618532}
  m_Layer: 0
  m_Name: Character1_LeftHandRing3
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &342618532
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400052, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 342618531}
  m_LocalRotation: {x: -.0281323679, y: -.0340792686, z: -.0024114775, w: .999020219}
  m_LocalPosition: {x: -.0159074012, y: .000166593542, z: -.000860918139}
  m_LocalScale: {x: 1.0000031, y: 1.00000226, z: 1.00000203}
  m_Children:
  - {fileID: 656087253}
  m_Father: {fileID: 1709156668}
--- !u!1 &362593836
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100054, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 362593837}
  m_Layer: 0
  m_Name: J_L_HeadRibbon_02
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &362593837
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400054, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 362593836}
  m_LocalRotation: {x: .858846009, y: .155080304, z: -.00726533215, w: -.488140196}
  m_LocalPosition: {x: -.141729787, y: -4.44089183e-17, z: 2.88657976e-16}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 728187241}
--- !u!1 &366062317
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100056, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 366062318}
  - 114: {fileID: 366062319}
  m_Layer: 0
  m_Name: J_L_HairTail_02
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &366062318
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400056, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 366062317}
  m_LocalRotation: {x: -.00431292458, y: .0203151591, z: .0198145341, w: .999587953}
  m_LocalPosition: {x: -.136557892, y: -2.18491895e-15, z: 3.2862602e-16}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children:
  - {fileID: 1572283564}
  m_Father: {fileID: 674166333}
--- !u!114 &366062319
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400018, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 366062317}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 1572283564}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .200000003
  springForce: {x: 0, y: -9.99999975e-05, z: 0}
  colliders:
  - {fileID: 40452471}
  - {fileID: 2000175085}
  - {fileID: 131941410}
  - {fileID: 1712119452}
  debug: 1
  threshold: .00999999978
--- !u!1 &428327331
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100058, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 428327332}
  m_Layer: 0
  m_Name: J_R_HeadRibbon_02
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &428327332
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400058, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 428327331}
  m_LocalRotation: {x: .224375039, y: .670563996, z: -.506723344, w: -.493184894}
  m_LocalPosition: {x: -.141728848, y: -9.76996256e-17, z: -6.72797344e-17}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 598079640}
--- !u!1 &433995571
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100060, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 433995572}
  m_Layer: 0
  m_Name: Character1_LeftHandRing1
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &433995572
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400060, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 433995571}
  m_LocalRotation: {x: -.0776168033, y: .0848538727, z: .123200446, w: .985696256}
  m_LocalPosition: {x: -.0767925754, y: -.0126262149, z: -.00624609832}
  m_LocalScale: {x: 1.00000191, y: 1.00000191, z: 1.00000131}
  m_Children:
  - {fileID: 1709156668}
  m_Father: {fileID: 1773145656}
--- !u!1 &446106747
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100062, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 446106748}
  m_Layer: 0
  m_Name: J_Mune_root_00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &446106748
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400062, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 446106747}
  m_LocalRotation: {x: -.496783704, y: .503195763, z: .496783704, w: .503195763}
  m_LocalPosition: {x: -.0876668319, y: -.000304475107, z: 1.78458706e-08}
  m_LocalScale: {x: 1.00000036, y: 1.0000006, z: 1.00000048}
  m_Children:
  - {fileID: 152865031}
  - {fileID: 106688572}
  - {fileID: 1485397909}
  m_Father: {fileID: 1348675350}
--- !u!1 &448246634
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100064, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 448246635}
  - 137: {fileID: 448246636}
  m_Layer: 0
  m_Name: tail_bottom
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &448246635
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400064, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 448246634}
  m_LocalRotation: {x: 0, y: -0, z: -0, w: 1}
  m_LocalPosition: {x: -0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 956127115}
--- !u!137 &448246636
SkinnedMeshRenderer:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 13700000, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 448246634}
  m_Enabled: 1
  m_CastShadows: 1
  m_ReceiveShadows: 1
  m_LightmapIndex: 255
  m_LightmapTilingOffset: {x: 1, y: 1, z: 0, w: 0}
  m_Materials:
  - {fileID: 2100000, guid: 5ebb6caef8207d243a588a574971408c, type: 2}
  m_SubsetIndices: 
  m_StaticBatchRoot: {fileID: 0}
  m_UseLightProbes: 0
  m_LightProbeAnchor: {fileID: 0}
  m_ScaleInLightmap: 1
  m_SortingLayer: 0
  m_SortingOrder: 0
  m_SortingLayerID: 0
  serializedVersion: 2
  m_Quality: 0
  m_UpdateWhenOffscreen: 0
  m_Mesh: {fileID: 4300022, guid: 8f0565f23a2b58541a475bd3c1393052, type: 3}
  m_Bones:
  - {fileID: 366062318}
  - {fileID: 1572283564}
  - {fileID: 2144630518}
  - {fileID: 1098137669}
  - {fileID: 231672736}
  - {fileID: 1189001660}
  - {fileID: 1011098448}
  - {fileID: 1816472538}
  - {fileID: 1863440484}
  - {fileID: 1964369846}
  - {fileID: 1136257160}
  - {fileID: 1434065273}
  - {fileID: 291678142}
  - {fileID: 632652847}
  - {fileID: 1506359253}
  - {fileID: 816336982}
  m_BlendShapeWeights: []
  m_RootBone: {fileID: 1189001660}
  m_AABB:
    m_Center: {x: -.394909233, y: -.036294356, z: .200659633}
    m_Extent: {x: .238529116, y: .144399583, z: .279819012}
  m_DirtyAABB: 0
--- !u!1 &459684209
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100066, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 459684210}
  - 114: {fileID: 459684211}
  m_Layer: 0
  m_Name: J_L_SusoSide_00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &459684210
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400066, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 459684209}
  m_LocalRotation: {x: -.0937465429, y: .697855175, z: .707469046, w: .0608066991}
  m_LocalPosition: {x: -.0554340295, y: .00173068431, z: .0986537337}
  m_LocalScale: {x: 1.00000036, y: 1.0000006, z: 1.00000048}
  m_Children:
  - {fileID: 687882180}
  m_Father: {fileID: 1316907786}
--- !u!114 &459684211
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400020, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 459684209}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 687882180}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0199999996
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .400000006
  springForce: {x: 0, y: 0, z: 0}
  colliders:
  - {fileID: 1285769755}
  - {fileID: 1896850124}
  debug: 1
  threshold: .00999999978
--- !u!1 &478497852
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100068, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 478497853}
  m_Layer: 0
  m_Name: Character1_RightHandPinky3
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &478497853
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400068, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 478497852}
  m_LocalRotation: {x: .0176322591, y: .0142706567, z: -.000572960358, w: .999742568}
  m_LocalPosition: {x: -.0138855455, y: .000266960909, z: .000828120159}
  m_LocalScale: {x: 1.00000203, y: 1.00000191, z: 1.00000179}
  m_Children:
  - {fileID: 2035864657}
  m_Father: {fileID: 1580782120}
--- !u!1 &485737240
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100070, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 485737241}
  m_Layer: 0
  m_Name: Character1_LeftHandIndex1
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &485737241
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400070, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 485737240}
  m_LocalRotation: {x: .104281448, y: .0408360101, z: .000841244881, w: .993708789}
  m_LocalPosition: {x: -.0807493478, y: .0257133581, z: -.00142829097}
  m_LocalScale: {x: 1.00000131, y: 1.00000155, z: 1.00000107}
  m_Children:
  - {fileID: 950840718}
  m_Father: {fileID: 1773145656}
--- !u!1 &487537343
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100072, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 487537344}
  m_Layer: 0
  m_Name: J_R_Sode_B00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &487537344
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400072, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 487537343}
  m_LocalRotation: {x: .704921663, y: .0544714481, z: -.0537253097, w: .70514673}
  m_LocalPosition: {x: -.044249896, y: .000253442966, z: .0377297401}
  m_LocalScale: {x: .999999881, y: 1.0000006, z: 1.00000036}
  m_Children:
  - {fileID: 1227255736}
  m_Father: {fileID: 1593142586}
--- !u!1 &488038982
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100074, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 488038983}
  m_Layer: 0
  m_Name: Character1_Head
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &488038983
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400074, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 488038982}
  m_LocalRotation: {x: .0214344878, y: -.0059299632, z: .0908375457, w: .99561739}
  m_LocalPosition: {x: -.0780095533, y: -.00553168589, z: 1.62221768e-05}
  m_LocalScale: {x: 1.00000083, y: 1.0000006, z: 1.00000107}
  m_Children:
  - {fileID: 2144255472}
  - {fileID: 1858549345}
  - {fileID: 1446450141}
  - {fileID: 1787186438}
  - {fileID: 2041738624}
  - {fileID: 686175714}
  - {fileID: 1884793664}
  - {fileID: 1697998258}
  - {fileID: 796124937}
  - {fileID: 1405411282}
  - {fileID: 1548895469}
  - {fileID: 690150533}
  - {fileID: 1135426948}
  - {fileID: 568461652}
  - {fileID: 1476064848}
  - {fileID: 1712119451}
  m_Father: {fileID: 872681511}
--- !u!1 &496637520
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100076, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 496637521}
  - 95: {fileID: 496637527}
  - 114: {fileID: 496637526}
  - 114: {fileID: 496637525}
  - 136: {fileID: 496637524}
  - 54: {fileID: 496637523}
  - 114: {fileID: 496637522}
  - 114: {fileID: 496637528}
  - 114: {fileID: 496637529}
  m_Layer: 0
  m_Name: unitychan_dynamic_locomotion
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &496637521
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400076, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 496637520}
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children:
  - {fileID: 61798691}
  - {fileID: 1300587838}
  - {fileID: 1823119196}
  - {fileID: 1702010976}
  - {fileID: 1837980407}
  - {fileID: 956127115}
  m_Father: {fileID: 0}
--- !u!114 &496637522
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400022, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 496637520}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 9001bcbd91e76437cb0f52f12764f2f0, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  animSpeed: 1.5
  lookSmoother: 3
  useCurves: 1
  useCurvesHeight: .5
  forwardSpeed: 5
  backwardSpeed: 2
  rotateSpeed: 2
  jumpPower: 2
--- !u!54 &496637523
Rigidbody:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 5400000, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 496637520}
  serializedVersion: 2
  m_Mass: 10
  m_Drag: 0
  m_AngularDrag: 0
  m_UseGravity: 1
  m_IsKinematic: 0
  m_Interpolate: 0
  m_Constraints: 112
  m_CollisionDetection: 0
--- !u!136 &496637524
CapsuleCollider:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 13600000, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 496637520}
  m_Material: {fileID: 0}
  m_IsTrigger: 0
  m_Enabled: 1
  m_Radius: .5
  m_Height: 1.5
  m_Direction: 1
  m_Center: {x: 0, y: .75, z: 0}
--- !u!114 &496637525
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400024, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 496637520}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 6514ba86f976d724ab63844a6015b2aa, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  dynamicRatio: .899999976
  stiffnessForce: .00999999978
  stiffnessCurve:
    serializedVersion: 2
    m_Curve:
    - time: 0
      value: 1
      inSlope: 0
      outSlope: 0
      tangentMode: 0
    - time: 1
      value: 1
      inSlope: 0
      outSlope: 0
      tangentMode: 0
    m_PreInfinity: 2
    m_PostInfinity: 2
  dragForce: .200000003
  dragCurve:
    serializedVersion: 2
    m_Curve:
    - time: 0
      value: 1
      inSlope: 0
      outSlope: 0
      tangentMode: 0
    - time: 1
      value: 1
      inSlope: 0
      outSlope: 0
      tangentMode: 0
    m_PreInfinity: 2
    m_PostInfinity: 2
  springBones:
  - {fileID: 796124938}
  - {fileID: 1135426949}
  - {fileID: 674166334}
  - {fileID: 1376440493}
  - {fileID: 366062319}
  - {fileID: 1189001661}
  - {fileID: 1572283565}
  - {fileID: 1011098449}
  - {fileID: 2144630519}
  - {fileID: 1816472539}
  - {fileID: 1098137670}
  - {fileID: 1863440485}
  - {fileID: 152865032}
  - {fileID: 1485397910}
  - {fileID: 190657105}
  - {fileID: 1186190821}
  - {fileID: 1405411283}
  - {fileID: 568461653}
  - {fileID: 728187242}
  - {fileID: 598079641}
  - {fileID: 1884793665}
  - {fileID: 1548895470}
  - {fileID: 1697998259}
  - {fileID: 690150534}
  - {fileID: 592033168}
  - {fileID: 1519256953}
  - {fileID: 1814955745}
  - {fileID: 1768823276}
  - {fileID: 102080528}
  - {fileID: 2069753250}
  - {fileID: 1136257161}
  - {fileID: 632652848}
  - {fileID: 1434065274}
  - {fileID: 1506359254}
  - {fileID: 1774119986}
  - {fileID: 1093033140}
  - {fileID: 1279862045}
  - {fileID: 318665383}
  - {fileID: 459684211}
  - {fileID: 236662861}
--- !u!114 &496637526
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400026, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 496637520}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 5e658bfc1e524494b9e54a1c92d8c1e0, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  animations:
  - {fileID: 7400000, guid: 6394472d24c9347e5bb789ec1f15e5bb, type: 2}
  - {fileID: 7400000, guid: 06b76ba9895174fc19d91c361e7c911b, type: 2}
  - {fileID: 7400000, guid: 901d9b98ec9a64ade8f264b6e32c1341, type: 2}
  - {fileID: 7400000, guid: 2d64a878e09fc46ce9d3079357ebb3a5, type: 2}
  - {fileID: 7400000, guid: ff0ec808b24b748e482e13ebfc9305ad, type: 2}
  - {fileID: 7400000, guid: 689da6f371ad8441395f39acaf2c7ae3, type: 2}
  - {fileID: 7400000, guid: 66c6a39c175f346f6b2e3016fa5ae35b, type: 2}
  - {fileID: 7400000, guid: fc07439899bf64b59b05471e3d59be6a, type: 2}
  - {fileID: 7400000, guid: 4f32f4345ffde43aca2270c41dcf6e81, type: 2}
  - {fileID: 7400000, guid: 73cb3ae8fc1de47a0a307cb5f95ec701, type: 2}
  - {fileID: 7400000, guid: 3555863ff4ef948e298b8d11ea795ec4, type: 2}
  - {fileID: 7400000, guid: a20620e3db1a64f2f9a3e3339b884479, type: 2}
  - {fileID: 7400000, guid: aaf4f40e5f852472f9eb781bef3a2c17, type: 2}
  - {fileID: 7400000, guid: 5da03c4c995e34f35a8c17702e9d6012, type: 2}
  - {fileID: 7400000, guid: 69a5af149623d4592b3764b7cb6a7482, type: 2}
  - {fileID: 7400000, guid: 63e3bd86527074923b9dc38ddb715245, type: 2}
  - {fileID: 7400000, guid: 8564dc45968774e70ad835503fda627e, type: 2}
  delayWeight: .300000012
  isKeepFace: 0
--- !u!95 &496637527
Animator:
  serializedVersion: 2
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 9500000, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 496637520}
  m_Enabled: 1
  m_Avatar: {fileID: 9000000, guid: 8f0565f23a2b58541a475bd3c1393052, type: 3}
  m_Controller: {fileID: 9100000, guid: 8d5a0e0d58f4e4176a844a1a03976c19, type: 2}
  m_CullingMode: 1
  m_ApplyRootMotion: 0
  m_AnimatePhysics: 0
  m_HasTransformHierarchy: 1
--- !u!114 &496637528
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400112, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 496637520}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: a38e39ada51aaba4db6d352ce218849e, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  isWindActive: 1
--- !u!114 &496637529
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400114, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 496637520}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 0a6149a22cf8a47a192a60b00b3becb3, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  isActive: 1
  ref_SMR_EYE_DEF: {fileID: 1446450142}
  ref_SMR_EL_DEF: {fileID: 1230999636}
  ratio_Close: 85
  ratio_HalfClose: 20
  ratio_Open: 0
  timeBlink: .400000006
  threshold: .300000012
  interval: 3
--- !u!1001 &511098408
Prefab:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Modification:
    m_TransformParent: {fileID: 0}
    m_Modifications:
    - target: {fileID: 400000, guid: b76c71a1e3f6c4fdab657f4fbf5466de, type: 2}
      propertyPath: m_LocalPosition.x
      value: -.996119499
      objectReference: {fileID: 0}
    - target: {fileID: 400000, guid: b76c71a1e3f6c4fdab657f4fbf5466de, type: 2}
      propertyPath: m_LocalPosition.y
      value: 2.05728006
      objectReference: {fileID: 0}
    - target: {fileID: 400000, guid: b76c71a1e3f6c4fdab657f4fbf5466de, type: 2}
      propertyPath: m_LocalPosition.z
      value: -.185848951
      objectReference: {fileID: 0}
    - target: {fileID: 400000, guid: b76c71a1e3f6c4fdab657f4fbf5466de, type: 2}
      propertyPath: m_LocalRotation.x
      value: -.856752872
      objectReference: {fileID: 0}
    - target: {fileID: 400000, guid: b76c71a1e3f6c4fdab657f4fbf5466de, type: 2}
      propertyPath: m_LocalRotation.y
      value: .376942098
      objectReference: {fileID: 0}
    - target: {fileID: 400000, guid: b76c71a1e3f6c4fdab657f4fbf5466de, type: 2}
      propertyPath: m_LocalRotation.z
      value: -.243369579
      objectReference: {fileID: 0}
    - target: {fileID: 400000, guid: b76c71a1e3f6c4fdab657f4fbf5466de, type: 2}
      propertyPath: m_LocalRotation.w
      value: -.254284263
      objectReference: {fileID: 0}
    m_RemovedComponents: []
  m_ParentPrefab: {fileID: 100100000, guid: b76c71a1e3f6c4fdab657f4fbf5466de, type: 2}
  m_RootGameObject: {fileID: 1458440596}
  m_IsPrefabParent: 0
  m_IsExploded: 1
--- !u!1 &511496651
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100078, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 511496652}
  m_Layer: 0
  m_Name: Character1_RightHandRing4
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &511496652
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400078, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 511496651}
  m_LocalRotation: {x: .0125920679, y: -.0432494394, z: -.00322444993, w: .998979747}
  m_LocalPosition: {x: -.0251261164, y: -3.48363683e-05, z: -.00327394321}
  m_LocalScale: {x: 1.00000203, y: 1.00000179, z: 1.00000143}
  m_Children: []
  m_Father: {fileID: 54214730}
--- !u!1 &513668348
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100080, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 513668349}
  m_Layer: 0
  m_Name: Character1_LeftHandMiddle3
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &513668349
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400080, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 513668348}
  m_LocalRotation: {x: -.0228443258, y: -.0537618287, z: .0177222341, w: .998135149}
  m_LocalPosition: {x: -.0194311291, y: -6.78381402e-05, z: .00016170353}
  m_LocalScale: {x: .999999762, y: .999999762, z: .999999821}
  m_Children:
  - {fileID: 799897869}
  m_Father: {fileID: 310226525}
--- !u!1 &530244844
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100082, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 530244845}
  - 137: {fileID: 530244846}
  m_Layer: 0
  m_Name: hairband
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &530244845
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400082, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 530244844}
  m_LocalRotation: {x: 0, y: -0, z: -0, w: 1}
  m_LocalPosition: {x: -0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 956127115}
--- !u!137 &530244846
SkinnedMeshRenderer:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 13700002, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 530244844}
  m_Enabled: 1
  m_CastShadows: 1
  m_ReceiveShadows: 1
  m_LightmapIndex: 255
  m_LightmapTilingOffset: {x: 1, y: 1, z: 0, w: 0}
  m_Materials:
  - {fileID: 2100000, guid: bb570020a8c3bad4bbf803af20e78937, type: 2}
  m_SubsetIndices: 
  m_StaticBatchRoot: {fileID: 0}
  m_UseLightProbes: 0
  m_LightProbeAnchor: {fileID: 0}
  m_ScaleInLightmap: 1
  m_SortingLayer: 0
  m_SortingOrder: 0
  m_SortingLayerID: 0
  serializedVersion: 2
  m_Quality: 0
  m_UpdateWhenOffscreen: 0
  m_Mesh: {fileID: 4300040, guid: 8f0565f23a2b58541a475bd3c1393052, type: 3}
  m_Bones:
  - {fileID: 488038983}
  - {fileID: 1697998258}
  - {fileID: 690150533}
  - {fileID: 1884793664}
  - {fileID: 1548895469}
  - {fileID: 792814497}
  - {fileID: 1405411282}
  - {fileID: 728187241}
  - {fileID: 362593837}
  - {fileID: 568461652}
  - {fileID: 598079640}
  - {fileID: 428327332}
  m_BlendShapeWeights: []
  m_RootBone: {fileID: 488038983}
  m_AABB:
    m_Center: {x: -.223511457, y: -.0128272958, z: .00787605345}
    m_Extent: {x: .130007625, y: .135255203, z: .193092957}
  m_DirtyAABB: 0
--- !u!1 &568461651
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100084, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 568461652}
  - 114: {fileID: 568461653}
  m_Layer: 0
  m_Name: J_R_HeadRibbon_00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &568461652
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400084, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 568461651}
  m_LocalRotation: {x: -.121783391, y: -.203007385, z: .305303723, w: .922359169}
  m_LocalPosition: {x: -.18103224, y: .0860457122, z: -.0430551507}
  m_LocalScale: {x: 1.00000048, y: 1.00000072, z: 1.00000048}
  m_Children:
  - {fileID: 598079640}
  m_Father: {fileID: 488038983}
--- !u!114 &568461653
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400028, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 568461651}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 598079640}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .400000006
  springForce: {x: 0, y: -9.99999975e-05, z: 0}
  colliders:
  - {fileID: 1712119452}
  debug: 1
  threshold: .00999999978
--- !u!1 &571737248
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100086, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 571737249}
  - 137: {fileID: 571737250}
  m_Layer: 0
  m_Name: shirts_sode
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &571737249
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400086, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 571737248}
  m_LocalRotation: {x: 0, y: -0, z: -0, w: 1}
  m_LocalPosition: {x: -0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 956127115}
--- !u!137 &571737250
SkinnedMeshRenderer:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 13700004, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 571737248}
  m_Enabled: 1
  m_CastShadows: 1
  m_ReceiveShadows: 1
  m_LightmapIndex: 255
  m_LightmapTilingOffset: {x: 1, y: 1, z: 0, w: 0}
  m_Materials:
  - {fileID: 2100000, guid: bb570020a8c3bad4bbf803af20e78937, type: 2}
  m_SubsetIndices: 
  m_StaticBatchRoot: {fileID: 0}
  m_UseLightProbes: 0
  m_LightProbeAnchor: {fileID: 0}
  m_ScaleInLightmap: 1
  m_SortingLayer: 0
  m_SortingOrder: 0
  m_SortingLayerID: 0
  serializedVersion: 2
  m_Quality: 0
  m_UpdateWhenOffscreen: 0
  m_Mesh: {fileID: 4300034, guid: 8f0565f23a2b58541a475bd3c1393052, type: 3}
  m_Bones:
  - {fileID: 1285769754}
  - {fileID: 1316907786}
  - {fileID: 1348675350}
  - {fileID: 131941409}
  - {fileID: 2001749459}
  - {fileID: 40452470}
  - {fileID: 2000175084}
  - {fileID: 1773145656}
  - {fileID: 1952539780}
  - {fileID: 1136263130}
  - {fileID: 1106961713}
  - {fileID: 881173168}
  - {fileID: 219572118}
  - {fileID: 961301362}
  - {fileID: 729417945}
  - {fileID: 2036664423}
  - {fileID: 139926988}
  - {fileID: 1823065238}
  - {fileID: 1872314630}
  - {fileID: 1656029410}
  - {fileID: 16110760}
  - {fileID: 728038816}
  - {fileID: 1593142586}
  - {fileID: 1635959824}
  - {fileID: 577562234}
  - {fileID: 865079897}
  - {fileID: 93849024}
  - {fileID: 1467681766}
  - {fileID: 742976272}
  - {fileID: 487537344}
  - {fileID: 1227255736}
  - {fileID: 297432899}
  - {fileID: 1693544286}
  - {fileID: 1052484114}
  - {fileID: 1181430473}
  - {fileID: 592033167}
  - {fileID: 949550392}
  - {fileID: 1519256952}
  - {fileID: 185171093}
  - {fileID: 796124937}
  - {fileID: 674166333}
  - {fileID: 1135426948}
  - {fileID: 1376440492}
  - {fileID: 446106748}
  - {fileID: 106688572}
  - {fileID: 1485397909}
  - {fileID: 1186190820}
  - {fileID: 2045473787}
  - {fileID: 152865031}
  - {fileID: 190657104}
  - {fileID: 806692838}
  - {fileID: 459684210}
  - {fileID: 236662860}
  - {fileID: 1136257160}
  - {fileID: 1774119985}
  - {fileID: 632652847}
  - {fileID: 1093033139}
  m_BlendShapeWeights: []
  m_RootBone: {fileID: 1285769754}
  m_AABB:
    m_Center: {x: -.252910227, y: -.00465996563, z: -.00120544434}
    m_Extent: {x: .132489011, y: .116088353, z: .548160791}
  m_DirtyAABB: 0
--- !u!1 &577562233
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100088, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 577562234}
  m_Layer: 0
  m_Name: Character1_RightHandThumb1
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &577562234
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400088, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 577562233}
  m_LocalRotation: {x: .438218564, y: -.223903358, z: -.160519734, w: .855608106}
  m_LocalPosition: {x: -.026338825, y: .0208611693, z: -.00452683959}
  m_LocalScale: {x: 1.00000119, y: 1.00000083, z: 1.00000131}
  m_Children:
  - {fileID: 865079897}
  m_Father: {fileID: 1635959824}
--- !u!1 &592033166
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100090, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 592033167}
  - 114: {fileID: 592033168}
  m_Layer: 0
  m_Name: J_L_HairSide_01
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &592033167
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400090, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 592033166}
  m_LocalRotation: {x: .00864998717, y: .0469475277, z: -.00622864533, w: .998840511}
  m_LocalPosition: {x: -.0719069764, y: -3.59399099e-18, z: -4.76968355e-17}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children:
  - {fileID: 949550392}
  m_Father: {fileID: 1697998258}
--- !u!114 &592033168
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400030, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 592033166}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 949550392}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .400000006
  springForce: {x: 0, y: -9.99999975e-05, z: 0}
  colliders: []
  debug: 1
  threshold: .00999999978
--- !u!1 &598079639
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100092, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 598079640}
  - 114: {fileID: 598079641}
  m_Layer: 0
  m_Name: J_R_HeadRibbon_01
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &598079640
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400092, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 598079639}
  m_LocalRotation: {x: -.556291342, y: -.414719075, z: .117978923, w: .710372448}
  m_LocalPosition: {x: -.0850559324, y: -1.08801852e-16, z: -1.24344979e-16}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children:
  - {fileID: 428327332}
  m_Father: {fileID: 568461652}
--- !u!114 &598079641
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400032, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 598079639}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 428327332}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .400000006
  springForce: {x: 0, y: -9.99999975e-05, z: 0}
  colliders:
  - {fileID: 1712119452}
  debug: 1
  threshold: .00999999978
--- !u!1001 &604960618
Prefab:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Modification:
    m_TransformParent: {fileID: 0}
    m_Modifications:
    - target: {fileID: 400076, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
      propertyPath: m_LocalPosition.x
      value: 0
      objectReference: {fileID: 0}
    - target: {fileID: 400076, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
      propertyPath: m_LocalPosition.y
      value: 0
      objectReference: {fileID: 0}
    - target: {fileID: 400076, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
      propertyPath: m_LocalPosition.z
      value: 0
      objectReference: {fileID: 0}
    - target: {fileID: 400076, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
      propertyPath: m_LocalRotation.x
      value: 0
      objectReference: {fileID: 0}
    - target: {fileID: 400076, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
      propertyPath: m_LocalRotation.y
      value: 0
      objectReference: {fileID: 0}
    - target: {fileID: 400076, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
      propertyPath: m_LocalRotation.z
      value: 0
      objectReference: {fileID: 0}
    - target: {fileID: 400076, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
      propertyPath: m_LocalRotation.w
      value: 1
      objectReference: {fileID: 0}
    m_RemovedComponents: []
  m_ParentPrefab: {fileID: 100100000, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_RootGameObject: {fileID: 496637520}
  m_IsPrefabParent: 0
  m_IsExploded: 1
--- !u!1 &608365718
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100094, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 608365719}
  - 114: {fileID: 608365720}
  m_Layer: 0
  m_Name: Character1_RightLeg
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &608365719
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400094, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 608365718}
  m_LocalRotation: {x: -7.39460756e-06, y: -1.5158422e-06, z: .0164515562, w: .999864697}
  m_LocalPosition: {x: -.351145893, y: -.0080204336, z: -.0182538796}
  m_LocalScale: {x: 1.00000024, y: 1.00000024, z: 1.00000024}
  m_Children:
  - {fileID: 1348048516}
  m_Father: {fileID: 1165093566}
--- !u!114 &608365720
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400034, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 608365718}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: fcb73b690c023734fb267911061a15c6, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  radius: .150000006
--- !u!1 &632652846
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100096, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 632652847}
  - 114: {fileID: 632652848}
  m_Layer: 0
  m_Name: J_R_SkirtBack_00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &632652847
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400096, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 632652846}
  m_LocalRotation: {x: .00660972251, y: .0513251647, z: -.119465038, w: .991488874}
  m_LocalPosition: {x: -.0719712749, y: -.0412711166, z: -.0536648706}
  m_LocalScale: {x: 1.0000006, y: 1.0000006, z: 1.00000036}
  m_Children:
  - {fileID: 1506359253}
  - {fileID: 1093033139}
  m_Father: {fileID: 1285769754}
--- !u!114 &632652848
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400036, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 632652846}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 1506359253}
  boneAxis: {x: 1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .100000001
  springForce: {x: 0, y: 0, z: 0}
  colliders:
  - {fileID: 1165093567}
  - {fileID: 608365720}
  - {fileID: 1285769755}
  - {fileID: 948428059}
  debug: 1
  threshold: .00999999978
--- !u!1 &653515858
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100098, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 653515859}
  m_Layer: 0
  m_Name: Character1_RightHandIndex4
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &653515859
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400098, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 653515858}
  m_LocalRotation: {x: .0618040711, y: -.113891736, z: -.00078374939, w: .991568625}
  m_LocalPosition: {x: -.0210747235, y: -.000704119739, z: -.00325402361}
  m_LocalScale: {x: 1.00000167, y: 1.00000179, z: 1.00000143}
  m_Children: []
  m_Father: {fileID: 1109372948}
--- !u!1 &656087252
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100100, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 656087253}
  m_Layer: 0
  m_Name: Character1_LeftHandRing4
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &656087253
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400100, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 656087252}
  m_LocalRotation: {x: .00333163212, y: -.0169536993, z: -.00262044626, w: .999847293}
  m_LocalPosition: {x: -.025226552, y: -.000115620249, z: -.00238416973}
  m_LocalScale: {x: 1.00000393, y: 1.00000286, z: 1.00000238}
  m_Children: []
  m_Father: {fileID: 342618532}
--- !u!1 &674166332
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100102, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 674166333}
  - 114: {fileID: 674166334}
  m_Layer: 0
  m_Name: J_L_HairTail_01
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &674166333
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400102, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 674166332}
  m_LocalRotation: {x: -.000123995022, y: .000525380659, z: .00273948, w: .999996126}
  m_LocalPosition: {x: -.115976848, y: 9.76996256e-17, z: 1.7208457e-17}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children:
  - {fileID: 366062318}
  m_Father: {fileID: 796124937}
--- !u!114 &674166334
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400038, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 674166332}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 366062318}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .200000003
  springForce: {x: 0, y: -9.99999975e-05, z: 0}
  colliders:
  - {fileID: 40452471}
  - {fileID: 2000175085}
  - {fileID: 131941410}
  debug: 1
  threshold: .00999999978
--- !u!1 &686175713
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100104, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 686175714}
  - 33: {fileID: 686175716}
  - 23: {fileID: 686175715}
  m_Layer: 0
  m_Name: head_back
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &686175714
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400104, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 686175713}
  m_LocalRotation: {x: -.47192204, y: .546780527, z: .457036525, w: .51907444}
  m_LocalPosition: {x: 1.28945899, y: -.163280368, z: -.0134681417}
  m_LocalScale: {x: 1.00000036, y: 1.0000006, z: 1.0000006}
  m_Children: []
  m_Father: {fileID: 488038983}
--- !u!23 &686175715
Renderer:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 2300000, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 686175713}
  m_Enabled: 1
  m_CastShadows: 1
  m_ReceiveShadows: 1
  m_LightmapIndex: 255
  m_LightmapTilingOffset: {x: 1, y: 1, z: 0, w: 0}
  m_Materials:
  - {fileID: 2100000, guid: 4d83bd267b90e934e88637afcd02cb8a, type: 2}
  m_SubsetIndices: 
  m_StaticBatchRoot: {fileID: 0}
  m_UseLightProbes: 0
  m_LightProbeAnchor: {fileID: 0}
  m_ScaleInLightmap: 1
  m_SortingLayer: 0
  m_SortingOrder: 0
  m_SortingLayerID: 0
--- !u!33 &686175716
MeshFilter:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 3300000, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 686175713}
  m_Mesh: {fileID: 4300000, guid: 8f0565f23a2b58541a475bd3c1393052, type: 3}
--- !u!1 &687882179
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100106, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 687882180}
  m_Layer: 0
  m_Name: J_L_SusoSide_01
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &687882180
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400106, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 687882179}
  m_LocalRotation: {x: 0, y: -0, z: -0, w: 1}
  m_LocalPosition: {x: -.0993135497, y: .00980486255, z: .00156923488}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 459684210}
--- !u!1 &690150532
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100108, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 690150533}
  - 114: {fileID: 690150534}
  m_Layer: 0
  m_Name: J_R_HairSide_00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &690150533
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400108, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 690150532}
  m_LocalRotation: {x: .163183302, y: .972312748, z: -.0256576911, w: -.165290222}
  m_LocalPosition: {x: -.0979904085, y: .0770444572, z: -.0877953991}
  m_LocalScale: {x: 1.0000006, y: 1.00000048, z: 1.0000006}
  m_Children:
  - {fileID: 1519256952}
  m_Father: {fileID: 488038983}
--- !u!114 &690150534
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400040, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 690150532}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 1519256952}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .400000006
  springForce: {x: 0, y: -9.99999975e-05, z: 0}
  colliders: []
  debug: 1
  threshold: .00999999978
--- !u!1 &697574290
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100110, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 697574291}
  m_Layer: 0
  m_Name: Character1_RightHandRing1
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &697574291
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400110, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 697574290}
  m_LocalRotation: {x: .964122176, y: .0880434811, z: .0869838595, w: -.234841615}
  m_LocalPosition: {x: -.0743040219, y: -.0137107428, z: .0196560491}
  m_LocalScale: {x: 1.00000131, y: 1.00000143, z: 1.00000083}
  m_Children:
  - {fileID: 1733394514}
  m_Father: {fileID: 1635959824}
--- !u!1 &728038815
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100112, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 728038816}
  - 114: {fileID: 728038817}
  m_Layer: 0
  m_Name: Character1_RightArm
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &728038816
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400112, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 728038815}
  m_LocalRotation: {x: -5.95822667e-06, y: -.00262652989, z: -.000676792697, w: .999996364}
  m_LocalPosition: {x: -.0555544086, y: -1.92255129e-06, z: -.000105002451}
  m_LocalScale: {x: 1, y: .999999881, z: .99999994}
  m_Children:
  - {fileID: 1593142586}
  m_Father: {fileID: 16110760}
--- !u!114 &728038817
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400042, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 728038815}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: fcb73b690c023734fb267911061a15c6, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  radius: .100000001
--- !u!1 &728187240
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100114, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 728187241}
  - 114: {fileID: 728187242}
  m_Layer: 0
  m_Name: J_L_HeadRibbon_01
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &728187241
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400114, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 728187240}
  m_LocalRotation: {x: .55629909, y: .414716184, z: .117963247, w: .71037066}
  m_LocalPosition: {x: -.08505328, y: -1.67643676e-16, z: 1.19904078e-16}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children:
  - {fileID: 362593837}
  m_Father: {fileID: 1405411282}
--- !u!114 &728187242
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400044, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 728187240}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 362593837}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .400000006
  springForce: {x: 0, y: -9.99999975e-05, z: 0}
  colliders:
  - {fileID: 1712119452}
  debug: 1
  threshold: .00999999978
--- !u!1 &729417944
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100116, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 729417945}
  m_Layer: 0
  m_Name: J_L_Sode_A00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &729417945
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400116, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 729417944}
  m_LocalRotation: {x: -.064480938, y: -.0874810442, z: -.0829504877, w: .990610182}
  m_LocalPosition: {x: -.0470452234, y: .036010325, z: .00102944265}
  m_LocalScale: {x: 1.0000006, y: 1.0000006, z: 1.00000048}
  m_Children:
  - {fileID: 2036664423}
  m_Father: {fileID: 2000175084}
--- !u!1 &742976271
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100118, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 742976272}
  m_Layer: 0
  m_Name: J_R_Sode_A01
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &742976272
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400118, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 742976271}
  m_LocalRotation: {x: 0, y: -0, z: -0, w: 1}
  m_LocalPosition: {x: -.149007544, y: -.0133324377, z: .00724474899}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 1467681766}
--- !u!1 &792814496
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100120, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 792814497}
  m_Layer: 0
  m_Name: J_R_HairFront_01
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &792814497
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400120, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 792814496}
  m_LocalRotation: {x: -.0511573553, y: -.0114053302, z: .00974838529, w: .998577893}
  m_LocalPosition: {x: -.0628382862, y: -4.74525514e-05, z: -.00148961856}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 1548895469}
--- !u!1 &796124936
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100122, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 796124937}
  - 114: {fileID: 796124938}
  m_Layer: 0
  m_Name: J_L_HairTail_00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &796124937
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400122, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 796124936}
  m_LocalRotation: {x: -.0931136981, y: .0170670543, z: .978768349, w: .181799605}
  m_LocalPosition: {x: -.0315439515, y: -.0675483197, z: .0654602796}
  m_LocalScale: {x: 1.00000095, y: 1.00000072, z: 1.00000048}
  m_Children:
  - {fileID: 674166333}
  m_Father: {fileID: 488038983}
--- !u!114 &796124938
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400046, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 796124936}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 674166333}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .200000003
  springForce: {x: 0, y: -9.99999975e-05, z: 0}
  colliders:
  - {fileID: 40452471}
  - {fileID: 131941410}
  debug: 1
  threshold: .00999999978
--- !u!1 &799897868
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100124, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 799897869}
  m_Layer: 0
  m_Name: Character1_LeftHandMiddle4
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &799897869
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400124, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 799897868}
  m_LocalRotation: {x: -.70595032, y: .0339926817, z: .00647477666, w: .707415521}
  m_LocalPosition: {x: -.0220136587, y: .000911015086, z: .00011725739}
  m_LocalScale: {x: 1.00000286, y: 1.00000143, z: 1.00000167}
  m_Children: []
  m_Father: {fileID: 513668349}
--- !u!1 &806692837
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100126, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 806692838}
  m_Layer: 0
  m_Name: J_L_Mune_02
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &806692838
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400126, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 806692837}
  m_LocalRotation: {x: .0565429255, y: .704842508, z: -.0565429255, w: .704842508}
  m_LocalPosition: {x: -.163014352, y: 9.76996256e-17, z: -4.07336821e-18}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 190657104}
--- !u!1001 &814876588
Prefab:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Modification:
    m_TransformParent: {fileID: 0}
    m_Modifications:
    - target: {fileID: 400000, guid: 79674db77adfc4d6f9f17fb043493b1e, type: 2}
      propertyPath: m_LocalPosition.x
      value: -.100000001
      objectReference: {fileID: 0}
    - target: {fileID: 400000, guid: 79674db77adfc4d6f9f17fb043493b1e, type: 2}
      propertyPath: m_LocalPosition.y
      value: 1.29999995
      objectReference: {fileID: 0}
    - target: {fileID: 400000, guid: 79674db77adfc4d6f9f17fb043493b1e, type: 2}
      propertyPath: m_LocalPosition.z
      value: -2
      objectReference: {fileID: 0}
    - target: {fileID: 400000, guid: 79674db77adfc4d6f9f17fb043493b1e, type: 2}
      propertyPath: m_LocalRotation.x
      value: .126198977
      objectReference: {fileID: 0}
    - target: {fileID: 400000, guid: 79674db77adfc4d6f9f17fb043493b1e, type: 2}
      propertyPath: m_LocalRotation.y
      value: 0
      objectReference: {fileID: 0}
    - target: {fileID: 400000, guid: 79674db77adfc4d6f9f17fb043493b1e, type: 2}
      propertyPath: m_LocalRotation.z
      value: 0
      objectReference: {fileID: 0}
    - target: {fileID: 400000, guid: 79674db77adfc4d6f9f17fb043493b1e, type: 2}
      propertyPath: m_LocalRotation.w
      value: .992004991
      objectReference: {fileID: 0}
    m_RemovedComponents: []
  m_ParentPrefab: {fileID: 100100000, guid: 79674db77adfc4d6f9f17fb043493b1e, type: 2}
  m_RootGameObject: {fileID: 1891897644}
  m_IsPrefabParent: 0
  m_IsExploded: 1
--- !u!1 &816336981
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100128, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 816336982}
  m_Layer: 0
  m_Name: J_R_SkirtBack_02
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &816336982
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400128, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 816336981}
  m_LocalRotation: {x: 0, y: -0, z: -0, w: 1}
  m_LocalPosition: {x: .183333844, y: 3.32518404e-08, z: 5.25522807e-08}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 1506359253}
--- !u!1 &823528346
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100130, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 823528347}
  m_Layer: 0
  m_Name: Character1_LeftHandPinky4
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &823528347
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400130, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 823528346}
  m_LocalRotation: {x: -.0478358008, y: -.00384245673, z: .00305436272, w: .998843193}
  m_LocalPosition: {x: -.0192093309, y: -.000299237057, z: -2.33776791e-05}
  m_LocalScale: {x: 1.00000536, y: 1.00000429, z: 1.0000037}
  m_Children: []
  m_Father: {fileID: 225219451}
--- !u!1 &865079896
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100132, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 865079897}
  m_Layer: 0
  m_Name: Character1_RightHandThumb2
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &865079897
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400132, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 865079896}
  m_LocalRotation: {x: .0329685099, y: .0110797314, z: .000129658321, w: .999395013}
  m_LocalPosition: {x: -.032029476, y: .00112795376, z: .000602410873}
  m_LocalScale: {x: .999999881, y: .999999762, z: .999999881}
  m_Children:
  - {fileID: 1730589241}
  m_Father: {fileID: 577562234}
--- !u!1 &872681510
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100134, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 872681511}
  m_Layer: 0
  m_Name: Character1_Neck
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &872681511
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400134, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 872681510}
  m_LocalRotation: {x: .00717845419, y: .00183990225, z: -.179328784, w: .983761311}
  m_LocalPosition: {x: -.156851307, y: .00829847902, z: .000286695082}
  m_LocalScale: {x: 1.00000048, y: 1.00000083, z: 1.00000048}
  m_Children:
  - {fileID: 488038983}
  m_Father: {fileID: 131941409}
--- !u!1 &881173167
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100136, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 881173168}
  m_Layer: 0
  m_Name: Character1_LeftHandPinky1
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &881173168
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400136, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 881173167}
  m_LocalRotation: {x: -.111805744, y: .131166488, z: .200052738, w: .964506984}
  m_LocalPosition: {x: -.0657528415, y: -.0278355982, z: -.00228359317}
  m_LocalScale: {x: 1.00000179, y: 1.00000191, z: 1.00000119}
  m_Children:
  - {fileID: 306991932}
  m_Father: {fileID: 1773145656}
--- !u!1 &939457430
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100138, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 939457431}
  - 137: {fileID: 939457432}
  m_Layer: 0
  m_Name: button
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &939457431
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400138, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 939457430}
  m_LocalRotation: {x: 0, y: -0, z: -0, w: 1}
  m_LocalPosition: {x: -0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 956127115}
--- !u!137 &939457432
SkinnedMeshRenderer:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 13700006, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 939457430}
  m_Enabled: 1
  m_CastShadows: 1
  m_ReceiveShadows: 1
  m_LightmapIndex: 255
  m_LightmapTilingOffset: {x: 1, y: 1, z: 0, w: 0}
  m_Materials:
  - {fileID: 2100000, guid: bb570020a8c3bad4bbf803af20e78937, type: 2}
  m_SubsetIndices: 
  m_StaticBatchRoot: {fileID: 0}
  m_UseLightProbes: 0
  m_LightProbeAnchor: {fileID: 0}
  m_ScaleInLightmap: 1
  m_SortingLayer: 0
  m_SortingOrder: 0
  m_SortingLayerID: 0
  serializedVersion: 2
  m_Quality: 0
  m_UpdateWhenOffscreen: 0
  m_Mesh: {fileID: 4300038, guid: 8f0565f23a2b58541a475bd3c1393052, type: 3}
  m_Bones:
  - {fileID: 446106748}
  - {fileID: 106688572}
  - {fileID: 1485397909}
  - {fileID: 1186190820}
  - {fileID: 152865031}
  - {fileID: 190657104}
  - {fileID: 1814955744}
  - {fileID: 102080527}
  - {fileID: 1279862044}
  - {fileID: 1939735931}
  - {fileID: 1768823275}
  - {fileID: 2069753249}
  - {fileID: 318665382}
  - {fileID: 2088354532}
  m_BlendShapeWeights: []
  m_RootBone: {fileID: 446106748}
  m_AABB:
    m_Center: {x: 3.7252903e-08, y: -.0879671797, z: .0640728623}
    m_Extent: {x: .0125460057, y: .179515868, z: .0136840045}
  m_DirtyAABB: 0
--- !u!1 &948428057
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100140, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 948428058}
  - 114: {fileID: 948428059}
  m_Layer: 0
  m_Name: Locator_RightUpLeg_Middle
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &948428058
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400140, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 948428057}
  m_LocalRotation: {x: -.496062458, y: -.503486454, z: -.514882326, w: .485097557}
  m_LocalPosition: {x: -.147532731, y: .00330244587, z: -.00549252145}
  m_LocalScale: {x: 1.00000024, y: 1.00000036, z: 1.00000048}
  m_Children: []
  m_Father: {fileID: 1165093566}
--- !u!114 &948428059
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400048, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 948428057}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: fcb73b690c023734fb267911061a15c6, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  radius: .0799999982
--- !u!1 &949550391
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100142, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 949550392}
  m_Layer: 0
  m_Name: J_L_HairSide_02
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &949550392
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400142, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 949550391}
  m_LocalRotation: {x: -.518709004, y: .0713150054, z: -.141533583, w: .840132952}
  m_LocalPosition: {x: -.0707323477, y: 5.47808467e-17, z: -8.08263124e-17}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 592033167}
--- !u!1 &950840717
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100144, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 950840718}
  m_Layer: 0
  m_Name: Character1_LeftHandIndex2
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &950840718
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400144, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 950840717}
  m_LocalRotation: {x: .00227755145, y: -.0106160678, z: -.0041946047, w: .999932289}
  m_LocalPosition: {x: -.0242603701, y: .0025070603, z: -.00118659949}
  m_LocalScale: {x: .999999821, y: .999999762, z: .999999821}
  m_Children:
  - {fileID: 1880357753}
  m_Father: {fileID: 485737241}
--- !u!1 &956127114
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100146, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 956127115}
  m_Layer: 0
  m_Name: mesh_root
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &956127115
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400146, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 956127114}
  m_LocalRotation: {x: 0, y: -0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children:
  - {fileID: 939457431}
  - {fileID: 1546165373}
  - {fileID: 1244435686}
  - {fileID: 1696953386}
  - {fileID: 1461222387}
  - {fileID: 530244845}
  - {fileID: 1334640639}
  - {fileID: 1003557249}
  - {fileID: 571737249}
  - {fileID: 1557712468}
  - {fileID: 1848309225}
  - {fileID: 2097071409}
  - {fileID: 448246635}
  - {fileID: 2020315651}
  - {fileID: 975949783}
  m_Father: {fileID: 496637521}
--- !u!1 &961301361
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100148, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 961301362}
  m_Layer: 0
  m_Name: J_L_Sode_D01
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &961301362
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400148, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 961301361}
  m_LocalRotation: {x: 0, y: -0, z: -0, w: 1}
  m_LocalPosition: {x: -.14457126, y: -.000816515123, z: -.00739906589}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 219572118}
--- !u!1 &975949782
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100150, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 975949783}
  - 137: {fileID: 975949784}
  m_Layer: 0
  m_Name: uwagi_BK
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &975949783
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400150, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 975949782}
  m_LocalRotation: {x: 0, y: -0, z: -0, w: 1}
  m_LocalPosition: {x: -0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 956127115}
--- !u!137 &975949784
SkinnedMeshRenderer:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 13700008, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 975949782}
  m_Enabled: 1
  m_CastShadows: 1
  m_ReceiveShadows: 1
  m_LightmapIndex: 255
  m_LightmapTilingOffset: {x: 1, y: 1, z: 0, w: 0}
  m_Materials:
  - {fileID: 2100000, guid: bb570020a8c3bad4bbf803af20e78937, type: 2}
  m_SubsetIndices: 
  m_StaticBatchRoot: {fileID: 0}
  m_UseLightProbes: 0
  m_LightProbeAnchor: {fileID: 0}
  m_ScaleInLightmap: 1
  m_SortingLayer: 0
  m_SortingOrder: 0
  m_SortingLayerID: 0
  serializedVersion: 2
  m_Quality: 0
  m_UpdateWhenOffscreen: 0
  m_Mesh: {fileID: 4300030, guid: 8f0565f23a2b58541a475bd3c1393052, type: 3}
  m_Bones:
  - {fileID: 1285769754}
  - {fileID: 1896850123}
  - {fileID: 1165093566}
  - {fileID: 1316907786}
  - {fileID: 1348675350}
  - {fileID: 131941409}
  - {fileID: 2001749459}
  - {fileID: 40452470}
  - {fileID: 16110760}
  - {fileID: 728038816}
  - {fileID: 872681511}
  - {fileID: 592033167}
  - {fileID: 1519256952}
  - {fileID: 796124937}
  - {fileID: 674166333}
  - {fileID: 1135426948}
  - {fileID: 1376440492}
  - {fileID: 446106748}
  - {fileID: 106688572}
  - {fileID: 1485397909}
  - {fileID: 1186190820}
  - {fileID: 2045473787}
  - {fileID: 152865031}
  - {fileID: 190657104}
  - {fileID: 806692838}
  - {fileID: 459684210}
  - {fileID: 687882180}
  - {fileID: 236662860}
  - {fileID: 1592711364}
  - {fileID: 1814955744}
  - {fileID: 102080527}
  - {fileID: 1279862044}
  - {fileID: 1939735931}
  - {fileID: 1136257160}
  - {fileID: 1434065273}
  - {fileID: 1774119985}
  - {fileID: 1607544466}
  - {fileID: 1768823275}
  - {fileID: 2069753249}
  - {fileID: 318665382}
  - {fileID: 2088354532}
  - {fileID: 632652847}
  - {fileID: 1506359253}
  - {fileID: 1093033139}
  - {fileID: 1788083482}
  m_BlendShapeWeights: []
  m_RootBone: {fileID: 1285769754}
  m_AABB:
    m_Center: {x: -.170234561, y: .0103799701, z: 9.1470778e-05}
    m_Extent: {x: .22730422, y: .123209298, z: .140381902}
  m_DirtyAABB: 0
--- !u!1 &1003557248
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100152, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1003557249}
  - 137: {fileID: 1003557250}
  m_Layer: 0
  m_Name: Shirts
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1003557249
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400152, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1003557248}
  m_LocalRotation: {x: 0, y: -0, z: -0, w: 1}
  m_LocalPosition: {x: -0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 956127115}
--- !u!137 &1003557250
SkinnedMeshRenderer:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 13700010, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1003557248}
  m_Enabled: 1
  m_CastShadows: 1
  m_ReceiveShadows: 1
  m_LightmapIndex: 255
  m_LightmapTilingOffset: {x: 1, y: 1, z: 0, w: 0}
  m_Materials:
  - {fileID: 2100000, guid: bb570020a8c3bad4bbf803af20e78937, type: 2}
  m_SubsetIndices: 
  m_StaticBatchRoot: {fileID: 0}
  m_UseLightProbes: 0
  m_LightProbeAnchor: {fileID: 0}
  m_ScaleInLightmap: 1
  m_SortingLayer: 0
  m_SortingOrder: 0
  m_SortingLayerID: 0
  serializedVersion: 2
  m_Quality: 0
  m_UpdateWhenOffscreen: 0
  m_Mesh: {fileID: 4300032, guid: 8f0565f23a2b58541a475bd3c1393052, type: 3}
  m_Bones:
  - {fileID: 1285769754}
  - {fileID: 1896850123}
  - {fileID: 1165093566}
  - {fileID: 1316907786}
  - {fileID: 1348675350}
  - {fileID: 1098137669}
  - {fileID: 1863440484}
  - {fileID: 459684210}
  - {fileID: 687882180}
  - {fileID: 236662860}
  - {fileID: 1592711364}
  - {fileID: 1814955744}
  - {fileID: 102080527}
  - {fileID: 1176255198}
  - {fileID: 1279862044}
  - {fileID: 1939735931}
  - {fileID: 1136257160}
  - {fileID: 1434065273}
  - {fileID: 291678142}
  - {fileID: 1774119985}
  - {fileID: 1607544466}
  - {fileID: 1768823275}
  - {fileID: 2069753249}
  - {fileID: 266421331}
  - {fileID: 318665382}
  - {fileID: 2088354532}
  - {fileID: 632652847}
  - {fileID: 1506359253}
  - {fileID: 816336982}
  - {fileID: 1093033139}
  - {fileID: 1788083482}
  m_BlendShapeWeights: []
  m_RootBone: {fileID: 1285769754}
  m_AABB:
    m_Center: {x: .0769011527, y: -.0203584842, z: .000634618104}
    m_Extent: {x: .193058416, y: .115475625, z: .157715261}
  m_DirtyAABB: 0
--- !u!1 &1011098447
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100154, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1011098448}
  - 114: {fileID: 1011098449}
  m_Layer: 0
  m_Name: J_R_HairTail_03
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1011098448
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400154, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1011098447}
  m_LocalRotation: {x: -.00563738961, y: .0338028707, z: .0241097175, w: .999121785}
  m_LocalPosition: {x: -.132288486, y: -1.13242746e-16, z: -1.12687635e-16}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children:
  - {fileID: 1816472538}
  m_Father: {fileID: 1189001660}
--- !u!114 &1011098449
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400050, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1011098447}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 1816472538}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .200000003
  springForce: {x: 0, y: -9.99999975e-05, z: 0}
  colliders:
  - {fileID: 131941410}
  - {fileID: 1285769755}
  - {fileID: 728038817}
  - {fileID: 1712119452}
  debug: 1
  threshold: .00999999978
--- !u!1 &1016660597
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 0}
  m_PrefabInternal: {fileID: 0}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1016660601}
  - 33: {fileID: 1016660600}
  - 64: {fileID: 1016660599}
  - 23: {fileID: 1016660598}
  m_Layer: 0
  m_Name: Plane
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!23 &1016660598
Renderer:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 0}
  m_PrefabInternal: {fileID: 0}
  m_GameObject: {fileID: 1016660597}
  m_Enabled: 1
  m_CastShadows: 1
  m_ReceiveShadows: 1
  m_LightmapIndex: 255
  m_LightmapTilingOffset: {x: 1, y: 1, z: 0, w: 0}
  m_Materials:
  - {fileID: 2100000, guid: 330274cf2c5de4464a4b4b243b59e371, type: 2}
  m_SubsetIndices: 
  m_StaticBatchRoot: {fileID: 0}
  m_UseLightProbes: 0
  m_LightProbeAnchor: {fileID: 0}
  m_ScaleInLightmap: 1
  m_SortingLayer: 0
  m_SortingOrder: 0
  m_SortingLayerID: 0
--- !u!64 &1016660599
MeshCollider:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 0}
  m_PrefabInternal: {fileID: 0}
  m_GameObject: {fileID: 1016660597}
  m_Material: {fileID: 0}
  m_IsTrigger: 0
  m_Enabled: 1
  serializedVersion: 2
  m_SmoothSphereCollisions: 0
  m_Convex: 0
  m_Mesh: {fileID: 10209, guid: 0000000000000000e000000000000000, type: 0}
--- !u!33 &1016660600
MeshFilter:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 0}
  m_PrefabInternal: {fileID: 0}
  m_GameObject: {fileID: 1016660597}
  m_Mesh: {fileID: 10209, guid: 0000000000000000e000000000000000, type: 0}
--- !u!4 &1016660601
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 0}
  m_PrefabInternal: {fileID: 0}
  m_GameObject: {fileID: 1016660597}
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 10, y: 10, z: 10}
  m_Children: []
  m_Father: {fileID: 0}
--- !u!1 &1052484113
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100156, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1052484114}
  m_Layer: 0
  m_Name: J_R_Sode_C00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1052484114
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400156, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1052484113}
  m_LocalRotation: {x: .990508497, y: .13556996, z: .0224484317, w: .00313748489}
  m_LocalPosition: {x: -.0413878635, y: -.0489117056, z: -.0127870291}
  m_LocalScale: {x: .999999881, y: 1.0000006, z: 1.00000083}
  m_Children:
  - {fileID: 1181430473}
  m_Father: {fileID: 1593142586}
--- !u!1 &1093033138
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100158, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1093033139}
  - 114: {fileID: 1093033140}
  m_Layer: 0
  m_Name: J_R_SusoBack_00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1093033139
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400158, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1093033138}
  m_LocalRotation: {x: .00330625894, y: .0447749831, z: -.0216140393, w: .99875778}
  m_LocalPosition: {x: -0, y: -7.1054272e-17, z: 1.7763568e-17}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children:
  - {fileID: 1788083482}
  m_Father: {fileID: 632652847}
--- !u!114 &1093033140
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400052, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1093033138}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 1788083482}
  boneAxis: {x: 1, y: 0, z: 0}
  radius: .0399999991
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .400000006
  springForce: {x: 0, y: 0, z: 0}
  colliders:
  - {fileID: 1285769755}
  - {fileID: 1165093567}
  debug: 1
  threshold: .00999999978
--- !u!1 &1098137668
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100160, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1098137669}
  - 114: {fileID: 1098137670}
  m_Layer: 0
  m_Name: J_L_HairTail_05
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1098137669
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400160, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1098137668}
  m_LocalRotation: {x: -.000131465844, y: -.0136708887, z: .0328170434, w: .999367893}
  m_LocalPosition: {x: -.145978406, y: -4.66293656e-17, z: -2.45289889e-17}
  m_LocalScale: {x: 1.00000072, y: 1.00000024, z: 1.00000072}
  m_Children:
  - {fileID: 231672736}
  m_Father: {fileID: 2144630518}
--- !u!114 &1098137670
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400054, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1098137668}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 231672736}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .200000003
  springForce: {x: 0, y: -9.99999975e-05, z: 0}
  colliders:
  - {fileID: 131941410}
  - {fileID: 1285769755}
  - {fileID: 1896850124}
  - {fileID: 1712119452}
  debug: 1
  threshold: .00999999978
--- !u!1 &1106961712
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100162, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1106961713}
  m_Layer: 0
  m_Name: Character1_LeftHandThumb3
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1106961713
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400162, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1106961712}
  m_LocalRotation: {x: .000478847855, y: .014813263, z: .0371516906, w: .999199748}
  m_LocalPosition: {x: -.0175659731, y: -.00100337819, z: 8.47406045e-05}
  m_LocalScale: {x: 1.00000274, y: 1.00000215, z: 1.00000262}
  m_Children:
  - {fileID: 1659233307}
  m_Father: {fileID: 1136263130}
--- !u!1 &1109372947
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100164, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1109372948}
  m_Layer: 0
  m_Name: Character1_RightHandIndex3
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1109372948
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400164, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1109372947}
  m_LocalRotation: {x: -.0385661423, y: -.0144198695, z: -.00689440267, w: .999128222}
  m_LocalPosition: {x: -.0158861652, y: 1.17690138e-06, z: -.00264198286}
  m_LocalScale: {x: 1.00000155, y: 1.00000191, z: 1.00000191}
  m_Children:
  - {fileID: 653515859}
  m_Father: {fileID: 2136782254}
--- !u!1 &1135426947
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100166, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1135426948}
  - 114: {fileID: 1135426949}
  m_Layer: 0
  m_Name: J_R_HairTail_00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1135426948
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400166, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1135426947}
  m_LocalRotation: {x: .100832701, y: .0265253428, z: .977047205, w: .185763091}
  m_LocalPosition: {x: -.0334916748, y: -.072714977, z: -.058596842}
  m_LocalScale: {x: 1.00000083, y: 1.00000072, z: 1.00000048}
  m_Children:
  - {fileID: 1376440492}
  m_Father: {fileID: 488038983}
--- !u!114 &1135426949
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400056, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1135426947}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 1376440492}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .200000003
  springForce: {x: 0, y: -9.99999975e-05, z: 0}
  colliders:
  - {fileID: 728038817}
  - {fileID: 131941410}
  debug: 1
  threshold: .00999999978
--- !u!1 &1136257159
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100168, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1136257160}
  - 114: {fileID: 1136257161}
  m_Layer: 0
  m_Name: J_L_SkirtBack_00
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1136257160
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400168, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1136257159}
  m_LocalRotation: {x: -.0548462272, y: .00618536118, z: .991300344, w: .11948777}
  m_LocalPosition: {x: -.0723506138, y: -.0412710942, z: .0531522892}
  m_LocalScale: {x: 1.0000006, y: 1.0000006, z: 1.00000036}
  m_Children:
  - {fileID: 1434065273}
  - {fileID: 1774119985}
  m_Father: {fileID: 1285769754}
--- !u!114 &1136257161
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400058, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1136257159}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 1434065273}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .100000001
  springForce: {x: 0, y: 0, z: 0}
  colliders:
  - {fileID: 1896850124}
  - {fileID: 323855082}
  - {fileID: 1285769755}
  - {fileID: 84617118}
  debug: 1
  threshold: .00999999978
--- !u!1 &1136263129
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100170, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1136263130}
  m_Layer: 0
  m_Name: Character1_LeftHandThumb2
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1136263130
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400170, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1136263129}
  m_LocalRotation: {x: -.00189714041, y: .0298208669, z: -.0579465367, w: .997872412}
  m_LocalPosition: {x: -.0321454369, y: .00198592548, z: .00152294734}
  m_LocalScale: {x: .99999994, y: 1.00000012, z: .999999821}
  m_Children:
  - {fileID: 1106961713}
  m_Father: {fileID: 1952539780}
--- !u!1 &1143031830
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100172, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1143031831}
  m_Layer: 0
  m_Name: J_L_HairFront_01
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1143031831
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400172, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1143031830}
  m_LocalRotation: {x: .0557606369, y: .115110829, z: .0638536885, w: .989728749}
  m_LocalPosition: {x: -.0869358927, y: -.000555933162, z: -.00224344688}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 1884793664}
--- !u!1 &1165093565
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100174, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1165093566}
  - 114: {fileID: 1165093567}
  m_Layer: 0
  m_Name: Character1_RightUpLeg
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1165093566
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400174, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1165093565}
  m_LocalRotation: {x: .0111960014, y: .999935746, z: 1.25122178e-05, w: .00177325576}
  m_LocalPosition: {x: .0608070269, y: .00207239669, z: -.0725017488}
  m_LocalScale: {x: 1, y: 1.00000024, z: 1.00000012}
  m_Children:
  - {fileID: 608365719}
  - {fileID: 948428058}
  m_Father: {fileID: 1285769754}
--- !u!114 &1165093567
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400060, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1165093565}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: fcb73b690c023734fb267911061a15c6, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  radius: .0700000003
--- !u!1 &1176255197
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100176, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1176255198}
  m_Layer: 0
  m_Name: J_L_Skirt_02
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1176255198
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400176, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1176255197}
  m_LocalRotation: {x: .000859455846, y: 0, z: -0, w: .999999642}
  m_LocalPosition: {x: -.102915838, y: 7.56668511e-18, z: -7.47122235e-17}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 102080527}
--- !u!1 &1181430472
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100178, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1181430473}
  m_Layer: 0
  m_Name: J_R_Sode_C01
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1181430473
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400178, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1181430472}
  m_LocalRotation: {x: 0, y: -0, z: -0, w: 1}
  m_LocalPosition: {x: -.162878856, y: 2.79592651e-08, z: 3.74880305e-09}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 1052484114}
--- !u!1 &1186190819
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100180, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1186190820}
  - 114: {fileID: 1186190821}
  m_Layer: 0
  m_Name: J_R_Mune_01
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1186190820
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400180, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1186190819}
  m_LocalRotation: {x: .0174838435, y: .999847174, z: 5.84113656e-17, w: 1.61858255e-16}
  m_LocalPosition: {x: .18568334, y: -.00742481416, z: 4.73035726e-07}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children:
  - {fileID: 2045473787}
  m_Father: {fileID: 1485397909}
--- !u!114 &1186190821
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400062, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1186190819}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 2045473787}
  boneAxis: {x: 1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .5
  dragForce: .00999999978
  springForce: {x: 0, y: 0, z: 0}
  colliders: []
  debug: 1
  threshold: .00999999978
--- !u!1 &1189001659
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100182, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1189001660}
  - 114: {fileID: 1189001661}
  m_Layer: 0
  m_Name: J_R_HairTail_02
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1189001660
Transform:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 400182, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1189001659}
  m_LocalRotation: {x: .004313685, y: -.0203189235, z: .0198094845, w: .999588013}
  m_LocalPosition: {x: -.136561513, y: 1.11022302e-16, z: -5.55111479e-18}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children:
  - {fileID: 1011098448}
  m_Father: {fileID: 1376440492}
--- !u!114 &1189001661
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 11400064, guid: 69c3ed15e9d13481e8f7dc4db5532fb6,
    type: 2}
  m_PrefabInternal: {fileID: 604960618}
  m_GameObject: {fileID: 1189001659}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 37b7c58dc2d739b4c90fe59f6875debf, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  child: {fileID: 1011098448}
  boneAxis: {x: -1, y: 0, z: 0}
  radius: .0500000007
  isUseEachBoneForceSettings: 1
  stiffnessForce: .00999999978
  dragForce: .200000003
  springForce: {x: 0, y: -9.99999975e-05, z: 0}
  colliders:
  - {fileID: 728038817}
  - {fileID: 1593142587}
  - {fileID: 131941410}
  - {fileID: 1712119452}
  debug: 1
  threshold: .00999999978
--- !u!1 &1190436543
GameObject:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {fileID: 100184, guid: 69c3ed15e9d13481e8f7dc4db5532fb6, type: 2}
  m_PrefabInternal: {fileID: 604960618}
  serializedVersion: 4
  m_Component:
  - 4: {fileID: 1190436544}
  m_Layer: 0
  m_Name: Character1_RightHandMiddl
```
