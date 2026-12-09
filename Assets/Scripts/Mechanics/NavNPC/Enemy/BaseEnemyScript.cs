using System.Collections.Specialized;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;


namespace Game.Mechanics.NavNPC.Enemy
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class BaseEnemyScript : MonoBehaviour
    {
        [Header("Enemy Components")]
        [SerializeField] private NavMeshAgent agent;
        [Header("Enemy Settings")]
        [SerializeField] private float seenDistance = 10f;
        private float loseSightCounter = 0f;
        [SerializeField] private float maxSpeed = 5f;
        [SerializeField] private float maxDistanceFromTarget = 2f;
        [SerializeField] private float loseTime = 5f;
        [Header("Enemy Targeting")]
        [SerializeField] private Transform target;
        [SerializeField] private LayerMask playerMask;
        private LayerMask playerNameLayerMask;
        private float baseSpeed;
        private Transform Target
        {
            get => target;
            set
            {
                if (target == value) return;
                target = value;
                if (target == null)
                {
                    controller = null;
                    return;
                }
                controller = target.GetComponent<CharacterController>();
            }
        }

        [SerializeField] private CharacterController controller;

        private bool isInRange = false;
        void Start()
        {
            playerMask = LayerMask.GetMask("Player");
            playerNameLayerMask = LayerMask.NameToLayer("Player");
            baseSpeed = agent.speed;
        }

        // Update is called once per frame
        void Update()
        {
            Target = FindClosestTarget();
            if (Target == null) return;

            Vector3 move = Target.position - (maxDistanceFromTarget * transform.forward);
            agent.SetDestination(move);
            CalculateSpeed();
            
        }

        private void CalculateSpeed()
        {
            if (controller == null) return;
            if (agent.velocity.sqrMagnitude < 0.01f || controller.velocity.sqrMagnitude < 0.01f)
            {
                agent.speed = Mathf.MoveTowards(agent.speed, baseSpeed, Time.deltaTime * 5f);
                return;
            };

            float distanceToTarget = (Target.position - agent.transform.position).magnitude;
            float range = (Target.forward * maxDistanceFromTarget).magnitude;
            if (distanceToTarget < range)
            {
                isInRange = true;
            } else
            {
                isInRange = false;
            }
            //add lerping to the speed calculation so that the agent doesn't instantly change speed when the target is moving.
            if (isInRange)
            {
                agent.speed = Mathf.MoveTowards(agent.speed, maxSpeed, Time.deltaTime * 5f);
                //Debug.Log($"Agent is closer to the target than the destination. Setting speed to max speed. Distance to Target: {distanceToTarget}, Range: {range}");
                return;
            } else
            {
                float dot = Vector3.Dot(agent.velocity.normalized, controller.velocity.normalized);
                float desiredSpeed = Mathf.Clamp(controller.velocity.magnitude * -dot, baseSpeed, maxSpeed);
                agent.speed = Mathf.MoveTowards(agent.speed, desiredSpeed, Time.deltaTime * 5f);
                return;
            }
            // check if an agent is closer to the target's actual position than the desired destination.
            /*
            Debug.Log($"Base Speed: {baseSpeed}, Speed: {agent.speed}, Dot: {dot}");*/
        }

        private Transform FindClosestTarget()
        {
            if (Physics.Raycast(transform.position, transform.forward * seenDistance, out RaycastHit hit, seenDistance))
            {
                if (hit.transform == Target) return Target;
                if (hit.transform.gameObject.layer != playerNameLayerMask) return LoseSightOfTarget() ? Target : null;
                if (hit.transform.CompareTag("Player"))
                {
                    return hit.transform;
                }
            } // add a delay before returning null so that the agent doesn't instantly lose sight of the target when it goes out of view.
            if (LoseSightOfTarget())
            {
                loseSightCounter += Time.deltaTime;
                return Target;
            } else
            {
                loseSightCounter = 0f;
                //Debug.Log("Lost sight of target");
            }
            return null;
        }

        private bool LoseSightOfTarget()
        {
            if (loseSightCounter < loseTime)
            {
                loseSightCounter += Time.deltaTime;
                //Debug.Log($"Lose Sight Counter: {loseSightCounter}");
                return true;
            } else
            {
                loseSightCounter = 0f;
                //Debug.Log("Lost sight of target");
            }
            return false;
        }
    }
}

