import { GatewayRequestError } from "../app/queryClient";

declare global {
  interface Window {
    __GRPC_BRIDGE_GATEWAY_BASE_URL?: string;
  }
}

export type HeartbeatConnectionState = "connected" | "stale" | "disconnected";

export interface SignalArraySet {
  refs: number[];
  pErrs: number[];
  vErrs: number[];
  spks: number[];
}

export interface HeartbeatSnapshot {
  task: number;
  speed: number;
  rpm: number;
  cycles: number;
  systemStatus: string;
  connectionState: HeartbeatConnectionState;
  signals: SignalArraySet;
}

export interface StreamStatusUpdate {
  connectionState: HeartbeatConnectionState;
  detail?: string;
}

export interface StreamEventHandlers {
  onOpen?: () => void;
  onHeartbeat?: (heartbeat: HeartbeatSnapshot) => void;
  onSignalSummary?: (signals: SignalArraySet) => void;
  onStatus?: (update: StreamStatusUpdate) => void;
  onError?: (error: Error) => void;
}

export interface StreamSubscription {
  close: () => void;
}

export interface StreamClientConfig {
  baseUrl?: string;
  heartbeatPath?: string;
}

function trimTrailingSlash(value: string) {
  return value.endsWith("/") ? value.slice(0, -1) : value;
}

function joinUrl(baseUrl: string, path: string) {
  const normalizedPath = path.startsWith("/") ? path : `/${path}`;
  return `${trimTrailingSlash(baseUrl)}${normalizedPath}`;
}

function parseJson<TData>(payload: MessageEvent<string>, eventName: string): TData {
  try {
    return JSON.parse(payload.data) as TData;
  } catch (error) {
    throw new GatewayRequestError(
      `Unable to parse ${eventName} stream payload as JSON`,
      500,
      error instanceof Error ? error.message : String(error)
    );
  }
}

function resolveDefaultBaseUrl() {
  if (typeof window !== "undefined") {
    if (window.__GRPC_BRIDGE_GATEWAY_BASE_URL) {
      return trimTrailingSlash(window.__GRPC_BRIDGE_GATEWAY_BASE_URL);
    }

    return trimTrailingSlash(window.location.origin);
  }

  return "http://localhost:5067";
}

export class StreamClient {
  private readonly baseUrl: string;
  private readonly heartbeatPath: string;

  constructor(config: StreamClientConfig = {}) {
    this.baseUrl = trimTrailingSlash(config.baseUrl ?? resolveDefaultBaseUrl());
    this.heartbeatPath = config.heartbeatPath ?? "/api/stream/heartbeat";
  }

  subscribeToHeartbeat(handlers: StreamEventHandlers): StreamSubscription {
    const source = new EventSource(joinUrl(this.baseUrl, this.heartbeatPath));

    source.onopen = () => {
      handlers.onOpen?.();
    };

    source.onmessage = (event) => {
      handlers.onHeartbeat?.(parseJson<HeartbeatSnapshot>(event, "heartbeat"));
    };

    source.addEventListener("heartbeat", (event) => {
      handlers.onHeartbeat?.(parseJson<HeartbeatSnapshot>(event as MessageEvent<string>, "heartbeat"));
    });

    source.addEventListener("signals", (event) => {
      handlers.onSignalSummary?.(parseJson<SignalArraySet>(event as MessageEvent<string>, "signals"));
    });

    source.addEventListener("status", (event) => {
      handlers.onStatus?.(parseJson<StreamStatusUpdate>(event as MessageEvent<string>, "status"));
    });

    source.onerror = () => {
      handlers.onError?.(new Error("Heartbeat stream disconnected or became unavailable."));
    };

    return {
      close: () => {
        source.close();
      }
    };
  }
}

export function createStreamClient(config?: StreamClientConfig) {
  return new StreamClient(config);
}
