using UnityEngine;
using UnityEngine.AI;

namespace DungeonSurvivor.Enemies
{
    [RequireComponent(typeof(Enemy), typeof(NavMeshAgent))]
    public class EnemyAnimator : MonoBehaviour
    {
        [Header("State names in the Animator Controller")]
        [SerializeField] private string idleState = "Goblin_Idle";
        [SerializeField] private string runState = "Goblin_Run";
        [SerializeField] private string deathState = "Goblin_Death";
        [SerializeField] private string backwardsState = "";

        [Header("Tuning")]
        [SerializeField] private float blendTime = 0.12f;
        [SerializeField] private float runThreshold = 0.3f;

        [SerializeField] private float runClipSpeed = 2.61f;
        [SerializeField] private float backwardsClipSpeed = 1f;

        private Enemy enemy;
        private NavMeshAgent agent;
        private Animator animator;

        private string currentState;
        private bool isDead;

        private void Awake()
        {
            enemy = GetComponent<Enemy>();
            agent = GetComponent<NavMeshAgent>();

            animator = GetComponentInChildren<Animator>();
        }

        private void OnEnable()
        {
            enemy.OnAttackStarted += HandleAttack;
            enemy.OnDeath += HandleDeath;
        }

        private void OnDisable()
        {
            enemy.OnAttackStarted -= HandleAttack;
            enemy.OnDeath -= HandleDeath;
        }

        private void Update()
        {
            if (isDead || enemy.IsAttacking)
            {
                return;
            }

            float speed = agent.velocity.magnitude;
            bool running = speed > runThreshold;

            bool backwards = running && backwardsState != ""
                && Vector3.Dot(agent.velocity, transform.forward) < 0f;

            float clipSpeed = backwards ? backwardsClipSpeed : runClipSpeed;
            animator.speed = running ? speed / clipSpeed : 1f;

            string wanted = backwards ? backwardsState : running ? runState : idleState;
            if (wanted != currentState)
            {
                Play(wanted, Random.Range(0f, 0.6f));
            }
        }

        private void HandleAttack(string attackState)
        {
            animator.speed = 1f;
            Play(attackState, 0f);
        }

        private void HandleDeath(Enemy _)
        {
            isDead = true;
            animator.speed = 1f;
            Play(deathState, 0f);
        }

        private void Play(string state, float startTime)
        {
            currentState = state;
            animator.CrossFadeInFixedTime(state, blendTime, 0, startTime);
        }
    }
}
