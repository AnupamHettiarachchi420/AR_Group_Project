using UnityEngine;
using UnityEngine.AI;

public class CharacterAnimator : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] NavMeshAgent agent;
    [SerializeField] CharacterController controller;
    [SerializeField] float dampTime = 0.1f;

    static readonly int SpeedHash = Animator.StringToHash("Speed");

    void Awake()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (controller == null) controller = GetComponent<CharacterController>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        if (animator == null) return;

        float speed = 0f;
        if (agent != null) speed = agent.velocity.magnitude;
        else if (controller != null) speed = controller.velocity.magnitude;

        animator.SetFloat(SpeedHash, speed, dampTime, Time.deltaTime);
    }
}