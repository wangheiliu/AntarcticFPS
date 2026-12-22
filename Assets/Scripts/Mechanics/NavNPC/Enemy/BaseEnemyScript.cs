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
        [SerializeField] private float loseSightCounter = 0f;

        [SerializeField] private float maxSpeed = 5f;

        [SerializeField, Tooltip("The maximum distance the enemy can be from the target")]
        private float maxDistanceFromTarget = 2f;

        [SerializeField, Tooltip("The angle within which the enemy can detect the player")]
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

        private Quaternion originalRot;
        void Start()
        {
            originalRot = transform.rotation;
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
            }
            ;

            isInRange = IsTargetInRange();
            //add lerping to the speed calculation so that the agent doesn't instantly change speed when the target is moving.
            if (isInRange)
            {
                agent.speed = Mathf.MoveTowards(agent.speed, maxSpeed, Time.deltaTime * 5f);
                //Debug.Log($"Agent is closer to the target than the destination. Setting speed to max speed. Distance to Target: {distanceToTarget}, Range: {range}");
                return;
            }
            else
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
            Transform closestTarget = Target;
            int hits = Physics.OverlapSphereNonAlloc(transform.position + (transform.forward * detectionDistance), detectionDistance, hitsCollider, layerMask: playerMask);
            if (hits == 0 && hitsCollider[0] == null)
            {
                loseSightCounter += Time.deltaTime;
                return LoseSightOfTarget() ? Target : null; // fix this
            } else
            {
                closestTarget = hitsCollider[0].transform;
            }

            Vector3 dirToTarget = (closestTarget.position - transform.position).normalized;
            float angleCheck = Vector3.SignedAngle(transform.forward, dirToTarget, Vector3.up);
            //Debug.Log($"Angle that the enemy saw is {angleCheck}");
            
            if (angleCheck < detectionAngle && angleCheck > -detectionAngle)
            {
                isInFieldOfView = true;
            }
            else
            {
                isInFieldOfView = false;
                //Debug.Log("Target out of field of view");
                return LoseSightOfTarget() ? Target : null;
            }
            Debug.DrawLine(transform.position, dirToTarget);

            if (Physics.Raycast(transform.position, dirToTarget, out RaycastHit hit, detectionDistance))
            {
                //Debug.Log("Raycasting to target");
                if (Target == hit.collider.transform)
                {
                    loseSightCounter = 0f;
                    return Target;
                }

                if (!hit.transform.gameObject.CompareTag("Player"))
                {
                    return LoseSightOfTarget() ? Target : null;
                }
                if (isInFieldOfView)
                {
                    loseSightCounter = 0f;
                    isInFieldOfView = true;
                    agent.updateRotation = true;
                    return closestTarget;
                } else
                {
                    isInFieldOfView = false;
                    //Debug.Log("Target out of field of view");
                    loseSightCounter += Time.deltaTime;
                    return LoseSightOfTarget() ? Target : null;
                }
            }
            else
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
            }
            else
            {
                loseSightCounter = 0f;
                agent.ResetPath();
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
            }
            else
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
            if (Target != null) {
                agent.updateRotation = true;
                isRotating = false;
                return;  
            }
            if (!NavMesh.FindClosestEdge(transform.position, out NavMeshHit hit, NavMesh.AllAreas))
            {
                //Debug.Log("No nearest edge found");
                agent.updateRotation = true;
                isRotating = false;
                return;
            }
            Debug.Log(hit.position);
            float dot = Vector3.Dot(transform.forward, (hit.position - transform.position).normalized);
            //Debug.Log($"Enemy dot is: {dot}");
            
            if (hit.distance > 1f)
            {
                agent.updateRotation = true;
                isRotating = false;
                return;
            }
            // FOCUS DOWN HERE SOLDIER
            if (dot > 0.1f)
            {
                Debug.Log($"Enemy is facing towards the wall. Dot value: {dot}, Position: {transform.position}, Wall position: {hit.position}");
                originalRot = transform.rotation;
                agent.updateRotation = false;
                isRotating = true;
            } else
            {
                if (!isRotating)
                {
                    Debug.Log("Enemy is not rotating");
                    agent.updateRotation = true;
                    return;
                }
            }
            //if not rotating, assign desired rotation, maybe?
            Vector3 desiredDir = -(hit.position - transform.position).normalized;
            Debug.DrawLine(transform.position, (hit.position - transform.position).normalized, Color.green);
            Quaternion desiredRot = Quaternion.LookRotation(desiredDir); // this line is probably causing problems
            desiredRot.eulerAngles = new Vector3(0f, desiredRot.eulerAngles.y, 0f);
            Debug.Log($"Enemy desired rotation: {desiredRot}\nEnemy current roation: {transform.rotation}");
            agent.updateRotation = false;

            if (isRotating)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, desiredRot, agent.angularSpeed * Time.deltaTime);
            } else
            {
                agent.updateRotation = true;
            }

            if (Quaternion.Angle(transform.rotation, desiredRot) < 5f && isRotating)
            {
                agent.updateRotation = true;
                isRotating = false;
                originalRot = desiredRot;
                Debug.Log("Finished rotating");
                return;
            }
           Debug.Log($"Enemy dot is: {dot}. Is enemy rotating? {isRotating}.\n Is enemy updating its rotation automatically? {agent.updateRotation}");
        }
    }
}

