using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PathFinding.BehaviourTrees
{
    // UntilSuccess
    // Repeat
    public class UntilFail : Node {
        public UntilFail(string name) : base(name) { }
        
        public override Status Process() {
            if (children[0].Process() == Status.Failure) {
                Reset();
                return Status.Failure;
            }

            return Status.Running;
        }
    }
    
    public class Inverter : Node {
        public Inverter(string name) : base(name) { }
        
        public override Status Process() {
            switch (children[0].Process()) {
                case Status.Running:
                    return Status.Running;
                case Status.Failure:
                    return Status.Success;
                default:
                    return Status.Failure;
            }
        }
    }

    /*
    public class RandomSelector : PrioritySelector {
        protected override List<Node> SortChildren() => children.Shuffle().ToList();
        
        public RandomSelector(string name, int priority = 0) : base(name, priority) { }
    }
    */

    public class PrioritySelector : Selector {
        List<Node> sortedChildren;
        List<Node> SortedChildren => sortedChildren ??= SortChildren();

        Node runningChild;
        
        protected virtual List<Node> SortChildren() => children.OrderByDescending(child => child.priority).ToList();
        
        public PrioritySelector(string name, int priority = 0) : base(name, priority) { }
        
        public override void Reset()
        {
            base.Reset();
            sortedChildren = null;
            runningChild = null;
        }
        
        public override Status Process()
        {
            foreach (var child in SortedChildren) {
                switch (child.Process()) {
                    case Status.Running:
                        if (runningChild != null && runningChild != child) runningChild.Reset();
                        runningChild = child;
                        return Status.Running;
                    case Status.Success:
                        Reset();
                        return Status.Success;
                    default:
                        continue;
                }
            }

            Reset();
            return Status.Failure;
        }
    }
    
    public class Node
    {
        public enum Status { Success, Failure, Running }

        public readonly string name;
        public readonly int priority;

        public readonly List<Node> children = new();
        protected int currentChild;

        public Status LastStatus {get; protected set; }
        public int LastTickFrame {get; protected set; } = -1;

        public Node(string name = "Node", int priority = 0)
        {
            this.name = name;
            this.priority = priority;
        }

        public void AddChild(Node child) => children.Add(child);

        public virtual Status Process() => children[currentChild].Process();

        public virtual void Reset()
        {
            currentChild = 0;
            foreach (var child in children)
            {
                child.Reset();
            }
        }
    }

    public class Selector : Node
    {
        public Selector(string name, int priority = 0) : base(name, priority) { }

        public override Status Process()
        {
            while (currentChild < children.Count)
            {
                switch (children[currentChild].Process())
                {
                    case Status.Running:
                        return Status.Running;
                    case Status.Success:
                        Reset();
                        return Status.Success;
                    default:
                        currentChild++;
                        break;
                }
            }

            Reset();
            return Status.Failure;
        }
    }

    public class Sequence : Node
    {
        public Sequence(string name, int priority = 0) : base(name, priority) { }

        public override Status Process()
        {
            while (currentChild < children.Count)
            {
                switch (children[currentChild].Process())
                {
                    case Status.Running:
                        return Status.Running;
                    case Status.Failure:
                        Reset();
                        return Status.Failure;
                    default:
                        currentChild++;
                        break;
                }
            }

            Reset();
            return Status.Success;
        }
    }

    public class Leaf : Node
    {
        readonly IStrategy strategy;

        public Leaf(string name, IStrategy strategy, int priority = 0) : base(name, priority)
        {
            this.strategy = strategy;
        }

        public override Status Process()
        {
            LastStatus = strategy.Process();
            LastTickFrame = Time.frameCount;
            return LastStatus;
        }

        public override void Reset() => strategy.Reset();
    }
    public class BehaviourTree : Node
    {

        public BehaviourTree(string name) : base(name)
        {
        }

        public override Status Process()
        {
            while (currentChild < children.Count) { 
                var status = children[currentChild].Process();
                if(status != Status.Success) return status;
                currentChild++;
            }

            //Todos los hijos han terminado con éxito. Reiniciamos para volver a evaluar desde el principio.
            Reset();
            return Status.Success;
        }

        public void PrintTree()
        {
            StringBuilder sb = new StringBuilder();
            PrintNode(this, 0, sb);
            Debug.Log(sb.ToString());
        }

        static void PrintNode(Node node, int indentLevel, StringBuilder sb)
        {
            sb.Append(' ', indentLevel * 2).Append(node.name);
            if (node.priority != 0) sb.Append($" [{node.priority}]");
            sb.AppendLine();

            foreach (Node child in node.children)
            {
                PrintNode(child, indentLevel + 1, sb);
            }
        }

        // Hojas ejecutadas en este frame, en orden de evaluación, con su resultado.
        public string GetTickTrace()
        {
            StringBuilder sb = new StringBuilder();
            AppendTrace(this, sb);
            return sb.ToString();
        }

        static void AppendTrace(Node node, StringBuilder sb)
        {
            if (node is Leaf && node.LastTickFrame == Time.frameCount)
                sb.AppendLine($"{node.name} → {node.LastStatus}");

            foreach (Node child in node.children)
            {
                AppendTrace(child, sb);
            }
        }
    }
}
