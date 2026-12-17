using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
#endif

[RequireComponent(typeof(Animator))]
public class AnimatorTriggerTester : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [Tooltip("Réinitialise les autres triggers avant d'activer celui cliqué pour éviter les animations en file d'attente.")]
    [SerializeField] private bool resetOtherTriggers = true;

    public Animator TargetAnimator => animator;

    private void Reset()
    {
        animator = GetComponent<Animator>();
    }

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
    }

    public void FireTrigger(string triggerName)
    {
        if (animator == null || !animator.isInitialized) return;

        if (resetOtherTriggers)
            ResetAllTriggers();

        animator.SetTrigger(triggerName);
    }

    public void ResetAllTriggers()
    {
        if (animator == null || !animator.isInitialized) return;

        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.type == AnimatorControllerParameterType.Trigger)
            {
                animator.ResetTrigger(param.nameHash);
            }
        }
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(AnimatorTriggerTester))]
public class AnimatorTriggerTesterEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        AnimatorTriggerTester tester = (AnimatorTriggerTester)target;
        Animator animator = tester.TargetAnimator != null
            ? tester.TargetAnimator
            : tester.GetComponent<Animator>();

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Triggers de l'Animator", EditorStyles.boldLabel);

        if (animator == null || animator.runtimeAnimatorController == null)
        {
            EditorGUILayout.HelpBox("Aucun Animator Controller assigné sur l'Animator.", MessageType.Warning);
            return;
        }

        AnimatorControllerParameter[] parameters = GetParameters(animator);
        if (parameters == null) return;

        bool canTrigger = Application.isPlaying && animator.isActiveAndEnabled && animator.isInitialized;
        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Passe en Play Mode pour cliquer sur les boutons.", MessageType.Info);
        }

        int triggerCount = 0;

        EditorGUI.BeginDisabledGroup(!canTrigger);
        foreach (AnimatorControllerParameter param in parameters)
        {
            if (param.type != AnimatorControllerParameterType.Trigger)
                continue;

            triggerCount++;
            if (GUILayout.Button(param.name, GUILayout.Height(26)))
            {
                tester.FireTrigger(param.name);
            }
        }

        if (triggerCount > 0)
        {
            EditorGUILayout.Space(6);
            if (GUILayout.Button("Reset tous les triggers"))
            {
                tester.ResetAllTriggers();
            }
        }
        EditorGUI.EndDisabledGroup();

        if (triggerCount == 0)
        {
            EditorGUILayout.HelpBox("Aucun paramètre de type Trigger trouvé dans cet Animator Controller.", MessageType.None);
        }
    }

    private static AnimatorControllerParameter[] GetParameters(Animator animator)
    {
        if (Application.isPlaying && animator.isInitialized)
            return animator.parameters;

        RuntimeAnimatorController rac = animator.runtimeAnimatorController;
        if (rac is AnimatorOverrideController overrideController)
            rac = overrideController.runtimeAnimatorController;

        if (rac is AnimatorController editorController)
            return editorController.parameters;

        return null;
    }
}
#endif