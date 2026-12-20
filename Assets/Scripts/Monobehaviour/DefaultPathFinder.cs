using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

public class DefaultPathFinder : MonoBehaviour, IPathFinder
{
    [SerializeField]
    private GameObject agentPrefab;

    private readonly int agentCount = 4;

    private readonly Dictionary<RequestId, PathQuery> pendingPathQueries = new();
    private readonly Queue<PathQuery> pathQueryQueue = new();
    private readonly Queue<NavMeshAgent> availableAgents = new();
    private readonly Dictionary<RequestId, NavMeshAgent> workingAgents = new();
    private readonly Dictionary<RequestId, Vector3[]> pathResults = new();
    private void Start()
    {
        for (int i = 0; i < agentCount; i++)
        {
            GameObject agentObject = Instantiate(agentPrefab, Vector3.zero, Quaternion.identity, transform);
            NavMeshAgent agent = agentObject.GetComponent<NavMeshAgent>();
            availableAgents.Enqueue(agent);
        }
    }

    public void Update()
    {
        // Check if agents are done
        List<RequestId> completedRequests = new();
        foreach ((RequestId requestId, NavMeshAgent agent) in workingAgents)
        {
            if (agent.pathPending)
            {
                continue;
            }

            pathResults[requestId] = ToPathResult(agent.pathStatus, agent.path.corners);
            completedRequests.Add(requestId);
        }

        foreach (RequestId requestId in completedRequests)
        {
            // Request finished, make the agent available again
            availableAgents.Enqueue(workingAgents[requestId]);
            workingAgents.Remove(requestId);
            pendingPathQueries.Remove(requestId);
        }

        // Assign new path queries to available agents
        while (pathQueryQueue.Count > 0 && availableAgents.Count > 0)
        {
            PathQuery query = pathQueryQueue.Dequeue();
            // ignore already cancelled request
            if (!pendingPathQueries.TryGetValue(query.requestId, out _))
            {
                continue;
            }
            NavMeshAgent agent = availableAgents.Dequeue();
            agent.Warp(new Vector3(query.StartPosition.x, query.StartPosition.y, 0));
            agent.SetDestination(new Vector3(query.EndPosition.x, query.EndPosition.y, 0));
            workingAgents[query.requestId] = agent;
        }
    }

    // Spec: SPEC-unit-movement R-8
    // Every finished search gets an answer; anything but a complete, non-empty path is unreachable (null).
    public static Vector3[] ToPathResult(NavMeshPathStatus status, Vector3[] corners) =>
        status == NavMeshPathStatus.PathComplete && corners is { Length: > 0 } ? (Vector3[])corners.Clone() : null;

    public void submitPathQuery(PathQuery request)
    {
        pendingPathQueries[request.requestId] = request;
        pathQueryQueue.Enqueue(request);
    }

    // TODO: how to invalidate a Path when it is staled? For example, the World map change with new obstacle
    // And the the worker is following a Path that doesn't work any more.
    // => Need a MapSystem that keep track of these change and annouce an invalidate event
    public PathRequestStatus TryGetPathResult(RequestId requestId, out Vector3[] pathResult)
    {
        bool return_result = pathResults.TryGetValue(requestId, out pathResult);
        Debug.Log($"Path result: {(pathResult == null ? "NULL" : string.Join(", ", pathResult))}");
        Debug.Log($"Path result: return result {return_result}");
        if (return_result)
        {
            pathResults.Remove(requestId);
            if (pathResult != null)
            {
                return PathRequestStatus.Completed;
            }
            else
            {
                return PathRequestStatus.Unreachable;
            }
        }
        else
        {
            return PathRequestStatus.Pending;
        }

    }

    public void cancelPathQuery(RequestId requestId)
    {
        // Remove cancelRequest from pendingPathQueries
        pendingPathQueries.Remove(requestId);

        // Spec: SPEC-unit-movement R-4 R-13
        // Only a running search holds an agent; a queued or finished one has none to free.
        if (workingAgents.Remove(requestId, out NavMeshAgent agent))
        {
            agent.ResetPath();
            availableAgents.Enqueue(agent);
        }

        // Remove the result as well if any
        pathResults.Remove(requestId);
    }
}
