import React from "react";
import ReactDOM from "react-dom/client";
import { App } from "./App";

declare global {
  interface Window {
    __GRPC_BRIDGE_GATEWAY_BASE_URL?: string;
  }
}

const configuredGatewayBaseUrl = import.meta.env.VITE_GATEWAY_BASE_URL?.trim();

if (configuredGatewayBaseUrl) {
  window.__GRPC_BRIDGE_GATEWAY_BASE_URL = configuredGatewayBaseUrl.replace(/\/+$/, "");
}

const rootElement = document.getElementById("root");

if (!rootElement) {
  throw new Error("React root element '#root' was not found.");
}

ReactDOM.createRoot(rootElement).render(
  <React.StrictMode>
    <App />
  </React.StrictMode>
);
