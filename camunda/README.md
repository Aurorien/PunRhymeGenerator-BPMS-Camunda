# PunRhyme on Camunda 8 (C#)

Pun-rhyme generation orchestrated by Camunda 8.10, using the official C# SDK (`Camunda.Orchestration.Sdk` 10.x).

| Project | Role |
|---|---|
| `PunRhyme.Core` | Domain and logic. **No Camunda dependency.** |
| `PunRhyme.Workers` | Deploys `processes/*.bpmn` at startup, one thin handler per job type |
| `PunRhyme.Api` | `POST /rhymes` runs the `generate-rhyme` process and returns the judged rhyme |
| `PunRhyme.Tests` | Tests of Core, no Camunda needed |

A handler does only three things: read variables, call Core, and return the result.

## Run (local cluster on http://localhost:8080)

```bash
c8ctl cluster start                              # if not already running
export GOOGLE_API_KEY=...                         # same key as the Next.js app (.env.local)
dotnet run --project PunRhyme.Workers            # deploys BPMN, starts workers
dotnet run --project PunRhyme.Api --launch-profile http

curl -X POST http://localhost:5137/rhymes \
  -H 'Content-Type: application/json' \
  -d '{"item":"pepparkaka","language":"sv"}'
```

Follow the instance in Operate at http://localhost:8080/operate.

`POST /rhymes` waits for the process to finish (at most 90 s) and answers:

| Status | Body | When |
|---|---|---|
| 200 | `{rhyme, pun, score, reason, processInstanceKey}` | Ended at *Rhyme judged* |
| 422 | `{outcome: "noRhymePassed" \| "noApprovedPun", processInstanceKey}` | Ended without an approved rhyme |
| 504 | `{outcome: "timeout"}` | Still running, or stuck on an incident: check Operate |
| 503 | `{outcome: "camundaUnavailable"}` | The cluster can't be reached |

The API has HTTP retries turned off (`HttpRetry:MaxAttempts` = 1 in `appsettings.json`): starting a process is not idempotent, so a retried request would start a second run.

## Generate from the website

The Next.js app uses this process instead of calling Gemini directly when it runs with `RHYME_BACKEND=camunda`. Start the cluster, workers and API as above, then from the repo root:

```bash
RHYME_BACKEND=camunda npm run dev
```

Open http://localhost:3000 and generate as usual. Every click is a process instance in Operate. Set `CAMUNDA_RHYME_API_URL` if the API isn't on http://localhost:5137. Without `RHYME_BACKEND`, the app calls Gemini directly.

## Watch a request live

Live instances show in **Operate**, not in Camunda Modeler, which is for editing the process. A request takes about 10–20 s and Operate refreshes every few seconds, so you see a few snapshots of it, not an animation.

1. In Operate (http://localhost:8080/operate, local login `demo` / `demo`), open **Processes → Generate pun rhyme** and leave the default **Running** filter on, before you click anything.
2. Click **Generate** on the website.
3. When the instance appears in the list, open it. You'll see the active steps marked as it moves, for example the 8 parallel rhyme runs, then `judge`, then the end event.

To look at a request afterwards, turn on the **Finished** filter. The `npm run dev` terminal logs each request's instance key (`generate-rhyme <key>: 200`), which you can search for in Operate.

## The process: `generate-rhyme`

```
Rhyme requested → Count attempt → Generate puns → ┌ Write and check a rhyme per pun ┐ → Any rhyme passed? ─ yes → Judge rhymes → Rhyme judged
       ▲                                          │  (parallel, one per pun)        │        │                     │
       └──────────── no, try again (max 2 times) ─┴─────────────────────────────────┘────────┘                     └ NO_APPROVED_PUN → No approved pun
                                                                                             └ no, give up → No rhyme passed
```

| Element | Does | Reads | Writes |
|---|---|---|---|
| `Count attempt` (script, FEEL) | Counts the loops | `attempt` | `attempt` |
| `generate-puns` | Gemini: 8 pun ideas | `item`, `language` | `puns` |
| `write-rhyme` (in multi-instance) | Gemini: two-line rhyme for one pun | `pun` (local) | `rhyme` (local) |
| `check-rhyme` (in multi-instance) | **Code only**: end words rhyme, balanced syllables, max 12 words, no item (or its stem), no banned words | `pun`, `rhyme` | `candidate` (local) → collected in `candidates` |
| `Any rhyme passed?` | `some c in candidates satisfies c.passed`. If not, try again while `attempt < 3`, otherwise give up | `candidates`, `attempt` | |
| `judge` | Gemini: picks the best of `candidates[passed = true]`, score 1–10 | `rhymes` (mapped), `minScore` (optional) | `verdict` `{pun, rhyme, score, reason}` |

**Two kinds of failure**

- **Technical** (Gemini down, invalid key): the job fails with 3 retries, 10 s apart ([CamundaWorkerHost.cs](PunRhyme.Workers/CamundaWorkerHost.cs)). After that, Camunda raises an **incident** in Operate. Fix the cause, then click *Retry* on the incident.
  Try it: `GOOGLE_API_KEY=wrong dotnet run --project PunRhyme.Workers`, then start an instance.
- **Business** (best rhyme scores below 6): `judge` throws the BPMN error `NO_APPROVED_PUN`. The boundary event catches it, and the process ends at *No approved pun* with `verdict` kept. No incident.
  Try it: `c8ctl create pi --id=generate-rhyme --variables='{"item":"scarf","language":"en","minScore":11}'`
