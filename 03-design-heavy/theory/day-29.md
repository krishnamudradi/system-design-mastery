# Day 29 — Kubernetes & Container Orchestration

## Key Concepts

### Why Kubernetes?
- **Service discovery**: DNS-based (`service.namespace.svc.cluster.local`)
- **Load balancing**: kube-proxy + Service objects
- **Self-healing**: Restarts failed containers, reschedules on node failure
- **Auto-scaling**: HPA (Horizontal Pod Autoscaler), VPA, KEDA
- **Rolling deployments**: Zero-downtime updates

### Core Objects

| Object | Purpose |
|--------|---------|
| **Pod** | Smallest unit; 1+ containers sharing network/storage |
| **Deployment** | Manages ReplicaSets; rolling updates; rollback |
| **Service** | Stable virtual IP for a set of pods (ClusterIP, NodePort, LoadBalancer) |
| **ConfigMap** | Non-sensitive config injected into pods |
| **Secret** | Sensitive config (base64 encoded, use with Vault) |
| **Ingress** | HTTP routing rules from external to Services |
| **StatefulSet** | Ordered, stable-identity pods (databases) |
| **DaemonSet** | One pod per node (log agents, monitoring) |
| **Job / CronJob** | Run-to-completion tasks |
| **PersistentVolume** | Storage attached to pods |
| **HPA** | Scale pods based on CPU/custom metrics |
| **Namespace** | Virtual cluster isolation |

### Pod Scheduling

```
New pod → Scheduler:
  1. Filtering: Which nodes satisfy pod requirements?
     - Resources (CPU/memory requests)
     - Node selectors, affinity rules
     - Taints/tolerations
  2. Scoring: Which remaining node is best?
     - Least requested resources
     - Pod affinity preferences
  → Assign to highest-scoring node
```

**Resource requests vs limits:**
```yaml
resources:
  requests:           # Scheduler uses for placement
    cpu: "250m"       # 0.25 CPU cores
    memory: "256Mi"
  limits:             # Container throttled (CPU) or OOMKilled (memory)
    cpu: "1000m"
    memory: "512Mi"
```

### Service Types

| Type | Description |
|------|-------------|
| **ClusterIP** | Internal-only virtual IP |
| **NodePort** | Expose on each node's port (30000–32767) |
| **LoadBalancer** | Cloud LB (AWS ALB/NLB, GKE LB) |
| **ExternalName** | DNS alias to external service |

### Health Checks

```yaml
livenessProbe:     # Restart if fails
  httpGet: { path: /health, port: 8080 }
  initialDelaySeconds: 30
  periodSeconds: 10

readinessProbe:    # Remove from Service endpoints if fails
  httpGet: { path: /ready, port: 8080 }
  periodSeconds: 5
```

### Horizontal Pod Autoscaler
```yaml
# Scale between 2-10 pods based on CPU
spec:
  minReplicas: 2
  maxReplicas: 10
  metrics:
  - type: Resource
    resource:
      name: cpu
      target:
        type: Utilization
        averageUtilization: 70
```

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| K8s vs ECS | More features, portable | More complex |
| StatefulSet vs Deployment | Ordered, stable identity | Complex, slower rollout |
| HPA vs KEDA | CPU built-in / event-driven | HPA limited to metrics |

## FAANG Interview Tips

- Mention liveness vs readiness probes: liveness = restart, readiness = remove from LB
- Resource requests are critical for cluster bin-packing — without them, scheduler is blind
- Namespace isolation ≠ security isolation (use NetworkPolicy for that)
- Mention etcd as K8s backing store — it stores all cluster state

## Practice Questions

1. Explain the difference between a Deployment and a StatefulSet. When would you use each?
2. How does K8s handle a pod failure? Walk through the recovery process.
3. What is the difference between liveness and readiness probes?
4. How does Horizontal Pod Autoscaling work? What metrics can trigger scaling?
5. Design the K8s deployment for a stateless API service with traffic spikes.
