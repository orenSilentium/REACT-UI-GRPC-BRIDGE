import { requestJson } from "../app/queryClient";

declare global {
  interface Window {
    __GRPC_BRIDGE_GATEWAY_BASE_URL?: string;
  }
}

export interface GatewayRuntimeOptions {
  host: string;
  port: number;
  useTls: boolean;
  address: string;
}

export interface GatewayHealthStatus {
  status: string;
}

export interface ParseSystemOrderRequest {
  sourceText: string;
}

export interface ParseSystemOrderResponse {
  schemaJson: string;
  diagnostics: string[];
}

export interface InitOrderRequest {
  systemOrderJson: string;
}

export interface ChangeTaskRequest {
  task: number;
  time: number;
}

export interface ToggleConsoleRequest {
  showConsole: boolean;
}

export interface ToggleRtMessagesRequest {
  enabled: boolean;
}

export interface ConnectedClientDto {
  clientId: string;
  clientName: string;
  isMaster: boolean;
  ipAddress: string;
  connectedAtUtc: number;
}

export interface ConnectedClientsResponse {
  clients: ConnectedClientDto[];
  masterClientId: string;
}

export interface GatewayClientPaths {
  health: string;
  runtime: string;
  parseSystemOrder: string;
  initOrder: string;
  changeTask: string;
  reconnect: string;
  restart: string;
  toggleConsole: string;
  toggleRtMessages: string;
  connectedClients: string;
}

export interface GatewayClientConfig {
  baseUrl?: string;
  paths?: Partial<GatewayClientPaths>;
}

const defaultPaths: GatewayClientPaths = {
  health: "/health",
  runtime: "/runtime",
  parseSystemOrder: "/api/system-order/parse",
  initOrder: "/api/system-order/init",
  changeTask: "/api/commands/change-task",
  reconnect: "/api/commands/reconnect",
  restart: "/api/commands/restart",
  toggleConsole: "/api/commands/toggle-console",
  toggleRtMessages: "/api/commands/toggle-rt-messages",
  connectedClients: "/api/connection/clients"
};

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

export class GatewayClient {
  private readonly baseUrl: string;
  private readonly paths: GatewayClientPaths;

  constructor(config: GatewayClientConfig = {}) {
    this.baseUrl = trimTrailingSlash(config.baseUrl ?? resolveDefaultBaseUrl());
    this.paths = {
      ...defaultPaths,
      ...(config.paths ?? {})
    };
  }

  getHealth(signal?: AbortSignal) {
    return requestJson<GatewayHealthStatus>({
      url: joinUrl(this.baseUrl, this.paths.health),
      method: "GET",
      signal
    });
  }

  getRuntime(signal?: AbortSignal) {
    return requestJson<GatewayRuntimeOptions>({
      url: joinUrl(this.baseUrl, this.paths.runtime),
      method: "GET",
      signal
    });
  }

  parseSystemOrder(request: ParseSystemOrderRequest, signal?: AbortSignal) {
    return requestJson<ParseSystemOrderResponse>({
      url: joinUrl(this.baseUrl, this.paths.parseSystemOrder),
      method: "POST",
      body: request,
      signal
    });
  }

  initializeOrder(request: InitOrderRequest, signal?: AbortSignal) {
    return requestJson<void>({
      url: joinUrl(this.baseUrl, this.paths.initOrder),
      method: "POST",
      body: request,
      signal,
      expectedStatus: [200, 202, 204]
    });
  }

  changeTask(request: ChangeTaskRequest, signal?: AbortSignal) {
    return requestJson<void>({
      url: joinUrl(this.baseUrl, this.paths.changeTask),
      method: "POST",
      body: request,
      signal,
      expectedStatus: [200, 202, 204]
    });
  }

  reconnect(signal?: AbortSignal) {
    return requestJson<void>({
      url: joinUrl(this.baseUrl, this.paths.reconnect),
      method: "POST",
      signal,
      expectedStatus: [200, 202, 204]
    });
  }

  restart(signal?: AbortSignal) {
    return requestJson<void>({
      url: joinUrl(this.baseUrl, this.paths.restart),
      method: "POST",
      signal,
      expectedStatus: [200, 202, 204]
    });
  }

  toggleConsole(request: ToggleConsoleRequest, signal?: AbortSignal) {
    return requestJson<void>({
      url: joinUrl(this.baseUrl, this.paths.toggleConsole),
      method: "POST",
      body: request,
      signal,
      expectedStatus: [200, 202, 204]
    });
  }

  toggleRtMessages(request: ToggleRtMessagesRequest, signal?: AbortSignal) {
    return requestJson<void>({
      url: joinUrl(this.baseUrl, this.paths.toggleRtMessages),
      method: "POST",
      body: request,
      signal,
      expectedStatus: [200, 202, 204]
    });
  }

  getConnectedClients(signal?: AbortSignal) {
    return requestJson<ConnectedClientsResponse>({
      url: joinUrl(this.baseUrl, this.paths.connectedClients),
      method: "GET",
      signal
    });
  }
}

export function createGatewayClient(config?: GatewayClientConfig) {
  return new GatewayClient(config);
}
