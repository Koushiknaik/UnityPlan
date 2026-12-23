using UnityEngine;

public class LevelUpVFX : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;

    // ---------- Unity Messages ----------

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
    }

    private void Start()
    {
        if (animator == null || animator.runtimeAnimatorController == null)
        {
            Destroy(gameObject);
            return;
        }

        Destroy(gameObject, GetAnimationDuration());
    }

    // ---------- Private Methods ----------

    private float GetAnimationDuration()
    {
        // Force an update so the current state info is valid.
        animator.Update(0f);

        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);

        return state.length / Mathf.Max(0.01f, Mathf.Abs(animator.speed));
    }
}