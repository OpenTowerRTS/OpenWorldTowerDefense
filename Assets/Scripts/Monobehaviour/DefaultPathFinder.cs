using Game.Navigation;
using UnityEngine;
using UnityEngine.AI;

public class DefaultPathFinder : MonoBehaviour, IPathFinder
{
    [SerializeField]
    private GameObject agentPrefab;

    private readonly int agentCount = 4;

    private readonly PathQueryPool pool = new();

    private void Start()
    {
        for (int i = 0; i < agentCount; i++)
        {
            GameObject agentObject = Instantiate(agentPrefab, Vector3.zero, Quaternion.identity, transform);
            pool.AddAgent(new NavMeshSearchAgent(agentObject.GetComponent<NavMeshAgent>()));
        }
    }

    public void Update() => pool.Update();

    // Spec: SPEC-unit-movement R-8
    // Every finished search gets an answer; anything but a complete, non-empty path is unreachable (null).
    public static Vector3[] ToPathResult(NavMeshPathStatus status, Vector3[] corners) =>
        status == NavMeshPathStatus.PathComplete && corners is { Length: > 0 } ? (Vector3[])corners.Clone() : null;

    public void submitPathQuery(PathQuery request) => pool.submitPathQuery(request);

    // TODO: how to invalidate a Path when it is staled? For example, the World map change with new obstacle
    // And the the worker is following a Path that doesn't work any more.
    // => Need a MapSystem that keep track of these change and annouce an invalidate event
    public PathRequestStatus TryGetPathResult(RequestId requestId, out Vector3[] pathResult) =>
        pool.TryGetPathResult(requestId, out pathResult);

    public void cancelPathQuery(RequestId requestId) => pool.cancelPathQuery(requestId);

    private sealed class NavMeshSearchAgent : IPathSearchAgent
    {
        private readonly NavMeshAgent agent;
        private bool searchAccepted;

        public NavMeshSearchAgent(NavMeshAgent agent) => this.agent = agent;

        public bool IsSearching => agent.pathPending;

        // Spec: SPEC-unit-movement R-7 R-8
        // After refusing a destination, the agent still reports a complete path: the point it stands on.
        public Vector3[] Result => searchAccepted ? ToPathResult(agent.pathStatus, agent.path.corners) : null;

        public void StartSearch(Vector3 start, Vector3 end)
        {
            agent.Warp(new Vector3(start.x, start.y, 0));
            searchAccepted = agent.SetDestination(new Vector3(end.x, end.y, 0));
        }

        public void StopSearch() => agent.ResetPath();
    }
}
