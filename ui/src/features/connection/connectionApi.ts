import { GatewayRequestError, requestJson } from "../../app/queryClient";
import {
  createGatewayClient,
  type ChangeTaskRequest,
  type ConnectedClientsResponse,
  type GatewayClient,
  type ToggleConsoleRequest,
  type ToggleRtMessagesRequest
} from "../../services/gatewayClient";

declare global {
  interface Window {
    __GRPC_BRIDGE_GATEWAY_BASE_URL?: string;
  }
}

export interface ConnectionStatusResponse {
  status: string;
  address: string;
  updatedAtUtc: string;
  errorMessage: string | null;
  connectedClientCount: number;
}

export interface GatewayTargetResponse {
  host: string;
  port: number;
  useTls: boolean;
  address: string;
}

export interface UpdateGatewayTargetRequest {
  host: string;
  port: number;
  useTls: boolean;
}

export interface ConnectionApi {
  getConnectionStatus: (signal?: AbortSignal) => Promise<ConnectionStatusResponse>;
  connect: (signal?: AbortSignal) => Promise<void>;
  disconnect: (signal?: AbortSignal) => Promise<void>;
  getConnectedClients: (signal?: AbortSignal) => Promise<ConnectedClientsResponse>;
  changeTask: (request: ChangeTaskRequest, signal?: AbortSignal) => Promise<void>;
  reconnect: (signal?: AbortSignal) => Promise<void>;
  restart: (signal?: AbortSignal) => Promise<void>;
  toggleConsole: (request: ToggleConsoleRequest, signal?: AbortSignal) => Promise<void>;
  toggleRtMessages: (request: ToggleRtMessagesRequest, signal?: AbortSignal) => Promise<void>;
  getGatewayTarget: (signal?: AbortSignal) => Promise<GatewayTargetResponse>;
  updateGatewayTarget: (
    request: UpdateGatewayTargetRequest,
    signal?: AbortSignal
  ) => Promise<GatewayTargetResponse>;
}

export interface ConnectionApiConfig {
  baseUrl?: string;
  gatewayClient?: GatewayClient;
}

function trimTrailingSlash(value: string) {
  return value.endsWith("/") ? value.slice(0, -1) : value;
}

