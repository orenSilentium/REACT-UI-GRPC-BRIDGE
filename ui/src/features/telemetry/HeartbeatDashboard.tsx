import React, { type CSSProperties } from "react";
import type { StreamClient } from "../../services/streamClient";
import { SignalCharts } from "./SignalCharts";
import {
  formatElapsedAge,
  useHeartbeatStream,
  type HeartbeatStreamState
} from "./useHeartbeatStream";

export interface HeartbeatDashboardProps {
  streamClient: StreamClient;
  autoStart?: boolean;
}

export interface HeartbeatDashboardViewProps {
  telemetry: HeartbeatStreamState;
  onToggleStream: () => void;
  onReconnect: () => void;
}

const toneStyles: Record<HeartbeatStreamState["status"]["tone"], CSSProperties> = {
  neutral: {
    backgroundColor: "#eef2ff",
    color: "#3730a3",
    borderColor: "#c7d2fe"
  },
  success: {
    backgroundColor: "#ecfdf5",
    color: "#047857",
    borderColor: "#a7f3d0"
  },
  warning: {
    backgroundColor: "#fffbeb",
    color: "#b45309",
    borderColor: "#fde68a"
  },
  danger: {
    backgroundColor: "#fef2f2",
    color: "#b91c1c",
    borderColor: "#fecaca"
  }
};

function renderHeartbeatField(field: HeartbeatStreamState["heartbeatFields"][number]) {
  return React.createElement(
    "article",
    {
      key: field.key,
      style: {
        border: "1px solid #d1d5db",
        borderRadius: "0.6rem",
        padding: "0.85rem",
        backgroundColor: field.missing ? "#f9fafb" : "#ffffff"
      }
    },
    [
      React.createElement(
        "div",
        {
          key: "label",
          style: { color: "#6b7280", fontSize: "0.9rem" }
        },
        field.label
      ),
      React.createElement(
        "div",
        {
          key: "value",
          style: { fontSize: "1.5rem", fontWeight: 700, marginTop: "0.2rem" }
        },
        field.value
      ),
      React.createElement(
        "p",
        {
          key: "hint",
          style: { marginBottom: 0, color: "#4b5563", fontSize: "0.92rem" }
        },
        field.missing ? `Missing data is shown explicitly. ${field.hint}` : field.hint
      )
    ]
  );
}

