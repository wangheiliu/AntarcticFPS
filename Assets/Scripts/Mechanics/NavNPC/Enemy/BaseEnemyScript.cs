using System;
using Unity.Collections;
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
        [SerializeField] private float detectionDistance = 10f;
        [SerializeField]private float loseSightCounter = 0f;
        [SerializeField] private float maxSpeed = 5f;
        [SerializeField] [Tooltip("The maximum distance the enemy can be from the target")] 
        private float maxDistanceFromTarget = 2f;
        [SerializeField] [Tooltip("The angle within which the enemy can detect the player")] 
        private float detectionAngle = 45f;
        [SerializeField] private float loseTime = 5f;

        [Header("Enemy Targeting")]
        [SerializeField] private Transform target;
        [SerializeField] private LayerMask playerMask;
        private LayerMask playerNameLayerMask;
        private float baseSpeed;
        private Collider[] hitsCollider = new Collider[1];
        private Transform Target
        {
            get => target;
            set
            {
                if (target == value) return;
                target = value;
                if (target == null)
                {
                    targetController = null;
                    return;
                }
                targetController = target.GetComponent<CharacterController>();
            }
        }
        [SerializeField] private CharacterController targetController;

        protected bool isInRange = false;
        protected bool isInSight = false;
        protected bool isInFieldOfView = false;
        protected bool isRotating = false;
        void Start()
        {
            playerMask = LayerMask.GetMask("Player");
            playerNameLayerMask = LayerMask.NameToLayer("Player");
            baseSpeed = agent.speed;
        }

        // Update is called once per frame
        void Update()
        {
            //probably add a range to find the closest target
            Target = FindClosestTarget();
            CheckBounds();
            if (Target == null) return;

            Vector3 move = Target.position - (maxDistanceFromTarget * transform.forward);
            agent.SetDestination(move);
            CalculateSpeed();
            
        }

        private void CalculateSpeed()
        {
            if (targetController == null) return;
            if (agent.velocity.sqrMagnitude < 0.01f || targetController.velocity.sqrMagnitude < 0.01f)
            {
                agent.speed = Mathf.MoveTowards(agent.speed, baseSpeed, Time.deltaTime * 5f);
                return;
            };

            isInRange = IsTargetInRange();
            //add lerping to the speed calculation so that the agent doesn't instantly change speed when the target is moving.
            if (isInRange)
            {
                agent.speed = Mathf.MoveTowards(agent.speed, maxSpeed, Time.deltaTime * 5f);
                //Debug.Log($"Agent is closer to the target than the destination. Setting speed to max speed. Distance to Target: {distanceToTarget}, Range: {range}");
                return;
            } else
            {
                float dot = Vector3.Dot(agent.velocity.normalized, targetController.velocity.normalized);
                float desiredSpeed = Mathf.Clamp(targetController.velocity.magnitude * -dot, baseSpeed, maxSpeed);
                agent.speed = Mathf.MoveTowards(agent.speed, desiredSpeed, Time.deltaTime * 5f);
                return;
            }
            // check if an agent is closer to the target's actual position than the desired destination.
            /*
            Debug.Log($"Base Speed: {baseSpeed}, Speed: {agent.speed}, Dot: {dot}");*/
        }

        private Transform FindClosestTarget()
        {
            /*Transform tryTarget = null;
            isInRange = IsTargetInRange();
            if (!isInRange)
            {
                //Debug.Log("Target is not in range");
                return LoseSightOfTarget() ? Target : null;
            }
            if (Target != null)
            {
                if (Vector3.Distance(transform.position, Target.position) > detectionDistance)
                {
                    if (!LoseSightOfTarget())
                    {
                        loseSightCounter = 0f;
                        Debug.Log("Lost sight of target");
                        return null;
                    }
                }
            }
            if (Physics.Raycast(transform.position, transform.forward * detectionDistance, out RaycastHit hit, detectionDistance))
            {
                if (hit.transform == Target) return Target;
                if (hit.transform.gameObject.layer != playerNameLayerMask)
                {
                    Debug.Log($"Hit object is not player. Hit object: {hit.transform.name}, Layer: {hit.transform.gameObject.layer}, Player Layer: {playerNameLayerMask}");
                    return LoseSightOfTarget() ? Target : null;
                }

                if (hit.transform.CompareTag("Player"))
                {
                    isInSight = true;
                    loseSightCounter = 0f;
                    tryTarget = hit.transform;
                } else
                {
                    Debug.Log($"Hit object is not player. Hit object: {hit.transform.name}, Layer: {hit.transform.gameObject.layer}, Player Layer: {playerNameLayerMask}");
                    isInSight = false;
                }
            } 

            if (tryTarget == null)
            {
                isInSight = false;
                Debug.Log("No target in sight");
                loseSightCounter = 0f;
                return LoseSightOfTarget() ? Target : null;
            }

            if (isInSight)
            {
                Vector3 directionToTarget = (tryTarget.position - transform.position).normalized;
                float angleToTarget = Vector3.SignedAngle(transform.forward, directionToTarget, Vector3.up);
                Debug.Log($"Angle to Target: {angleToTarget}, Detection Angle: {detectionAngle}");
                if (angleToTarget < detectionAngle && angleToTarget > -detectionAngle)
                {
                    loseSightCounter = 0f;
                    isInFieldOfView = true;
                    return tryTarget;
                } else
                {
                    isInFieldOfView = false;
                    Debug.Log("Target out of field of view");
                    return LoseSightOfTarget() ? Target : null;
                }
            }
            
            if (LoseSightOfTarget())
            {
                loseSightCounter = 0f;
                return Target;
            } else
            {
                loseSightCounter = 0f;
                Debug.Log("Lost sight of target");
            }*/
            int hits = Physics.OverlapSphereNonAlloc(transform.position + (transform.forward * detectionDistance), detectionDistance, hitsCollider, layerMask: playerMask);
            if (hits == 0 && hitsCollider[0] == null)
            {
                loseSightCounter += Time.deltaTime;
                return LoseSightOfTarget() ? Target : null;
            }

            Transform closestTarget = hitsCollider[0].transform;

            Vector3 dirToTarget = (closestTarget.position - transform.position).normalized;
            float angleCheck = Vector3.SignedAngle(transform.forward, dirToTarget, Vector3.up);
            //Debug.Log($"Angle that the enemy saw is {angleCheck}");
            if (angleCheck < detectionAngle && angleCheck > -detectionAngle)
            {
                isInFieldOfView = true;
            } else
            {
                isInFieldOfView = false;
                //Debug.Log("Target out of field of view");
                return LoseSightOfTarget() ? Target : null;
            }

            if (Physics.Raycast(transform.position, dirToTarget, out RaycastHit hit, detectionDistance))
            {
                //Debug.Log("Raycasting to target");
                if (Target == hit.collider.transform)
                {
                    return Target;
                }
                if (isInFieldOfView)
                {
                    loseSightCounter = 0f;
                    isInFieldOfView = true;
                    return closestTarget;
                } else
                {
                    isInFieldOfView = false;
                    //Debug.Log("Target out of field of view");
                    loseSightCounter += Time.deltaTime;
                    return LoseSightOfTarget() ? Target : null;
                }
            } else
            {
                isInFieldOfView = false;
                //Debug.Log("Target out of field of view");
                loseSightCounter += Time.deltaTime;
                return LoseSightOfTarget() ? Target : null;
            }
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
        private bool IsTargetInRange()
        {
            if (Target == null || targetController == null)
            {
                if (Physics.Raycast(transform.position, transform.forward * detectionDistance, out RaycastHit hit, detectionDistance, playerMask))
                {
                    if (hit.transform.CompareTag("Player"))
                    {
                        Target = hit.transform;
                        targetController = Target.GetComponent<CharacterController>();
                        return true;
                    }
                }
                return false;   
            }
            float distanceToTarget = (Target.position - agent.transform.position).magnitude;
            float range = (Target.forward * maxDistanceFromTarget).magnitude;
            if (distanceToTarget < range)
            {
                return true;
            } else
            {
                return false;
            }
        }
        private void OnDrawGizmos()
        {
            Gizmos.DrawWireSphere(transform.position + (transform.forward * detectionDistance), detectionDistance);
        }

        private void CheckBounds()
        {
            if (Target != null) return;
            if (!NavMesh.FindClosestEdge(transform.position, out NavMeshHit hit, NavMesh.AllAreas))
            {
                Debug.Log("No nearest edge found");
                agent.updateRotation = true;
                return;
            }
            float dot = Vector3.Dot(transform.forward, (hit.position - transform.position).normalized);
            Debug.Log($"Enemy dot is: {dot}");

            if (hit.distance > 1f)
            {
                agent.updateRotation = true;
                return;
            }

            if (dot < 0.35f && !isRotating)
            {
                Debug.Log("Enemy is facing away from the wall.");
                agent.updateRotation = true;
                return;
            }

            //Debug.Log($"Nearest edge distance is: {hit.distance}");
            //Debug.Log("Rotating...");
            agent.updateRotation = false;
            Vector3 desiredDir = -(hit.position - transform.position).normalized;
            Quaternion desiredRot = Quaternion.LookRotation(desiredDir);

            if (Quaternion.Angle(transform.rotation, desiredRot) < 5f)
            {
                agent.updateRotation = true;
                isRotating = false;
                return;
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, desiredRot, agent.angularSpeed * Time.deltaTime);
            isRotating = true;
            agent.updateRotation = true;
        }
    }
}

