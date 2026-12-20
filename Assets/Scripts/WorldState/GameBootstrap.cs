using System.Collections.Generic;
using Game.PlayerControl;
using UnityEngine;
using UnityEngine.Serialization;

public class GameBootstrap : MonoBehaviour
{
    public static World World { get; private set; }

    // Temporary leave this BuildingService variable in GameBootstrap for testing. In the future, we want a GameManager that handle GameBootStrap and other game management tasks.
    // FormerlySerializedAs maps the old field names still stored in Sandbox.unity; drop it once every scene is re-saved.
    [SerializeField, FormerlySerializedAs("buildingSystemManager")]
    private BuildingService buildingService;
    public static BuildingService BuildingService { get; private set; }

    // Similarly, Temporary leave this NavMeshService variable in GameBootstrap for testing.
    [SerializeField, FormerlySerializedAs("navigationSystemManager")]
    private NavMeshService navMeshService;
    public static NavMeshService NavMeshService { get; private set; }

    // Temporary leave this definitionDatabase variable in GameBootstrap for testing. In the future, we want a GameManager that handle GameBootStrap and other game management tasks.
    // In fact, The World should live in GameManager, not in GameBootstrap. GameBootstrap should only be responsible for initializing the World and other systems, and then pass the World to GameManager.
    [SerializeField]
    private DefinitionDatabase definitionDatabase;
    public static DefinitionDatabase DefinitionDatabase { get; private set; }

    [SerializeField]
    private PlayerInputHandler playerInputHandler;
    public static PlayerInputHandler PlayerInputHandler { get; set; }
    public static PlayerSelection PlayerSelection { get; private set; }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private static GameBootstrap _staticGameBootstrap;
    public void Awake()
    {
        if (_staticGameBootstrap != null && _staticGameBootstrap != this)
        {
            Destroy(gameObject);
            return;
        }
        _staticGameBootstrap = this;

        World = new World();
        World.Initialize();
        PlayerSelection = new PlayerSelection();
        if (definitionDatabase != null)
        {
            DefinitionDatabase = definitionDatabase;
            DefinitionDatabase.Initialize();
        }

        if (buildingService != null)
        {
            BuildingService = buildingService;
        }

        if (navMeshService != null)
        {
            NavMeshService = navMeshService;
        }

        if (playerInputHandler != null)
        {
            PlayerInputHandler = playerInputHandler;
        }
    }
    // Initialize the World and Central Manager here

    public void Start()
    {
        // Temporary: Add SelectSystem to the world for testing. In the future, systems should be added and initialized by a Central Manager.
        SelectSystem selectSystem = new(PlayerSelection);
        HighlightSystem highlightSystem = new();
        MovementCommandProcessingSystem movementCommandProcessingSystem = new(NavMeshService.getPathFinder());
        MovementResolutionSystem movementResolutionSystem = new();
        PathFindingSystem pathFindingSystem = new(NavMeshService.getPathFinder());
        PathFollowingSystem pathFollowingSystem = new();
        PhysicSyncSystem physicSyncSystem = new(NavMeshService.MarkNavMeshDirty);
        GridSnapSystem gridSnapSystem = new();
        GridMapSystem gridMapSystem = new();
        BuildingSystem buildingSystem = new(BuildingService, PlayerInputHandler, DefinitionDatabase);

        selectSystem.Initialize(World);
        highlightSystem.Initialize(World);
        movementCommandProcessingSystem.Initialize(World);
        movementResolutionSystem.Initialize(World);
        pathFindingSystem.Initialize(World);
        pathFollowingSystem.Initialize(World);
        physicSyncSystem.Initialize(World);
        gridSnapSystem.Initialize(World);
        gridMapSystem.Initialize(World);
        buildingSystem.Initialize(World);

        World.Phases[World.EWorldPhase.Command].AddSystem(selectSystem);
        World.Phases[World.EWorldPhase.Command].AddSystem(buildingSystem);
        World.Phases[World.EWorldPhase.Presentation].AddSystem(gridSnapSystem);
        World.Phases[World.EWorldPhase.Presentation].AddSystem(highlightSystem);
        World.Phases[World.EWorldPhase.Command].AddSystem(movementCommandProcessingSystem);
        // Spec: SPEC-world-loop R-4
        World.Phases[World.EWorldPhase.Command].AddSystem(gridMapSystem);
        // Spec: SPEC-unit-movement R-11
        // A path read this frame is checked for arrival before path following can set a velocity, so a
        // unit already at its destination never moves.
        World.Phases[World.EWorldPhase.EventProcessing].AddSystem(pathFindingSystem);
        World.Phases[World.EWorldPhase.EventProcessing].AddSystem(movementResolutionSystem);
        World.Phases[World.EWorldPhase.EventProcessing].AddSystem(pathFollowingSystem);
        World.Phases[World.EWorldPhase.Simulation].AddSystem(physicSyncSystem);

        // Health System
        HealthUISystem healthUISystem = new();
        healthUISystem.Initialize(World);
        World.Phases[World.EWorldPhase.Presentation].AddSystem(healthUISystem);

        // Camera System
        CameraSystem cameraSystem = new();
        cameraSystem.Initialize(World);
        World.Phases[World.EWorldPhase.Presentation].AddSystem(cameraSystem);
    }

    // Update is called once per frame
    public void Update() => World.Update(Time.deltaTime);
    public void FixedUpdate() => World.FixedUpdate(Time.fixedDeltaTime);
}
