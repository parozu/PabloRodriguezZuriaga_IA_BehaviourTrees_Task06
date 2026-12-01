using System;
using System.Collections.Generic;
using UnityEngine.AI;
using UnityEngine;


namespace PathFinding.BehaviourTrees
{
    public interface IStrategy
    {
        Node.Status Process();

        void Reset()
        {
            // Noop
        }
    }


    public class ActionStrategy : IStrategy
    {
        readonly Action doSomething;

        public ActionStrategy(Action doSomething)
        {
            this.doSomething = doSomething;
        }

        public Node.Status Process()
        {
            doSomething();
            return Node.Status.Success;
        }
    }

    public class Condition : IStrategy
    {
        readonly Func<bool> predicate;

        public Condition(Func<bool> predicate)
        {
            this.predicate = predicate;
        }

        public Node.Status Process() => predicate() ? Node.Status.Success : Node.Status.Failure;
    }

    public class PatrolStrategy : IStrategy
    {
        readonly Transform entity;
        readonly NavMeshAgent agent;
        readonly List<Transform> patrolPoints;
        readonly float patrolSpeed;
        bool isMovingToPoint;
        int currentIndex;
        


        public PatrolStrategy(Transform entity, NavMeshAgent agent, List<Transform> patrolPoints, float patrolSpeed = 2f)
        {
            this.entity = entity;
            this.agent = agent;
            this.patrolPoints = patrolPoints;
            this.patrolSpeed = patrolSpeed;
            this.currentIndex = 0;
            this.isMovingToPoint = false;
        }

        public Node.Status Process()
        {

            //Debug.Log(agent.remainingDistance);
            //Debug.Log($"agent.pathPending: {agent.pathPending}");

            if (currentIndex == patrolPoints.Count) return Node.Status.Success;

            var target = patrolPoints[currentIndex];

            if (!isMovingToPoint)
            {
                agent.SetDestination(target.position);
                isMovingToPoint = true;
                return Node.Status.Running;
            }
            
            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance
                && (!agent.hasPath || agent.velocity.sqrMagnitude == 0f))
            {
                currentIndex++;
                if(currentIndex >= patrolPoints.Count)
                    return Node.Status.Success;

                target = patrolPoints[currentIndex];
                agent.SetDestination(target.position);
                Debug.Log($"nextIndex: {currentIndex} ");
            }
            else if (!agent.hasPath)
            {
                agent.SetDestination(target.position);
            }

            return Node.Status.Running;
        }

        public void Reset()
        {
            currentIndex = 0;
            isMovingToPoint = false;
        }
    }

    public class MoveToTarget : IStrategy {
        readonly Transform entity;
        readonly NavMeshAgent agent;
        readonly Transform target;
        readonly float arriveDistance;

        bool hasDestination;
        Vector3 lastTargetPosition;

        public MoveToTarget(Transform entity, NavMeshAgent agent, Transform target, float arriveDistance = 1f) {
            this.entity = entity;
            this.agent = agent;
            this.target = target;
            this.arriveDistance = arriveDistance;
        }

        public Node.Status Process() {
            if (target == null || !target.gameObject.activeInHierarchy)
            {
                Stop();
                return Node.Status.Failure;
            }

            if (HasArrived())
            {
                Stop();
                return Node.Status.Success;
            }

            if (!hasDestination || (target.position - lastTargetPosition).sqrMagnitude > 0.01f)
            {
                agent.SetDestination(target.position);
                lastTargetPosition = target.position;
                hasDestination = true;
            }

            return Node.Status.Running;
        }

        bool HasArrived()
        {
            //Distancia en horizontal
            Vector3 toTarget = target.position - entity.position;
            toTarget.y = 0f;
            if (toTarget.magnitude <= arriveDistance) return true;

            return hasDestination && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f;
        }

        void Stop()
        {
            if (agent.hasPath) agent.ResetPath();
            hasDestination = false;
        }

        public void Reset() => hasDestination = false;
    }    

    public class Steal : IStrategy
    {
        readonly GameObject item;
        readonly Action<GameObject> onStolen; //Aviso a NPCScript

        public Steal(GameObject item, Action<GameObject> onStolen = null)
        {
            this.item = item;
            this.onStolen = onStolen;
        }

        public Node.Status Process()
        {
            if (item == null || !item.activeInHierarchy) return Node.Status.Failure;

            item.SetActive(false);
            onStolen?.Invoke(item);
            return Node.Status.Success;
        }
    }
}