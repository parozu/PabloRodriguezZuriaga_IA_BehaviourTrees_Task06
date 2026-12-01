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

    [Header("Guardia (bonus)")]
    [SerializeField] Transform guard;
    [SerializeField] float guardNearRadius = 3f;

    [Header("Estado")]
    [SerializeField] bool hasLoot;
    [SerializeField] bool hasEscaped;

    NavMeshAgent agent;
    BehaviourTree tree;
    [Space(8), SerializeField] Node.Status lastStatus;

    [Header("Debug")]
    [SerializeField] bool showDebugPanel = true;
    string tickTrace;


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
        shouldEscape.AddChild(new Leaf("GuardNear?", new Condition(IsGuardNear)));

        Sequence escape = new Sequence("Escape", EscapePriority);
        escape.AddChild(shouldEscape);
        escape.AddChild(new Leaf("MoveToVan", new MoveToTarget(transform, agent, van.transform, 3f)));  // continua
        escape.AddChild(new Leaf("EnterVan", new ActionStrategy(OnEscaped)));                          // instantánea
        return escape;
    }

    // Percepción del ladrón: ¿hay un guardia a menos de guardNearRadius metros?
    bool IsGuardNear()
    {
        if (guard == null || !guard.gameObject.activeInHierarchy) return false;

        Vector3 toGuard = guard.position - transform.position;
        toGuard.y = 0f;
        return toGuard.magnitude <= guardNearRadius;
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
        lastStatus = tree.Process();
        tickTrace  = tree.GetTickTrace();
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

    // Panel de debug: estado de la raíz y hojas evaluadas en el último tick.
    void OnGUI()
    {
        if (!showDebugPanel || tree == null) return;

        GUIStyle rich = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 14 };

        GUILayout.BeginArea(new Rect(10f, 10f, 320f, 300f), GUI.skin.box);
        GUILayout.Label("<b>LADRÓN · Behaviour Tree</b>", rich);
        GUILayout.Label($"Raíz: {Colorize(lastStatus.ToString())}", rich);
        GUILayout.Label($"Botín: {(hasLoot ? "SÍ" : "NO")}", rich);
        GUILayout.Space(6f);
        GUILayout.Label("<b>Hojas evaluadas este tick:</b>", rich);
        GUILayout.Label(Colorize(tickTrace), rich);
        GUILayout.EndArea();
    }

    static string Colorize(string text) => string.IsNullOrEmpty(text) ? "" : text.Replace("Success", "<color=#66ff66>SUCCESS</color>").Replace("Failure", "<color=#ff6666>FAILURE</color>").Replace("Running", "<color=#ffff66>RUNNING</color>");

    // Radio de GuardNear?: azul = guardia lejos, rojo = guardia dentro del radio.
    void OnDrawGizmos()
    {
        if (guard == null) return;
        Gizmos.color = IsGuardNear() ? Color.red : new Color(0f, 0.8f, 1f);
        Gizmos.DrawWireSphere(transform.position, guardNearRadius);
    }
}
