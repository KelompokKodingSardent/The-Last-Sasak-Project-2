using TheLastSasak.EditorTools;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Idempotent generator for Player remake Animator Controller (Re-make §34.1–34.4 / §4.5 / T-101).
/// Creates a facing-relative 2D locomotion Blend Tree, Upper Body light-attack layer, and Full Body
/// action layer. Placeholder clips keep greybox compiling until final Baiq animation is authored.
/// </summary>
public static class GeneratePlayerAnimatorController
{
    public const string AnimationFolder = SasakEditorPaths.Root + "/Art/Animation/Player";
    public const string ControllerPath = AnimationFolder + "/AC_Player_Remake.controller";
    public const string ClipsFolder = AnimationFolder + "/Clips";

    const string MenuPath = "The Last Sasak/Presentation/Generate Player Animator Controller";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(AnimationFolder);
        SasakEditorPaths.EnsureFolder(ClipsFolder);

        AnimationClip idle = EnsureClip("Anim_Player_Idle", loop: true);
        AnimationClip moveN = EnsureClip("Anim_Player_MoveN", loop: true);
        AnimationClip moveE = EnsureClip("Anim_Player_MoveE", loop: true);
        AnimationClip moveS = EnsureClip("Anim_Player_MoveS", loop: true);
        AnimationClip moveW = EnsureClip("Anim_Player_MoveW", loop: true);
        AnimationClip lightAttack = EnsureClip("Anim_Player_LightAttack", loop: false);
        AnimationClip heavyAttack = EnsureClip("Anim_Player_HeavyAttack", loop: false);
        AnimationClip dodge = EnsureClip("Anim_Player_Dodge", loop: false);
        AnimationClip parry = EnsureClip("Anim_Player_Parry", loop: false);
        AnimationClip parrySuccess = EnsureClip("Anim_Player_ParrySuccess", loop: false);
        AnimationClip hit = EnsureClip("Anim_Player_Hit", loop: false);
        AnimationClip dead = EnsureClip("Anim_Player_Dead", loop: false);
        AnimationClip cinematic = EnsureClip("Anim_Player_CinematicCounter", loop: false);

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        }

        EnsureParameters(controller);
        EnsureLayers(controller);
        BuildBaseLocomotion(controller, idle, moveN, moveE, moveS, moveW);
        BuildUpperBodyLayer(controller, lightAttack);
        BuildFullBodyLayer(controller, heavyAttack, dodge, parry, parrySuccess, hit, dead, cinematic);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"[{nameof(GeneratePlayerAnimatorController)}] Wrote {ControllerPath}. " +
            "Layers: Base(Locomotion 2D Blend) / UpperBody(Light) / FullBody(Heavy|Dash|Parry|Cinematic). " +
            "Assign AC_Player_Remake on Player Visual Animator; gameplay remains Action Timeline authoritative.");
    }

    static void EnsureParameters(AnimatorController controller)
    {
        EnsureParam(controller, PlayerAnimationController.ParamSpeed, AnimatorControllerParameterType.Float);
        EnsureParam(controller, PlayerAnimationController.ParamMoveX, AnimatorControllerParameterType.Float);
        EnsureParam(controller, PlayerAnimationController.ParamMoveZ, AnimatorControllerParameterType.Float);
        EnsureParam(controller, PlayerAnimationController.ParamAttackIndex, AnimatorControllerParameterType.Int);
        EnsureParam(controller, PlayerAnimationController.ParamAttackSpeed, AnimatorControllerParameterType.Float);
        EnsureParam(controller, PlayerAnimationController.ParamAttackProgress, AnimatorControllerParameterType.Float);
        EnsureParam(controller, PlayerAnimationController.ParamAttack, AnimatorControllerParameterType.Trigger);
        EnsureParam(controller, PlayerAnimationController.ParamAttackCategory, AnimatorControllerParameterType.Int);
        EnsureParam(controller, PlayerAnimationController.ParamUseUpperBody, AnimatorControllerParameterType.Bool);
        EnsureParam(controller, PlayerAnimationController.ParamUseFullBody, AnimatorControllerParameterType.Bool);
        EnsureParam(controller, PlayerAnimationController.ParamDodge, AnimatorControllerParameterType.Trigger);
        EnsureParam(controller, PlayerAnimationController.ParamParry, AnimatorControllerParameterType.Trigger);
        EnsureParam(controller, PlayerAnimationController.ParamParrySuccess, AnimatorControllerParameterType.Trigger);
        EnsureParam(controller, PlayerAnimationController.ParamHit, AnimatorControllerParameterType.Trigger);
        EnsureParam(controller, PlayerAnimationController.ParamDead, AnimatorControllerParameterType.Bool);
        EnsureParam(controller, PlayerAnimationController.ParamActionState, AnimatorControllerParameterType.Int);
    }

    static void EnsureParam(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        for (int i = 0; i < controller.parameters.Length; i++)
        {
            if (controller.parameters[i].name == name)
                return;
        }

        controller.AddParameter(name, type);
    }

    static void EnsureLayers(AnimatorController controller)
    {
        // Layer 0 exists as Base Layer.
        while (controller.layers.Length < 3)
        {
            string layerName = controller.layers.Length == 1 ? "UpperBody" : "FullBody";
            controller.AddLayer(layerName);
        }

        AnimatorControllerLayer[] layers = controller.layers;
        layers[0].name = "BaseLocomotion";
        layers[0].defaultWeight = 1f;

        layers[1].name = "UpperBody";
        layers[1].defaultWeight = 0f;
        layers[1].blendingMode = AnimatorLayerBlendingMode.Override;

        layers[2].name = "FullBody";
        layers[2].defaultWeight = 0f;
        layers[2].blendingMode = AnimatorLayerBlendingMode.Override;

        controller.layers = layers;
    }

    static void BuildBaseLocomotion(
        AnimatorController controller,
        AnimationClip idle,
        AnimationClip moveN,
        AnimationClip moveE,
        AnimationClip moveS,
        AnimationClip moveW)
    {
        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        ClearStates(sm);

        BlendTree tree = new BlendTree
        {
            name = "Locomotion_FacingRelative_2D",
            blendType = BlendTreeType.FreeformDirectional2D,
            blendParameter = PlayerAnimationController.ParamMoveX,
            blendParameterY = PlayerAnimationController.ParamMoveZ,
            useAutomaticThresholds = false
        };
        AssetDatabase.AddObjectToAsset(tree, controller);

        tree.AddChild(idle, new Vector2(0f, 0f));
        tree.AddChild(moveN, new Vector2(0f, 1f));
        tree.AddChild(moveE, new Vector2(1f, 0f));
        tree.AddChild(moveS, new Vector2(0f, -1f));
        tree.AddChild(moveW, new Vector2(-1f, 0f));

        AnimatorState loco = sm.AddState("Locomotion", new Vector3(300f, 0f, 0f));
        loco.motion = tree;
        sm.defaultState = loco;
    }

    static void BuildUpperBodyLayer(AnimatorController controller, AnimationClip lightAttack)
    {
        AnimatorStateMachine sm = controller.layers[1].stateMachine;
        ClearStates(sm);

        AnimatorState empty = sm.AddState("UpperBody_Empty", new Vector3(200f, 0f, 0f));
        AnimatorState attack = sm.AddState("UpperBody_LightAttack", new Vector3(450f, 0f, 0f));
        attack.motion = lightAttack;
        sm.defaultState = empty;

        AnimatorStateTransition toAttack = empty.AddTransition(attack);
        toAttack.AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimationController.ParamAttack);
        toAttack.AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimationController.ParamUseUpperBody);
        toAttack.hasExitTime = false;
        toAttack.duration = 0.05f;

        AnimatorStateTransition back = attack.AddTransition(empty);
        back.hasExitTime = true;
        back.exitTime = 0.9f;
        back.duration = 0.08f;
    }

    static void BuildFullBodyLayer(
        AnimatorController controller,
        AnimationClip heavyAttack,
        AnimationClip dodge,
        AnimationClip parry,
        AnimationClip parrySuccess,
        AnimationClip hit,
        AnimationClip dead,
        AnimationClip cinematic)
    {
        AnimatorStateMachine sm = controller.layers[2].stateMachine;
        ClearStates(sm);

        AnimatorState empty = sm.AddState("FullBody_Empty", new Vector3(180f, 0f, 0f));
        AnimatorState heavy = sm.AddState("FullBody_Heavy", new Vector3(420f, -80f, 0f));
        AnimatorState dodgeState = sm.AddState("FullBody_Dodge", new Vector3(420f, 0f, 0f));
        AnimatorState parryState = sm.AddState("FullBody_Parry", new Vector3(420f, 80f, 0f));
        AnimatorState parryOk = sm.AddState("FullBody_ParrySuccess", new Vector3(660f, 80f, 0f));
        AnimatorState hitState = sm.AddState("FullBody_Hit", new Vector3(420f, 160f, 0f));
        AnimatorState deadState = sm.AddState("FullBody_Dead", new Vector3(420f, 240f, 0f));
        AnimatorState cine = sm.AddState("FullBody_Cinematic", new Vector3(660f, -80f, 0f));

        heavy.motion = heavyAttack;
        dodgeState.motion = dodge;
        parryState.motion = parry;
        parryOk.motion = parrySuccess;
        hitState.motion = hit;
        deadState.motion = dead;
        cine.motion = cinematic;
        sm.defaultState = empty;

        AddTriggerTransition(empty, heavy, PlayerAnimationController.ParamAttack, alsoRequireFullBody: true);
        AddTriggerTransition(empty, dodgeState, PlayerAnimationController.ParamDodge);
        AddTriggerTransition(empty, parryState, PlayerAnimationController.ParamParry);
        AddTriggerTransition(empty, parryOk, PlayerAnimationController.ParamParrySuccess);
        AddTriggerTransition(empty, hitState, PlayerAnimationController.ParamHit);

        AnimatorStateTransition toDead = empty.AddTransition(deadState);
        toDead.AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimationController.ParamDead);
        toDead.hasExitTime = false;
        toDead.duration = 0.05f;

        AnimatorStateTransition toCine = empty.AddTransition(cine);
        toCine.AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimationController.ParamAttack);
        toCine.AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimationController.ParamUseFullBody);
        toCine.AddCondition(AnimatorConditionMode.Equals, 4f, PlayerAnimationController.ParamAttackCategory);
        toCine.hasExitTime = false;
        toCine.duration = 0.05f;

        AddExitToEmpty(heavy, empty);
        AddExitToEmpty(dodgeState, empty);
        AddExitToEmpty(parryState, empty);
        AddExitToEmpty(parryOk, empty);
        AddExitToEmpty(hitState, empty);
        AddExitToEmpty(cine, empty);
    }

    static void AddTriggerTransition(
        AnimatorState from,
        AnimatorState to,
        string trigger,
        bool alsoRequireFullBody = false)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        if (alsoRequireFullBody)
            t.AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimationController.ParamUseFullBody);
        t.hasExitTime = false;
        t.duration = 0.05f;
    }

    static void AddExitToEmpty(AnimatorState from, AnimatorState empty)
    {
        AnimatorStateTransition back = from.AddTransition(empty);
        back.hasExitTime = true;
        back.exitTime = 0.9f;
        back.duration = 0.08f;
    }

    static void ClearStates(AnimatorStateMachine sm)
    {
        ChildAnimatorState[] states = sm.states;
        for (int i = states.Length - 1; i >= 0; i--)
            sm.RemoveState(states[i].state);

        // Also clear any nested state machines left from prior generation.
        ChildAnimatorStateMachine[] machines = sm.stateMachines;
        for (int i = machines.Length - 1; i >= 0; i--)
            sm.RemoveStateMachine(machines[i].stateMachine);
    }

    static AnimationClip EnsureClip(string clipName, bool loop)
    {
        string path = $"{ClipsFolder}/{clipName}.anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip { name = clipName };
            AssetDatabase.CreateAsset(clip, path);
        }

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        // Ensure no gameplay-critical Animation Events remain on generated placeholders (§34.4).
        AnimationUtility.SetAnimationEvents(clip, System.Array.Empty<AnimationEvent>());

        EditorUtility.SetDirty(clip);
        return clip;
    }
}
