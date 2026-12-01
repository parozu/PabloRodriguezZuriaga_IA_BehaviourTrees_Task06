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

    NavMeshAgent agent;
    BehaviourTree tree;
    [SerializeField] Node.Status lastStatus;


    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        tree = new BehaviourTree("Thief");

        Leaf moveToMonaLisa = new Leaf("MoveToMonaLisa", new MoveToTarget(transform, agent, monaLisa.transform));
        tree.AddChild(moveToMonaLisa);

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

    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.name.Equals("GetMonaLisa"))
        {
            monaLisa.SetActive(false);
        }
    }
}
