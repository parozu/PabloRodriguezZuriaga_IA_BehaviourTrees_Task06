using System.Collections.Generic;
using PathFinding.BehaviourTrees;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class GuardScript : MonoBehaviour
{
    // Prioridades de las ramas de la raíz (mayor = más importante).
    const int DetectPriority = 50;
    const int PatrolPriority = 10;

    [Header("Escena")]
    [SerializeField] List<Transform> waypoints = new();
    [SerializeField] Transform thief;
    [SerializeField] Alarm alarm;

    [Header("Visión")]
    [SerializeField] float viewDistance = 8f;
    [SerializeField, Range(10f, 180f)] float viewAngle = 90f;   // apertura total del cono
    [SerializeField] float eyeHeight = 1.6f;                    // altura de los ojos del guardia
    [SerializeField] float thiefTargetHeight = 1f;              // a qué altura del ladrón mira

    NavMeshAgent agent;
    BehaviourTree tree;
    [Space(8), SerializeField] Node.Status lastStatus;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    void Start()
    {
        tree = new BehaviourTree("GuardBT");

        PrioritySelector guard = new PrioritySelector("Guard");
        guard.AddChild(BuildDetectSequence());                                                              // 50
        guard.AddChild(new Leaf("Patrol", new PatrolStrategy(transform, agent, waypoints), PatrolPriority)); // 10

        tree.AddChild(guard);

        tree.PrintTree();
    }

    // Detect: CanSeeThief? → AlarmOff? → RaiseAlarm
    Sequence BuildDetectSequence()
    {
        // Decorador: invierte AlarmActive? → solo da la alarma si todavía no está sonando.
        Inverter alarmOff = new Inverter("AlarmOff?");
        alarmOff.AddChild(new Leaf("AlarmActive?", new Condition(() => alarm != null && alarm.IsActive)));

        Sequence detect = new Sequence("Detect", DetectPriority);
        detect.AddChild(new Leaf("CanSeeThief?", new Condition(CanSeeThief)));
        detect.AddChild(alarmOff);
        detect.AddChild(new Leaf("RaiseAlarm", new ActionStrategy(RaiseAlarm)));   // instantánea
        return detect;
    }

    void Update()
    {
        lastStatus = tree.Process();
    }

    // Visión: distancia + cono + línea de visión sin obstáculos.
    bool CanSeeThief()
    {
        if (thief == null || !thief.gameObject.activeInHierarchy) return false;

        Vector3 eye    = transform.position + Vector3.up * eyeHeight;
        Vector3 target = thief.position     + Vector3.up * thiefTargetHeight;
        Vector3 toThief = target - eye;

        // 1. Distancia
        if (toThief.magnitude > viewDistance) return false;

        // 2. Cono de visión (en horizontal)
        Vector3 flat = toThief;
        flat.y = 0f;
        if (Vector3.Angle(transform.forward, flat) > viewAngle * 0.5f) return false;

        // 3. Línea de visión: cualquier collider en medio que no sea el guardia ni el ladrón la tapa.
        RaycastHit[] hits = Physics.RaycastAll(eye, toThief.normalized, toThief.magnitude,
                                               Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            if (!hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(thief))
                return false;
        }

        return true;
    }

    void RaiseAlarm()
    {
        Debug.Log("[Guard] ¡He visto al ladrón! Activo la alarma");
        if (alarm != null) alarm.Activate();
    }

    // Cono de visión: amarillo = no ve al ladrón, rojo = lo ve (y línea hasta él).
    void OnDrawGizmos()
    {
        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        bool sees = Application.isPlaying && CanSeeThief();
        Gizmos.color = sees ? Color.red : Color.yellow;

        // Bordes y arco del cono
        const int segments = 16;
        float half = viewAngle * 0.5f;
        Vector3 prev = eye + Quaternion.Euler(0f, -half, 0f) * transform.forward * viewDistance;
        Gizmos.DrawLine(eye, prev);
        for (int i = 1; i <= segments; i++)
        {
            float angle = -half + viewAngle * i / segments;
            Vector3 next = eye + Quaternion.Euler(0f, angle, 0f) * transform.forward * viewDistance;
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
        Gizmos.DrawLine(eye, prev);

        if (sees) Gizmos.DrawLine(eye, thief.position + Vector3.up * thiefTargetHeight);
    }
}