using System.Collections.Generic;
using PathFinding.BehaviourTrees;
using UnityEngine;
using UnityEngine.AI;


[RequireComponent(typeof(NavMeshAgent))]
public class NPCScript : MonoBehaviour
{
    const int EscapePriority = 100;
    const int StealPriority = 50;
    const int PatrolPriority = 10;

    [SerializeField] List<Transform> waypoints = new();
    [SerializeField] GameObject monaLisa;
    [SerializeField] GameObject gem;
    [SerializeField] GameObject van;

    [SerializeField] Alarm alarm;

    [Header("Estado")]
    [SerializeField] bool hasLoot;
    [SerializeField] bool hasEscaped;

    NavMeshAgent agent;
    BehaviourTree tree;
    [Space(8), SerializeField] Node.Status lastStatus;


    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        tree = new BehaviourTree("ThiefBT");

        PrioritySelector thief = new PrioritySelector("Thief");
        thief.AddChild(BuildEscapeSequence()); //100
        thief.AddChild(BuildStealSomething()); //50
        thief.AddChild(new Leaf("Patrol", new PatrolStrategy(transform, agent, waypoints), PatrolPriority));  // 10

        tree.AddChild(thief);

        tree.PrintTree();
    }

    Sequence BuildEscapeSequence()
    {
        Selector shouldEscape = new Selector("ShouldEscape");
        shouldEscape.AddChild(new Leaf("HasLoot?", new Condition(() => hasLoot)));
        shouldEscape.AddChild(new Leaf("AlarmActive?", new Condition(() => alarm != null && alarm.IsActive)));

        Sequence escape = new Sequence("Escape", EscapePriority);
        escape.AddChild(shouldEscape);
        escape.AddChild(new Leaf("MoveToVan", new MoveToTarget(transform, agent, van.transform, 3f)));  // continua
        escape.AddChild(new Leaf("EnterVan", new ActionStrategy(OnEscaped)));                          // instantánea
        return escape;
    }

    Selector BuildStealSomething()
    {
        Selector stealSomething = new Selector("StealSomething", StealPriority);
        stealSomething.AddChild(BuildStealSequence("Gem", gem));
        stealSomething.AddChild(BuildStealSequence("MonaLisa", monaLisa, 2f));
        return stealSomething;
    }

    Sequence BuildStealSequence(string itemName, GameObject item, float arriveDistance = 1f)
    {
        Leaf isPresent = new Leaf($"Is{itemName}Present?", new Condition(() => item.activeInHierarchy));
        Leaf moveTo = new Leaf($"MoveTo{itemName}", new MoveToTarget(transform, agent, item.transform, arriveDistance));
        Leaf steal = new Leaf($"Steal{itemName}", new Steal(item, OnItemStolen));

        Sequence sequence = new Sequence($"Steal{itemName}");
        sequence.AddChild(isPresent);
        sequence.AddChild(moveTo);
        sequence.AddChild(steal);
        return sequence;
    }

    // Update is called once per frame
    void Update()
    {
        Node.Status status = tree.Process();

        if (status != lastStatus)
        {
            lastStatus = status;
        }
    }

    void OnItemStolen(GameObject item)
    {
        hasLoot = true;
        Debug.Log($"Ha robado: {item.name}");
    }

    void OnEscaped()
    {
        hasEscaped = true;
        agent.ResetPath();
        Debug.Log("[Thief] Ha escapado en la furgoneta");
        gameObject.SetActive(false);
    }
}
