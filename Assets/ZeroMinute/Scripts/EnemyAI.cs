using UnityEngine;
using UnityEngine.AI;

namespace ZeroMinute
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class EnemyAI : MonoBehaviour
    {
        public enum State
        {
            Patrol,
            Suspicious,
            Chase,
            Attack,
            Stunned
        }

        [Header("Perception")]
        [SerializeField] private float viewDistance = 11f;
        [SerializeField] private float viewAngle = 72f;
        [SerializeField] private float loseDistance = 17f;

        [Header("Combat")]
        [SerializeField] private float attackRange = 1.75f;
        [SerializeField] private int damage = 18;
        [SerializeField] private float attackCooldown = 1.4f;

        private NavMeshAgent agent;
        private Transform player;
        private Transform[] waypoints;
        private int waypointIndex;
        private float lastAttack;
        private float stunTimer;
        private float suspicion;
        private float patrolSpeed = 2.35f;
        private float chaseSpeed = 3.8f;
        private Renderer bodyRenderer;
        private Color normalColor;

        public State CurrentState { get; private set; } = State.Patrol;
        public float PatrolSpeed => patrolSpeed;
        public int Damage => damage;

        public void Configure(Transform[] patrolPoints, float speed = 2.6f, int hitDamage = 18)
        {
            waypoints = patrolPoints;
            damage = hitDamage;
            patrolSpeed = speed;
            chaseSpeed = speed + 1.25f;
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            agent.speed = patrolSpeed;
            agent.acceleration = 12f;
            agent.angularSpeed = 480f;
            agent.stoppingDistance = 1.2f;
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            bodyRenderer = GetComponentInChildren<Renderer>();
            if (bodyRenderer != null) normalColor = bodyRenderer.material.color;
        }

        private void Start()
        {
            player = ZeroMinuteGame.Instance?.Player?.transform;
            GoToCurrentWaypoint();
        }

        private void Update()
        {
            if (player == null || !agent.isOnNavMesh || Time.timeScale <= 0f) return;

            if (CurrentState == State.Stunned)
            {
                stunTimer -= Time.deltaTime;
                if (stunTimer <= 0f)
                {
                    CurrentState = State.Patrol;
                    agent.isStopped = false;
                    if (bodyRenderer != null) bodyRenderer.material.color = normalColor;
                    GoToCurrentWaypoint();
                }
                return;
            }

            float distance = Vector3.Distance(transform.position, player.position);
            bool seesPlayer = CanSeePlayer(distance);

            if (seesPlayer)
            {
                suspicion = Mathf.Min(1f, suspicion + Time.deltaTime * 2.5f);
            }
            else
            {
                suspicion = Mathf.Max(0f, suspicion - Time.deltaTime * 0.45f);
            }

            if (distance <= attackRange && seesPlayer)
            {
                CurrentState = State.Attack;
            }
            else if (suspicion >= 0.55f || (CurrentState == State.Chase && distance <= loseDistance))
            {
                CurrentState = State.Chase;
            }
            else if (suspicion > 0.05f)
            {
                CurrentState = State.Suspicious;
            }
            else
            {
                CurrentState = State.Patrol;
            }

            switch (CurrentState)
            {
                case State.Patrol:
                    Patrol();
                    break;
                case State.Suspicious:
                    agent.isStopped = true;
                    RotateTowards(player.position, 2f);
                    break;
                case State.Chase:
                    agent.isStopped = false;
                    agent.speed = chaseSpeed;
                    agent.SetDestination(player.position);
                    break;
                case State.Attack:
                    Attack();
                    break;
            }
        }

        private bool CanSeePlayer(float distance)
        {
            if (distance > viewDistance) return false;
            Vector3 origin = transform.position + Vector3.up * 1.35f;
            Vector3 target = player.position + Vector3.up * 1.1f;
            Vector3 direction = (target - origin).normalized;
            if (Vector3.Angle(transform.forward, direction) > viewAngle * 0.5f) return false;

            if (Physics.Raycast(origin, direction, out RaycastHit hit, viewDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.transform == player || hit.transform.IsChildOf(player);
            }
            return false;
        }

        private void Patrol()
        {
            agent.isStopped = false;
            agent.speed = patrolSpeed;
            if (waypoints == null || waypoints.Length == 0) return;
            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.15f)
            {
                waypointIndex = (waypointIndex + 1) % waypoints.Length;
                GoToCurrentWaypoint();
            }
        }

        private void GoToCurrentWaypoint()
        {
            if (waypoints == null || waypoints.Length == 0 || !agent.isOnNavMesh) return;
            agent.SetDestination(waypoints[waypointIndex].position);
        }

        private void Attack()
        {
            agent.isStopped = true;
            RotateTowards(player.position, 8f);
            if (Time.time >= lastAttack + attackCooldown)
            {
                lastAttack = Time.time;
                player.GetComponent<PlayerHealth>()?.TakeDamage(damage, transform.position);
                AudioSynth.Play(transform.position, AudioSynth.Tone.Enemy, 0.42f);
            }
        }

        private void RotateTowards(Vector3 point, float speed)
        {
            Vector3 flat = point - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.01f) return;
            Quaternion rotation = Quaternion.LookRotation(flat);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotation, speed * Time.deltaTime);
        }

        public void Stun(float duration)
        {
            stunTimer = Mathf.Max(stunTimer, duration);
            CurrentState = State.Stunned;
            if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
            if (bodyRenderer != null) bodyRenderer.material.color = new Color(0.15f, 0.95f, 1f);
        }
    }
}
