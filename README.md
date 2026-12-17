# Pun rhyme generator
 AI (Gemini as base) gives you holiday pun rhymes for any item

Available languages so far: Swedish and English

The website can make a rhyme in two ways:

- **Directly:** one Gemini call writes the rhyme. This is the default.
- **Through Camunda 8:** a BPMN process generates 8 puns, writes and checks a rhyme for each in parallel, and has Gemini judge the best one. Every request becomes a process instance you can follow in Operate.

| Folder | What it is |
|---|---|
| `src/` | The Next.js website |
| [`camunda/`](camunda/README.md) | The Camunda version: C# workers and API, and the `generate-rhyme` BPMN process |
| [`rocket-launch/`](rocket-launch/README.md) | A Camunda hello-world example, not used by the app |

## Run the website

Put your Gemini key in `.env.local` as `GOOGLE_API_KEY=...`, then:

```bash
npm install
npm run dev
```

Open http://localhost:3000.

## Generate through Camunda

You need [`c8ctl`](https://www.npmjs.com/package/@camunda8/cli), .NET 9 and Java 21. Run each command in its own terminal, from the repo root:

```bash
c8ctl cluster start                                   # local Camunda on http://localhost:8080
export $(grep GOOGLE_API_KEY .env.local) && dotnet run --project camunda/PunRhyme.Workers
dotnet run --project camunda/PunRhyme.Api --launch-profile http
RHYME_BACKEND=camunda npm run dev
```

Open http://localhost:3000 and generate as usual. Set `CAMUNDA_RHYME_API_URL` if the API isn't on http://localhost:5137. Without `RHYME_BACKEND`, the website calls Gemini directly.

How the process works, the API's responses and how failures are handled: see [camunda/README.md](camunda/README.md).

## Watch a request live

Live instances show in **Operate**, not in Camunda Modeler, which is for editing the process. A request takes about 10–20 s and Operate refreshes every few seconds, so you see a few snapshots of it, not an animation.

1. In Operate (http://localhost:8080/operate, local login `demo` / `demo`), open **Processes → Generate pun rhyme** and leave the default **Running** filter on, before you click anything.
2. Click **Generate** on the website.
3. When the instance appears in the list, open it. You'll see the active steps marked as it moves, for example the 8 parallel rhyme runs, then `judge`, then the end event.

To look at a request afterwards, turn on the **Finished** filter. The `npm run dev` terminal logs each request's instance key (`generate-rhyme <key>: 200`), which you can search for in Operate.
