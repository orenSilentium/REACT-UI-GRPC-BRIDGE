import assert from "node:assert/strict";
import test from "node:test";
import { GatewayRequestError } from "../../app/queryClient.ts";
import {
  formatConnectionStatusLabel,
  formatConnectionStatusSummary,
  formatGatewayError,
  type ConnectionStatusResponse
} from "./connectionApi.ts";

const connectedStatus: ConnectionStatusResponse = {
  status: "connected",
  address: "http://localhost:7179",
  updatedAtUtc: "2026-03-12T17:00:00Z",
  errorMessage: null,
  connectedClientCount: 2
};

test("formatConnectionStatusLabel maps known status values", () => {
  assert.equal(formatConnectionStatusLabel("connected"), "Connected");
  assert.equal(formatConnectionStatusLabel("faulted"), "Faulted");
  assert.equal(formatConnectionStatusLabel("unexpected"), "Unknown");
});

test("formatConnectionStatusSummary reports connected and disconnected narratives", () => {
  assert.match(formatConnectionStatusSummary(connectedStatus), /connected/i);
  assert.match(formatConnectionStatusSummary(null), /not loaded/i);
  assert.match(
    formatConnectionStatusSummary({
      ...connectedStatus,
      status: "disconnected",
      connectedClientCount: 0
    }),
    /disconnected/i
  );
});

test("formatGatewayError prefers structured gateway payloads", () => {
  const error = new GatewayRequestError("request failed", 409, {
    code: "session_not_connected",
    message: "Gateway session is not connected.",
    detail: "Call connect first."
  });

  const formatted = formatGatewayError(error);
  assert.match(formatted, /Gateway session is not connected/);
  assert.match(formatted, /session_not_connected/);
  assert.match(formatted, /Call connect first/);
});
