import { execFileSync } from "node:child_process";
import readline from "node:readline";

// Keep stdout clean for JSON-RPC messages only.
console.log = (...args) => console.error(...args);

const BLENDSWAP_MCP_URL = "https://blendswap.com/api/mcp";

function readUserEnvVar(name) {
  const fromProcess = process.env[name];
  if (fromProcess && fromProcess.trim()) {
    return fromProcess.trim();
  }
  if (process.platform !== "win32") {
    return null;
  }
  try {
    const out = execFileSync(
      "powershell.exe",
      [
        "-NoProfile",
        "-Command",
        `[Environment]::GetEnvironmentVariable('${name}', 'User')`,
      ],
      { encoding: "utf8", stdio: ["ignore", "pipe", "ignore"] }
    ).trim();
    return out || null;
  } catch {
    return null;
  }
}

const apiKey = readUserEnvVar("BLENDSWAP_API_KEY");
if (!apiKey) {
  console.error("Missing BLENDSWAP_API_KEY in process or Windows User environment.");
  process.exit(1);
}

let sessionId = null;

async function forwardJsonRpc(messageObj) {
  const headers = {
    "Content-Type": "application/json",
    Accept: "application/json, text/event-stream",
    Authorization: `Bearer ${apiKey}`,
    "x-api-key": apiKey,
  };
  if (sessionId) {
    headers["Mcp-Session-Id"] = sessionId;
  }

  const res = await fetch(BLENDSWAP_MCP_URL, {
    method: "POST",
    headers,
    body: JSON.stringify(messageObj),
  });

  const nextSession = res.headers.get("mcp-session-id");
  if (nextSession) {
    sessionId = nextSession;
  }

  const text = await res.text();
  if (!res.ok) {
    if (messageObj.id !== undefined) {
      process.stdout.write(
        JSON.stringify({
          jsonrpc: "2.0",
          id: messageObj.id,
          error: {
            code: -32000,
            message: `BlendSwap MCP HTTP ${res.status}`,
            data: text.slice(0, 500),
          },
        }) + "\n"
      );
    }
    return;
  }

  if (!text.trim()) {
    return;
  }

  const contentType = res.headers.get("content-type") || "";
  if (contentType.includes("text/event-stream")) {
    for (const line of text.split(/\r?\n/)) {
      if (line.startsWith("data:")) {
        const data = line.slice(5).trim();
        if (data && data !== "[DONE]") {
          process.stdout.write(data + "\n");
        }
      }
    }
    return;
  }

  process.stdout.write(text.trim() + "\n");
}

const rl = readline.createInterface({
  input: process.stdin,
  crlfDelay: Infinity,
});

let queue = Promise.resolve();
rl.on("line", (line) => {
  const trimmed = line.trim();
  if (!trimmed) {
    return;
  }
  queue = queue.then(async () => {
    let parsed;
    try {
      parsed = JSON.parse(trimmed);
    } catch (err) {
      console.error("Invalid JSON on stdin:", err.message);
      return;
    }
    try {
      await forwardJsonRpc(parsed);
    } catch (err) {
      if (parsed.id !== undefined) {
        process.stdout.write(
          JSON.stringify({
            jsonrpc: "2.0",
            id: parsed.id,
            error: {
              code: -32603,
              message: err?.message || "BlendSwap bridge error",
            },
          }) + "\n"
        );
      }
    }
  });
});
