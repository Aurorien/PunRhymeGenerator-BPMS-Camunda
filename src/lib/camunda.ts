import { NextResponse } from "next/server";
import { errorResponse } from "@src/lib/apiError";

// The C# API in camunda/PunRhyme.Api. It starts the generate-rhyme process
// and waits for it to finish (at most 90 s), so allow a little longer here.
const API_URL = process.env.CAMUNDA_RHYME_API_URL ?? "http://localhost:5137";
const TIMEOUT_MS = 100_000;

export const camundaEnabled = () => process.env.RHYME_BACKEND === "camunda";

type RhymeResult = {
  rhyme?: string;
  outcome?: "noRhymePassed" | "noApprovedPun" | "timeout" | "camundaUnavailable";
  processInstanceKey?: string;
};

// Generates a rhyme through the Camunda process and answers in the same
// shape as askGemini: { text } on success, or { errorCode }.
export async function askCamunda(item: string, language: string) {
  let res: Response;
  try {
    res = await fetch(`${API_URL}/rhymes`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ item, language }),
      signal: AbortSignal.timeout(TIMEOUT_MS),
    });
  } catch (error) {
    console.error(`Camunda rhyme API not reachable at ${API_URL}:`, error);
    return errorResponse("generic", 503);
  }

  const data: RhymeResult = await res.json().catch(() => ({}));
  console.log(
    `generate-rhyme ${data.processInstanceKey ?? "(no instance)"}: ${res.status} ${data.outcome ?? ""}`
  );

  if (res.ok && data.rhyme) {
    return NextResponse.json({ text: data.rhyme });
  }

  switch (data.outcome) {
    // The process ran to the end without a rhyme good enough to show.
    case "noRhymePassed":
    case "noApprovedPun":
      return errorResponse("noResponse", 422);
    // Still running or stuck on an incident (e.g. Gemini quota): see Operate.
    case "timeout":
      return errorResponse("overloaded", 504);
    default:
      return errorResponse("generic", 502);
  }
}