function joinUrl(baseUrl: string, path: string) {
  const normalizedPath = path.startsWith("/") ? path : `/${path}`;
  return `${trimTrailingSlash(baseUrl)}${normalizedPath}`;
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

function isObject(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null;
}

function readString(value: unknown, fallback: string) {
  return typeof value === "string" && value.trim().length > 0 ? value.trim() : fallback;
}

function normalizeConnectionStatus(value: unknown) {
  return typeof value === "string" && value.trim().length > 0 ? value.trim().toLowerCase() : "unknown";
}

export function formatGatewayError(error: unknown) {
  if (error instanceof GatewayRequestError) {
    if (isObject(error.payload)) {
      const message = readString(error.payload.message, error.message);
      const code = typeof error.payload.code === "string" ? error.payload.code : null;
      const detail =
        typeof error.payload.detail === "string" && error.payload.detail.trim().length > 0
          ? error.payload.detail.trim()
          : null;

      if (detail && code) {
        return `${message} (${code}: ${detail})`;
      }

      if (detail) {
        return `${message} (${detail})`;
      }

      if (code) {
        return `${message} (${code})`;
      }

      return message;
    }

    return error.message;
  }

  if (error instanceof Error) {
    return error.message;
  }

  return String(error);
}

export function formatConnectionStatusLabel(status: string) {
  switch (normalizeConnectionStatus(status)) {
    case "connected":
      return "Connected";
    case "connecting":
      return "Connecting";
    case "reconnecting":
      return "Reconnecting";
    case "faulted":
      return "Faulted";
    case "disconnected":
      return "Disconnected";
    default:
      return "Unknown";
  }
}

export function formatConnectionStatusSummary(status: ConnectionStatusResponse | null) {
  if (!status) {
    return "Connection status has not loaded yet.";
  }

  const state = normalizeConnectionStatus(status.status);
  if (state === "connected") {
    return "Gateway session is connected and command APIs are ready.";
  }

  if (state === "connecting" || state === "reconnecting") {
    return "Gateway session is negotiating connection state.";
  }

  if (state === "faulted") {
    return status.errorMessage?.trim() || "Gateway session entered a faulted state.";
  }

  if (state === "unknown") {
    return "Gateway session status is unavailable. Refresh status or reconnect to reload the runtime state.";
  }

  return "Gateway session is disconnected. Connect before running control commands.";
}

export function validateGatewayTargetPort(port: number): string | null {
  if (!Number.isInteger(port) || port < 1 || port > 65535) {
    return "Port must be an integer between 1 and 65535.";
  }
  return null;
}

export function formatGatewayTargetSummary(target: GatewayTargetResponse | null): string {
  if (!target) {
    return "Target settings have not loaded yet.";
  }
  const tls = target.useTls ? "TLS enabled" : "TLS disabled";
  return `${target.address} (${tls})`;
}

class HttpConnectionApi implements ConnectionApi {
  private readonly baseUrl: string;
  private readonly gatewayClient: GatewayClient;

  constructor(baseUrl: string, gatewayClient: GatewayClient) {
    this.baseUrl = trimTrailingSlash(baseUrl);
    this.gatewayClient = gatewayClient;
  }

  getConnectionStatus(signal?: AbortSignal) {
    return requestJson<ConnectionStatusResponse>({
      url: joinUrl(this.baseUrl, "/api/connection/status"),
      method: "GET",
      signal
    });
  }

  connect(signal?: AbortSignal) {
    return requestJson<void>({
      url: joinUrl(this.baseUrl, "/api/connection/connect"),
      method: "POST",
      signal,
      expectedStatus: [200, 202, 204]
    });
  }

  disconnect(signal?: AbortSignal) {
    return requestJson<void>({
      url: joinUrl(this.baseUrl, "/api/connection/disconnect"),
      method: "POST",
      signal,
      expectedStatus: [200, 202, 204]
    });
  }

  getConnectedClients(signal?: AbortSignal) {
    return this.gatewayClient.getConnectedClients(signal);
  }

  changeTask(request: ChangeTaskRequest, signal?: AbortSignal) {
    return this.gatewayClient.changeTask(request, signal);
  }

  reconnect(signal?: AbortSignal) {
    return this.gatewayClient.reconnect(signal);
  }

  restart(signal?: AbortSignal) {
    return this.gatewayClient.restart(signal);
  }

  toggleConsole(request: ToggleConsoleRequest, signal?: AbortSignal) {
    return this.gatewayClient.toggleConsole(request, signal);
  }

  toggleRtMessages(request: ToggleRtMessagesRequest, signal?: AbortSignal) {
    return this.gatewayClient.toggleRtMessages(request, signal);
  }

  getGatewayTarget(signal?: AbortSignal) {
    return requestJson<GatewayTargetResponse>({
      url: joinUrl(this.baseUrl, "/api/runtime/target"),
      method: "GET",
      signal
    });
  }

  updateGatewayTarget(request: UpdateGatewayTargetRequest, signal?: AbortSignal) {
    return requestJson<GatewayTargetResponse>({
      url: joinUrl(this.baseUrl, "/api/runtime/target"),
      method: "PUT",
      body: request,
      signal
    });
  }
}

export function createConnectionApi(config: ConnectionApiConfig = {}): ConnectionApi {
  const baseUrl = trimTrailingSlash(config.baseUrl ?? resolveDefaultBaseUrl());
  const gatewayClient = config.gatewayClient ?? createGatewayClient({ baseUrl });
  return new HttpConnectionApi(baseUrl, gatewayClient);
}
