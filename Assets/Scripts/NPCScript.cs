using System.Collections.Generic;
using PathFinding.BehaviourTrees;
using UnityEngine;
using UnityEngine.AI;


[RequireComponent(typeof(NavMeshAgent))]
public class NPCScript : MonoBehaviour

{
    [SerializeField] List<Transform> waypoints = new();
    [SerializeField] GameObject monaLisa;
    [SerializeField] GameObject gem;
    [SerializeField] GameObject van;

    [Header("Estado")]
    [SerializeField] bool hasLoot;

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
        tree = new BehaviourTree("Thief");

        //Secuencia: Robar la Gema
        Leaf isGemPresent = new Leaf("IsGemPresent?", new Condition(() => gem.activeInHierarchy));
        Leaf moveToGem = new Leaf("MoveToGem", new MoveToTarget(transform, agent, gem.transform));
        Leaf stealGem = new Leaf("StealGem", new Steal(gem, OnItemStolen));

        Sequence stealGemSequence = new Sequence("StealGem");
        stealGemSequence.AddChild(isGemPresent);
        stealGemSequence.AddChild(moveToGem);
        stealGemSequence.AddChild(stealGem);

        tree.AddChild(stealGemSequence);

        tree.PrintTree();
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
}