export function HeartbeatDashboardView({
  telemetry,
  onToggleStream,
  onReconnect
}: HeartbeatDashboardViewProps) {
  const toggleLabel = telemetry.isStreaming ? "Pause telemetry" : "Resume telemetry";

  return React.createElement(
    "section",
    {
      "aria-label": "Telemetry dashboard",
      style: { display: "grid", gap: "1rem" }
    },
    [
      React.createElement(
        "div",
        {
          key: "header",
          style: {
            display: "flex",
            justifyContent: "space-between",
            alignItems: "flex-start",
            gap: "1rem",
            flexWrap: "wrap"
          }
        },
        [
          React.createElement(
            "div",
            { key: "copy" },
            [
              React.createElement(
                "h2",
                {
                  key: "title",
                  style: { marginTop: 0, marginBottom: "0.35rem" }
                },
                "Telemetry dashboard"
              ),
              React.createElement(
                "p",
                {
                  key: "desc",
                  style: { marginTop: 0, marginBottom: 0, color: "#4b5563", maxWidth: "60rem" }
                },
                "Live heartbeat fields and signal arrays are shown together so operators can tell whether command decisions are being made from current data, stale data, or no data."
              )
            ]
          ),
          React.createElement(
            "div",
            {
              key: "actions",
              style: { display: "flex", gap: "0.6rem", flexWrap: "wrap" }
            },
            [
              React.createElement(
                "button",
                {
                  key: "toggle",
                  type: "button",
                  onClick: onToggleStream,
                  style: { padding: "0.55rem 0.8rem" }
                },
                toggleLabel
              ),
              React.createElement(
                "button",
                {
                  key: "reconnect",
                  type: "button",
                  onClick: onReconnect,
                  disabled: !telemetry.isStreaming,
                  style: { padding: "0.55rem 0.8rem" }
                },
                "Reconnect stream"
              )
            ]
          )
        ]
      ),
      React.createElement(
        "article",
        {
          key: "status",
          style: {
            border: "1px solid #d1d5db",
            borderRadius: "0.75rem",
            padding: "1rem",
            backgroundColor: "#ffffff"
          }
        },
        [
          React.createElement(
            "div",
            {
              key: "status-header",
              style: {
                display: "flex",
                justifyContent: "space-between",
                gap: "0.75rem",
                alignItems: "center",
                flexWrap: "wrap"
              }
            },
            [
              React.createElement(
                "div",
                { key: "left" },
                [
                  React.createElement(
                    "h3",
                    {
                      key: "title",
                      style: { marginTop: 0, marginBottom: "0.4rem" }
                    },
                    "Connection health"
                  ),
                  React.createElement(
                    "p",
                    {
                      key: "summary",
                      style: { marginTop: 0, marginBottom: 0, color: "#374151" }
                    },
                    telemetry.status.summary
                  )
                ]
              ),
              React.createElement(
                "span",
                {
                  key: "badge",
                  style: {
                    ...toneStyles[telemetry.status.tone],
                    border: "1px solid",
                    borderRadius: "999px",
                    padding: "0.3rem 0.75rem",
                    fontWeight: 700
                  }
                },
                telemetry.status.label
              )
            ]
          ),
          React.createElement(
            "dl",
            {
              key: "meta",
              style: {
                display: "grid",
                gridTemplateColumns: "repeat(auto-fit, minmax(220px, 1fr))",
                gap: "0.65rem 1rem",
                marginTop: "1rem",
                marginBottom: 0
              }
            },
            [
              ["Stream session", telemetry.isStreaming ? "Active" : "Paused"],
              ["Heartbeat age", formatElapsedAge(telemetry.lastHeartbeatAgeSeconds)],
              ["Detail", telemetry.statusDetail ?? "No additional transport detail reported."],
              ["Latest state", telemetry.lastHeartbeat?.connectionState ?? "Unavailable"]
            ].flatMap(([label, value]) => [
              React.createElement(
                "div",
                {
                  key: `${String(label)}-label`,
                  style: { color: "#6b7280", fontSize: "0.9rem" }
                },
                label
              ),
              React.createElement(
                "div",
                {
                  key: `${String(label)}-value`,
                  style: { fontWeight: 600 }
                },
                value
              )
            ])
          ),
          telemetry.errorMessage
            ? React.createElement(
                "p",
                {
                  key: "error",
                  style: {
                    marginTop: "1rem",
                    marginBottom: 0,
                    color: "#b91c1c"
                  }
                },
                telemetry.errorMessage
              )
            : null
        ]
      ),
      React.createElement(
        "section",
        {
          key: "fields",
          style: { display: "grid", gap: "0.85rem", gridTemplateColumns: "repeat(auto-fit, minmax(180px, 1fr))" }
        },
        telemetry.heartbeatFields.map(renderHeartbeatField)
      ),
      React.createElement(
        "article",
        {
          key: "signals",
          style: {
            border: "1px solid #d1d5db",
            borderRadius: "0.75rem",
            padding: "1rem",
            backgroundColor: "#ffffff"
          }
        },
        [
          React.createElement(
            "h3",
            {
              key: "title",
              style: { marginTop: 0, marginBottom: "0.35rem" }
            },
            "Signal summaries"
          ),
          React.createElement(
            "p",
            {
              key: "desc",
              style: { marginTop: 0, color: "#4b5563" }
            },
            "Each chart shows the latest browser-safe signal array from the gateway. Empty series stay visible so missing samples never look like healthy zeroes."
          ),
          React.createElement(SignalCharts, {
            key: "charts",
            summaries: telemetry.signalSummaries
          })
        ]
      )
    ]
  );
}

export function HeartbeatDashboard({ streamClient, autoStart = true }: HeartbeatDashboardProps) {
  const telemetry = useHeartbeatStream(streamClient, { autoStart });

  return React.createElement(HeartbeatDashboardView, {
    telemetry,
    onToggleStream: telemetry.toggle,
    onReconnect: telemetry.reconnect
  });
}
