# Day 30 — Serverless & Function as a Service (FaaS)

## Key Concepts

### What is Serverless?
No server management — provider handles infrastructure. You pay per invocation, not uptime.

**Flavors:**
- **FaaS**: AWS Lambda, Azure Functions, GCP Cloud Functions
- **Managed containers**: AWS Fargate, Google Cloud Run
- **Backend as a service (BaaS)**: Firebase, Supabase

### AWS Lambda

**Execution model:**
```
Event → Lambda → Execution environment (cold start or warm)
  Cold start: download code + initialize runtime + run handler (~100ms–3s)
  Warm start: reuse existing environment (~ms)
```

**Limits:**
- Max execution: 15 minutes
- Max memory: 10 GB
- Max deployment package: 250 MB unzipped
- Concurrency: 1,000 default (soft limit)

**Triggers:**
- API Gateway → Lambda (HTTP)
- SQS → Lambda (queue processing)
- S3 → Lambda (file upload event)
- DynamoDB Streams → Lambda (CDC)
- EventBridge → Lambda (scheduled, rules)

### Cold Start Problem
```
Cold start latency:
  JVM (Java): 1–5s
  .NET: 0.5–2s
  Node.js: 100–500ms
  Python: 100–500ms

Mitigations:
  - Provisioned concurrency (keep N warm) — costs money
  - Smaller package size
  - Prefer Node.js/Python for latency-sensitive
  - Use SnapStart (Lambda Java feature)
```

### When to Use Serverless

**Good fit:**
- Unpredictable / spiky traffic
- Event-driven processing (file upload, webhook)
- Glue code (copy data between services)
- Batch jobs (not real-time)
- Rapid prototyping

**Poor fit:**
- Long-running processes (> 15 min)
- Steady, high-throughput (always-on = cheaper on EC2)
- Low-latency real-time (cold start unacceptable)
- Stateful workloads

### Serverless Architecture Patterns

**Fan-out pattern:**
```
S3 upload → Lambda → SNS → N SQS queues → N Lambda workers
```

**Saga orchestration with Step Functions:**
```
Step 1: Lambda PlaceOrder
Step 2: Lambda ChargePayment (with retry)
Step 3: Lambda ReserveInventory
On error: Lambda RefundPayment (compensate)
```

## Trade-offs

| Aspect | Serverless | Always-on (EC2/ECS) |
|--------|-----------|---------------------|
| Cost (low traffic) | Cheap (pay per call) | Fixed cost |
| Cost (high traffic) | Expensive | Cheap per request |
| Latency | Cold start risk | Predictable |
| Scaling | Automatic (0 to N) | Manual/auto but bounded |
| State | Stateless | Can be stateful |
| Ops | Minimal | More |

## Real-World Examples

- **Coca-Cola**: Vending machine API on Lambda — saves vs always-on (machines not used 24/7)
- **iRobot**: Lambda for robot telemetry processing (spiky)
- **Airbnb**: Uses Lambda for image processing (S3 → Lambda → resize → S3)

## FAANG Interview Tips

- Serverless is NOT "no servers" — it's "no server management"
- Always mention cold start trade-off when proposing Lambda for latency-sensitive paths
- Step Functions for orchestration saga — visual workflow, built-in retry/catch
- Cost comparison: Lambda at 10M req/month at 512MB = ~$20. EC2 t3.small = ~$15/month always-on.

## Practice Questions

1. What is a Lambda cold start? How do you mitigate it?
2. When would you choose serverless over containerized microservices?
3. Design an image processing pipeline using serverless. Handle S3 upload → resize → store.
4. How does Lambda handle concurrency? What is the risk of Lambda thundering herd?
5. Compare AWS Lambda vs Google Cloud Run for a web API with 10K req/day.
