# Museum Heist: Behaviour Trees

Práctica de Behaviour Trees (Task06) de Inteligencia Artificial.
**Autor:** Pablo Rodríguez Zuriaga

Un ladrón entra en un museo, decide qué robar, reacciona a la alarma y a un guardia y huye en una furgoneta. Todas las decisiones las toma un Behaviour Tree; en `Update()` no hay ningún `if/else` que decida qué hace el ladrón.

- **Motor:** Unity 6 (URP), NavMesh para el movimiento.
- **Escena:** `Assets/BTree.unity`.
- **Base:** framework de clase [jjorgeProjects/BehaviourTrees](https://github.com/jjorgeProjects/BehaviourTrees), ampliado y corregido (ver [Cambios sobre el framework de clase](#cambios-sobre-el-framework-de-clase)).

## Cómo probarlo

1. Abre `Assets/BTree.unity` y pulsa Play.
2. Haz clic en la ventana Game para que lleguen las teclas.

| Tecla | Acción |
|---|---|
| `G` | Quitar / poner la gema |
| `M` | Quitar / poner la Mona Lisa |
| `A` | Activar / desactivar la alarma |
| `H` | Quitar / poner el guardia |
| `R` | Reiniciar la escena |

En pantalla hay dos paneles:

- **Arriba a la izquierda, el ladrón:** estado de la raíz, si lleva botín y las hojas que se han evaluado en el último tick con su resultado (SUCCESS en verde, FAILURE en rojo, RUNNING en amarillo).
- **Arriba a la derecha, los controles:** el estado de la gema, la Mona Lisa, la alarma y el guardia.

Al arrancar, la consola imprime el árbol del ladrón y el del guardia con sus prioridades. Con el botón **Gizmos** activado en la ventana Game se ven el cono de visión del guardia y el radio de cercanía del ladrón.

Para evaluar los escenarios base sin interferencias, desmarca **Guard Enabled On Start** en el objeto `TestControls`: cada `R` empezará sin guardia y `H` lo añade.

## El árbol

```
BehaviourTree: ThiefBT
└── PrioritySelector: Thief
      ├── [100] Sequence: Escape
      │     ├── Selector: ShouldEscape
      │     │     ├── HasLoot?
      │     │     ├── AlarmActive?
      │     │     └── GuardNear?        (bonus)
      │     ├── MoveToVan
      │     └── EnterVan
      ├── [50]  Selector: StealSomething
      │     ├── Sequence: StealGem
      │     │     ├── IsGemPresent?
      │     │     ├── MoveToGem
      │     │     └── StealGem
      │     └── Sequence: StealMonaLisa
      │           ├── IsMonaLisaPresent?
      │           ├── MoveToMonaLisa
      │           └── StealMonaLisa
      └── [10]  Patrol
```

### Nodos compuestos

| Nodo | Tipo | Qué hace |
|---|---|---|
| `Thief` | PrioritySelector | En cada tick prueba las ramas de mayor a menor prioridad y se queda con la primera que no falla. |
| `Escape` | Sequence (AND) | Huye solo si hay motivo, llega a la furgoneta y se sube. |
| `ShouldEscape` | Selector (OR) | Hay motivo para huir si se cumple cualquiera de sus condiciones. |
| `StealSomething` | Selector (OR) | Intenta robar la gema; si no puede, la Mona Lisa. El orden de los hijos marca la preferencia. |
| `StealGem` / `StealMonaLisa` | Sequence (AND) | El objeto está, el ladrón llega hasta él y lo roba. |

### Hojas

| Hoja | Strategy | Tipo | Devuelve |
|---|---|---|---|
| `HasLoot?` | `Condition` | Condición | SUCCESS si ya ha robado algo |
| `AlarmActive?` | `Condition` | Condición | SUCCESS si la alarma está activa |
| `GuardNear?` | `Condition` | Condición | SUCCESS si el guardia está a menos de `guardNearRadius` (3 m) |
| `Is<Objeto>Present?` | `Condition` | Condición | SUCCESS si el objeto sigue en el museo |
| `MoveTo<Objeto>` / `MoveToVan` | `MoveToTarget` | Acción **continua** | RUNNING mientras camina, SUCCESS al llegar, FAILURE si el objetivo desaparece |
| `Steal<Objeto>` | `Steal` | Acción **instantánea** | SUCCESS en el mismo tick (desactiva el objeto y marca `hasLoot`) |
| `EnterVan` | `ActionStrategy` | Acción **instantánea** | SUCCESS; el ladrón desaparece dentro de la furgoneta |
| `Patrol` | `PatrolStrategy` | Acción **continua** | RUNNING entre waypoints, SUCCESS al llegar a WP4 (y vuelve a empezar) |

Moverse lleva varios ticks y robar ocurre en uno. Esa diferencia se ve en el panel: `MoveToGem → RUNNING` dura todo el camino y `StealGem → SUCCESS` aparece una sola vez.

## Prioridades

| Prioridad | Rama | Cuándo gana |
|---|---|---|
| 100 | Escape | Lleva botín, suena la alarma o tiene un guardia cerca |
| 50 | StealSomething | Queda algo que robar |
| 10 | Patrol | No hay nada mejor que hacer |

Escape va arriba porque es la única rama que tiene que **interrumpir** a las demás: si suena la alarma a mitad de un robo, el ladrón lo abandona. Robar va por encima de patrullar porque patrullar es solo el comportamiento por defecto.

Las prioridades están definidas como constantes al principio de `NPCScript` (`EscapePriority`, `StealPriority`, `PatrolPriority`).

## Cómo se propagan SUCCESS, FAILURE y RUNNING

Las hojas devuelven un estado y cada nodo compuesto lo combina a su manera:

- **Sequence:** si un hijo devuelve SUCCESS, pasa al siguiente en el mismo tick. Si uno devuelve FAILURE, toda la secuencia falla. Si devuelve RUNNING, la secuencia devuelve RUNNING y en el siguiente tick continúa por ese hijo.
- **Selector:** si un hijo devuelve FAILURE, prueba el siguiente en el mismo tick. Con el primer SUCCESS para. Con RUNNING espera a ese hijo.
- **PrioritySelector:** igual que el Selector, pero **empieza desde la rama de mayor prioridad en cada tick**, aunque otra rama esté en RUNNING. Si cambia la rama que manda, resetea la que ha quedado interrumpida.
- **Raíz (`BehaviourTree`):** cuando su hijo termina con SUCCESS, se resetea y vuelve a evaluar todo en el siguiente tick.

### Ejemplo: la alarma salta mientras va a por la gema (escenario 3)

**Tick N**, de camino a la gema:

| Nodo | Resultado | Por qué |
|---|---|---|
| `HasLoot?` | FAILURE | Todavía no ha robado |
| `AlarmActive?` | FAILURE | La alarma está apagada |
| `ShouldEscape` | FAILURE | Han fallado sus dos hijos |
| `Escape` | FAILURE | Falla su primer hijo |
| `IsGemPresent?` | SUCCESS | La gema está |
| `MoveToGem` | RUNNING | Va de camino |
| `StealSomething` | RUNNING | Su hijo `StealGem` sigue en marcha |
| `Thief` | RUNNING | Manda la rama de robo (50) |

**Tick N+1**, se pulsa `A`:

| Nodo | Resultado | Por qué |
|---|---|---|
| `HasLoot?` | FAILURE | Sigue sin botín |
| `AlarmActive?` | SUCCESS | La alarma acaba de activarse |
| `ShouldEscape` | SUCCESS | Basta con un motivo |
| `MoveToVan` | RUNNING | Empieza a ir a la furgoneta |
| `Escape` | RUNNING | |
| `Thief` | RUNNING | Ahora manda Escape (100). `StealSomething` se resetea y no llega a evaluarse |

La gema sigue en su sitio y `hasLoot` sigue en `false`: el robo se ha cortado antes de terminar. A partir de aquí `Escape` continúa por `MoveToVan` aunque se apague la alarma, porque la secuencia ya ha pasado la condición.

## Árbol frente a strategies

El árbol decide **qué** hacer y las strategies saben **cómo** hacerlo:

- Los nodos (`Sequence`, `Selector`, `PrioritySelector`, `Leaf`) no saben nada de Unity, del museo ni del NavMesh. Solo combinan estados.
- Las strategies (`IStrategy`) son las únicas que tocan el mundo: mueven el `NavMeshAgent`, desactivan objetos o consultan condiciones.
- `Steal` no conoce a `NPCScript`: recibe un callback (`Action<GameObject>`) y lo llama al robar. Por eso la misma clase sirve para cualquier objeto.
- `NPCScript` solo construye el árbol y llama a `tree.Process()` en cada `Update()`.

Las secuencias de robo se construyen con `BuildStealSequence(nombre, objeto, distancia)`, así que añadir otro objeto robable es una línea más en `BuildStealSomething()`.

## Archivos

| Archivo | Contenido |
|---|---|
| `Assets/Scripts/Node.cs` | Framework del árbol: `Node`, `Sequence`, `Selector`, `PrioritySelector`, `Leaf`, `Inverter`, `UntilFail`, `BehaviourTree` (con `PrintTree` y la traza por tick) |
| `Assets/Scripts/Strategies.cs` | `IStrategy`, `Condition`, `ActionStrategy`, `MoveToTarget`, `PatrolStrategy`, `Steal` |
| `Assets/Scripts/NPCScript.cs` | El ladrón: construye el árbol, guarda su estado (`hasLoot`, `hasEscaped`) y dibuja el panel de debug |
| `Assets/Scripts/GuardScript.cs` | El guardia (bonus): su propio Behaviour Tree, la visión y el gizmo del cono |
| `Assets/Scripts/Alarm.cs` | Estado de la alarma, tecla `A` y luz roja parpadeante |
| `Assets/Scripts/TestControl.cs` | Teclas `G`, `M`, `H` y `R` y panel de controles |

`Alarm` y `TestControl` solo cambian el estado del mundo. No toman ninguna decisión por el ladrón.

## Cambios sobre el framework de clase

| Cambio | Motivo |
|---|---|
| La raíz se resetea al terminar | Antes, cuando su hijo devolvía SUCCESS, devolvía SUCCESS para siempre y el árbol dejaba de evaluarse |
| `Sequence` y `Selector` pasan al siguiente hijo en el mismo tick | Antes perdían un tick entre hijos. Con el `PrioritySelector` evaluando Escape en cada tick, la rama de robo solo se procesaba uno de cada dos ticks |
| `Sequence` acepta prioridad en el constructor | Sin esto, la rama Escape no podía llevar prioridad 100 |
| `PrioritySelector` resetea la rama interrumpida | Si no, la rama cortada se quedaba a medias y retomaba con un estado viejo |
| `MoveToTarget` reescrita | Devuelve FAILURE si el objetivo desaparece, considera "llegado" si el agente no puede acercarse más, no recalcula la ruta en cada frame y no usa `LookAt` |
| `PatrolStrategy.Reset()` completo | No reiniciaba `isMovingToPoint`, y al reanudar la patrulla no pedía la ruta al primer waypoint |
| Los `Reset()` de las strategies no tocan el `NavMeshAgent` | Al resetear una rama interrumpida se cancelaría la ruta que la rama nueva acaba de pedir |
| Nueva strategy `Steal` | El robo pasa a ser una acción del árbol; antes lo hacía un `OnTriggerEnter` |
| Traza de hojas por tick (`LastStatus`, `LastTickFrame`, `GetTickTrace`) | Para ver en pantalla cómo se propagan los estados |

## Escenarios de evaluación

| # | Cómo reproducirlo | Resultado |
|---|---|---|
| 1 | `R` | Roba la gema y huye en la furgoneta |
| 2 | `R` y en seguida `G` | Roba la Mona Lisa y huye |
| 3 | `R`, esperar a que vaya de camino y pulsar `A` | Abandona el robo y huye sin botín |
| 4 | `R` y en seguida `G` y `M` | Patrulla WP1 → WP4 en bucle |

Extra: en el escenario 4, si pulsas `G` mientras patrulla, deja la patrulla y va a por la gema (50 gana a 10).

## Bonus: el guardia

El guardia amplía el árbol del ladrón y además tiene su propio Behaviour Tree, construido con el mismo framework.

### Árbol del guardia

```
BehaviourTree: GuardBT
└── PrioritySelector: Guard
      ├── [50] Sequence: Detect
      │     ├── CanSeeThief?
      │     ├── Inverter: AlarmOff?
      │     │     └── AlarmActive?
      │     └── RaiseAlarm
      └── [10] Patrol            (GWP1 → GWP4 en bucle)
```

| Nodo | Tipo | Qué hace |
|---|---|---|
| `CanSeeThief?` | Condición | SUCCESS si el ladrón está a menos de `viewDistance` (8 m), dentro de un cono de `viewAngle` (90°) y sin ningún collider en medio |
| `AlarmOff?` | Decorador `Inverter` | Invierte `AlarmActive?`: la secuencia solo sigue si la alarma está apagada. Sin él, `RaiseAlarm` se ejecutaría en cada frame mientras viera al ladrón |
| `RaiseAlarm` | Acción instantánea (`ActionStrategy`) | Activa la alarma |
| `Patrol` | Acción continua (`PatrolStrategy`) | La misma strategy que usa el ladrón, con otra ruta |

La línea de visión se comprueba con `Physics.RaycastAll` ignorando triggers y las piezas del propio guardia y del ladrón, porque los dos están hechos de varias primitivas con su collider.

### Cómo reacciona el ladrón

El ladrón tiene dos formas de enterarse de que hay un guardia:

| Percepción | De quién es | Resultado |
|---|---|---|
| El guardia **ve** al ladrón (`CanSeeThief?`) | Del guardia | Suena la alarma y el ladrón huye por `AlarmActive?` |
| El ladrón **nota** al guardia cerca (`GuardNear?`) | Del ladrón | Huye directamente, sin alarma |

El radio de `GuardNear?` (3 m) es menor que la vista del guardia (8 m). Si el guardia mira hacia el ladrón, le ve antes y da la alarma; `GuardNear?` cubre el caso en que el guardia está de espaldas.

Ninguno de los dos cambia la estructura del árbol del ladrón: `GuardNear?` es una hoja más dentro de `ShouldEscape`, y la alarma ya estaba conectada.

### Gizmos

- **Cono amarillo** delante del guardia: su campo de visión. Se pone **rojo**, con una línea hasta el ladrón, cuando le ve.
- **Círculo azul** alrededor del ladrón: el radio de `GuardNear?`. Se pone **rojo** cuando el guardia está dentro.

### Cómo probarlo

| # | Cómo reproducirlo | Resultado |
|---|---|---|
| B1 | Con el guardia activo, dejar que se cruce de frente con el ladrón | El cono se pone rojo, suena la alarma y el ladrón deja lo que estuviera haciendo para huir |
| B2 | Que el ladrón pase a menos de 3 m del guardia mientras este está de espaldas | El círculo se pone rojo y el ladrón huye **sin alarma** (`GuardNear? → SUCCESS` en el panel) |
| B3 | Con la alarma ya activa, que el guardia vea al ladrón | No vuelve a dar la alarma (el log `[Guard] ¡He visto al ladrón!` sale una sola vez) y sigue patrullando |
| B4 | Pulsar `H` | El guardia desaparece y los escenarios 1 a 4 funcionan como sin bonus |