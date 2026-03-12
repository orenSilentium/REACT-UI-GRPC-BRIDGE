import { requestJson } from "../../app/queryClient";
import { createGatewayClient, type GatewayClient } from "../../services/gatewayClient";

declare global {
  interface Window {
    __GRPC_BRIDGE_GATEWAY_BASE_URL?: string;
  }
}

export interface ParseSystemOrderRequest {
  sourceText: string;
  sourcePath?: string | null;
}

export interface ParseSystemOrderResponse {
  schemaJson: string;
  diagnostics: string[];
}

export interface InitOrderRequest {
  systemOrderJson: string;
}

export interface SystemOrderApi {
  parseSource: (request: ParseSystemOrderRequest, signal?: AbortSignal) => Promise<ParseSystemOrderResponse>;
  parseUpload: (file: File, signal?: AbortSignal) => Promise<ParseSystemOrderResponse>;
  initOrder: (request: InitOrderRequest, signal?: AbortSignal) => Promise<void>;
}

export interface SystemOrderApiConfig {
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

class HttpSystemOrderApi implements SystemOrderApi {
  private readonly baseUrl: string;
  private readonly gatewayClient: GatewayClient;

  constructor(baseUrl: string, gatewayClient: GatewayClient) {
    this.baseUrl = trimTrailingSlash(baseUrl);
    this.gatewayClient = gatewayClient;
  }

  parseSource(request: ParseSystemOrderRequest, signal?: AbortSignal) {
    return requestJson<ParseSystemOrderResponse>({
      url: joinUrl(this.baseUrl, "/api/system-order/parse"),
      method: "POST",
      body: {
        sourceText: request.sourceText,
        sourcePath: request.sourcePath ?? null
      },
      signal
    });
  }

  async parseUpload(file: File, signal?: AbortSignal) {
    const sourceText = await file.text();
    const sourcePath = file.name.trim().length > 0 ? file.name : "upload.cs";
    return this.parseSource({ sourceText, sourcePath }, signal);
  }

  initOrder(request: InitOrderRequest, signal?: AbortSignal) {
    return this.gatewayClient.initializeOrder(
      {
        systemOrderJson: request.systemOrderJson
      },
      signal
    );
  }
}

export function createSystemOrderApi(config: SystemOrderApiConfig = {}): SystemOrderApi {
  const baseUrl = trimTrailingSlash(config.baseUrl ?? resolveDefaultBaseUrl());
  const gatewayClient = config.gatewayClient ?? createGatewayClient({ baseUrl });
  return new HttpSystemOrderApi(baseUrl, gatewayClient);
}
