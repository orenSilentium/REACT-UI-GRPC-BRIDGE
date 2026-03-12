import assert from "node:assert/strict";
import test from "node:test";
import React from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { HeartbeatDashboardView } from "./HeartbeatDashboard.tsx";
import { SignalCharts } from "./SignalCharts.tsx";
import {
  buildHeartbeatFields,
  buildSignalSummaries,
  buildTelemetryStatus,
  type HeartbeatStreamState
} from "./useHeartbeatStream.ts";

function createTelemetryState(
  overrides: Partial<HeartbeatStreamState> = {}
): HeartbeatStreamState {
  const baseState: HeartbeatStreamState = {
    connectionState: "connected",
    isStreaming: true,
    status: buildTelemetryStatus("connected", true, "Heartbeat frames are flowing."),
    statusDetail: "Heartbeat frames are flowing.",
    errorMessage: null,
    lastHeartbeat: {
      task: 12,
      speed: 3,
      rpm: 1450.4,
      cycles: 24,
      systemStatus: "Nominal",
      connectionState: "connected",
      signals: {
        refs: [1, 2, 3],
        pErrs: [0.1, 0.2],
        vErrs: [0.4],
        spks: []
      }
    },
    lastSignals: {
      refs: [1, 2, 3],
      pErrs: [0.1, 0.2],
      vErrs: [0.4],
      spks: []
    },
    lastHeartbeatAt: Date.now(),
    lastHeartbeatAgeSeconds: 2,
    heartbeatFields: buildHeartbeatFields({
      task: 12,
      speed: 3,
      rpm: 1450.4,
      cycles: 24,
      systemStatus: "Nominal",
      connectionState: "connected",
      signals: {
        refs: [1, 2, 3],
        pErrs: [0.1, 0.2],
        vErrs: [0.4],
        spks: []
      }
    }),
    signalSummaries: buildSignalSummaries({
      refs: [1, 2, 3],
      pErrs: [0.1, 0.2],
      vErrs: [0.4],
      spks: []
    })
  };

  return {
    ...baseState,
    ...overrides
  };
}

test("buildSignalSummaries computes statistics and preserves empty series", () => {
  const summaries = buildSignalSummaries({
    refs: [1, 3, 5],
    pErrs: [],
    vErrs: [-2, 4],
    spks: [10]
  });

  assert.equal(summaries[0]?.average, 3);
  assert.equal(summaries[0]?.latest, 5);
  assert.equal(summaries[1]?.hasData, false);
  assert.equal(summaries[2]?.min, -2);
  assert.equal(summaries[3]?.count, 1);
});

test("HeartbeatDashboardView renders explicit disconnected and missing-data states", () => {
  const telemetry = createTelemetryState({
    connectionState: "disconnected",
    isStreaming: false,
    status: buildTelemetryStatus("disconnected", false, "Heartbeat stream ended by server."),
    statusDetail: "Heartbeat stream ended by server.",
    lastHeartbeat: null,
    lastSignals: null,
    lastHeartbeatAt: null,
    lastHeartbeatAgeSeconds: null,
    heartbeatFields: buildHeartbeatFields(null),
    signalSummaries: buildSignalSummaries(null)
  });

  const html = renderToStaticMarkup(
    React.createElement(HeartbeatDashboardView, {
      telemetry,
      onToggleStream: () => undefined,
      onReconnect: () => undefined
    })
  );

  assert.match(html, /Disconnected/);
  assert.match(html, /No heartbeat frame received yet\./);
  assert.match(html, /Unavailable/);
  assert.match(html, /No samples received yet\./);
});

test("SignalCharts renders sparkline statistics for populated series", () => {
  const html = renderToStaticMarkup(
    React.createElement(SignalCharts, {
      summaries: buildSignalSummaries({
        refs: [1, 2, 3, 4],
        pErrs: [0.2, 0.5],
        vErrs: [0.4, 0.3, 0.2],
        spks: [5, 5.5]
      })
    })
  );

  assert.match(html, /Reference samples/);
  assert.match(html, /Average/);
  assert.match(html, /sparkline/);
  assert.doesNotMatch(html, /No samples received yet\./);
});
