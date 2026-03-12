import assert from "node:assert/strict";
import test from "node:test";
import {
  formatGatewayTargetSummary,
  validateGatewayTargetPort,
  type GatewayTargetResponse
} from "./connectionApi.ts";

const selfTestTarget: GatewayTargetResponse = {
  host: "localhost",
  port: 7179,
  useTls: false,
  address: "http://localhost:7179"
};

test("formatGatewayTargetSummary reports the target address and TLS state", () => {
  const summary = formatGatewayTargetSummary(selfTestTarget);
  assert.match(summary, /localhost/);
  assert.match(summary, /7179/);
  assert.match(summary, /TLS disabled/i);
});

test("formatGatewayTargetSummary shows TLS enabled for a TLS target", () => {
  const tlsTarget: GatewayTargetResponse = {
    host: "secure.example.com",
    port: 443,
    useTls: true,
    address: "https://secure.example.com:443"
  };

  const summary = formatGatewayTargetSummary(tlsTarget);
  assert.match(summary, /TLS enabled/i);
  assert.match(summary, /443/);
});

test("formatGatewayTargetSummary returns a fallback when target is null", () => {
  const summary = formatGatewayTargetSummary(null);
  assert.match(summary, /not loaded/i);
});

test("validateGatewayTargetPort returns null for valid ports", () => {
  assert.equal(validateGatewayTargetPort(1), null);
  assert.equal(validateGatewayTargetPort(7179), null);
  assert.equal(validateGatewayTargetPort(65535), null);
});

test("validateGatewayTargetPort returns an error message for port 0", () => {
  const error = validateGatewayTargetPort(0);
  assert.notEqual(error, null);
  assert.match(error!, /1 and 65535/);
});

test("validateGatewayTargetPort returns an error message for port 65536", () => {
  const error = validateGatewayTargetPort(65536);
  assert.notEqual(error, null);
  assert.match(error!, /1 and 65535/);
});

test("validateGatewayTargetPort returns an error message for negative ports", () => {
  const error = validateGatewayTargetPort(-1);
  assert.notEqual(error, null);
});

test("validateGatewayTargetPort returns an error message for non-integer ports", () => {
  const error = validateGatewayTargetPort(80.5);
  assert.notEqual(error, null);
});
