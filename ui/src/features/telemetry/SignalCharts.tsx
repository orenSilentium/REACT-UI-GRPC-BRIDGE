import React, { type CSSProperties } from "react";
import type { SignalSummary } from "./useHeartbeatStream";

export interface SignalChartsProps {
  summaries: readonly SignalSummary[];
}

const seriesColors: Record<SignalSummary["key"], string> = {
  refs: "#2563eb",
  pErrs: "#dc2626",
  vErrs: "#7c3aed",
  spks: "#0f766e"
};

const chartCardStyle: CSSProperties = {
  border: "1px solid #d1d5db",
  borderRadius: "0.6rem",
  padding: "0.85rem",
  backgroundColor: "#ffffff"
};

function formatStatistic(value: number | null) {
  return value === null ? "Unavailable" : value.toFixed(2);
}

export function buildSparklinePoints(
  values: readonly number[],
  width = 220,
  height = 56,
  padding = 6
) {
  if (values.length === 0) {
    return "";
  }

  if (values.length === 1) {
    const centerY = height / 2;
    return `${padding},${centerY} ${width - padding},${centerY}`;
  }

  const min = Math.min(...values);
  const max = Math.max(...values);
  const domain = max - min || 1;
  const step = (width - padding * 2) / (values.length - 1);

  return values
    .map((value, index) => {
      const x = padding + step * index;
      const normalized = (value - min) / domain;
      const y = padding + (1 - normalized) * (height - padding * 2);
      return `${x.toFixed(1)},${y.toFixed(1)}`;
    })
    .join(" ");
}

function renderSummaryCard(summary: SignalSummary) {
  const sparkline = buildSparklinePoints(summary.values);
  const color = seriesColors[summary.key];

  return React.createElement(
    "article",
    {
      key: summary.key,
      style: chartCardStyle
    },
    [
      React.createElement(
        "div",
        {
          key: "heading",
          style: {
            display: "flex",
            justifyContent: "space-between",
            alignItems: "baseline",
            gap: "0.75rem"
          }
        },
        [
          React.createElement(
            "h4",
            {
              key: "label",
              style: { margin: 0, fontSize: "1rem" }
            },
            summary.label
          ),
          React.createElement(
            "span",
            {
              key: "count",
              style: { color: "#4b5563", fontSize: "0.9rem" }
            },
            `${summary.count} sample${summary.count === 1 ? "" : "s"}`
          )
        ]
      ),
      summary.hasData
        ? React.createElement(
            "svg",
            {
              key: "chart",
              viewBox: "0 0 220 56",
              role: "img",
              "aria-label": `${summary.label} sparkline`,
              style: {
                width: "100%",
                height: "4rem",
                marginTop: "0.75rem",
                display: "block",
                backgroundColor: "#f8fafc",
                borderRadius: "0.45rem"
              }
            },
            [
              React.createElement("polyline", {
                key: "line",
                points: sparkline,
                fill: "none",
                stroke: color,
                strokeWidth: 2.5,
                strokeLinecap: "round",
                strokeLinejoin: "round"
              })
            ]
          )
        : React.createElement(
            "p",
            {
              key: "empty",
              style: {
                marginTop: "0.75rem",
                marginBottom: 0,
                color: "#6b7280"
              }
            },
            "No samples received yet."
          ),
      React.createElement(
        "dl",
        {
          key: "stats",
          style: {
            display: "grid",
            gridTemplateColumns: "repeat(2, minmax(0, 1fr))",
            gap: "0.5rem 0.75rem",
            marginTop: "0.85rem",
            marginBottom: 0
          }
        },
        [
          ["Latest", formatStatistic(summary.latest)],
          ["Average", formatStatistic(summary.average)],
          ["Minimum", formatStatistic(summary.min)],
          ["Maximum", formatStatistic(summary.max)]
        ].flatMap(([label, value]) => [
          React.createElement(
            "div",
            { key: `${summary.key}-${label}-label`, style: { color: "#6b7280", fontSize: "0.9rem" } },
            label
          ),
          React.createElement(
            "div",
            { key: `${summary.key}-${label}-value`, style: { fontWeight: 600 } },
            value
          )
        ])
      )
    ]
  );
}

export function SignalCharts({ summaries }: SignalChartsProps) {
  return React.createElement(
    "div",
    {
      style: {
        display: "grid",
        gap: "0.85rem",
        gridTemplateColumns: "repeat(auto-fit, minmax(220px, 1fr))"
      }
    },
    summaries.map(renderSummaryCard)
  );
}
