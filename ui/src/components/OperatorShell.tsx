import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { useGatewayQuery } from "../app/queryClient";
import type { OperatorRouterState } from "../app/router";
import { ClientsPanel } from "../features/clients/ClientsPanel";
import { ConnectionPanel } from "../features/connection/ConnectionPanel";
import { createConnectionApi } from "../features/connection/connectionApi";
import { GatewayTargetPanel } from "../features/connection/GatewayTargetPanel";
import { ControlPanel } from "../features/controls/ControlPanel";
import { HeartbeatDashboard } from "../features/telemetry/HeartbeatDashboard";
import type { GatewayClient } from "../services/gatewayClient";
import type { StreamClient } from "../services/streamClient";

interface OperatorShellProps {
  router: OperatorRouterState;
  gatewayClient: GatewayClient;
  streamClient: StreamClient;
}

interface NotificationItem {
  id: number;
  level: "error" | "info";
  message: string;
}

export function OperatorShell({ router, gatewayClient, streamClient }: OperatorShellProps) {
  const [notifications, setNotifications] = useState<NotificationItem[]>([]);
  const notificationCounter = useRef(1);

  const runtime = useGatewayQuery((signal) => gatewayClient.getRuntime(signal), [gatewayClient]);
  const connectionApi = useMemo(() => createConnectionApi({ gatewayClient }), [gatewayClient]);

  const pushNotification = useCallback((level: NotificationItem["level"], message: string) => {
    setNotifications((current) => [
      ...current.slice(-4),
      {
        id: notificationCounter.current++,
        level,
        message
      }
    ]);
  }, []);

  const clearNotifications = useCallback(() => {
    setNotifications([]);
  }, []);

  useEffect(() => {
    if (!runtime.error) {
      return;
    }

    pushNotification("error", runtime.error.message);
  }, [pushNotification, runtime.error]);

  const isTelemetryRoute = router.currentRoute.id === "telemetry";
  const isConnectionRoute = router.currentRoute.id === "connection";

  return (
    <main style={{ fontFamily: "Segoe UI, Arial, sans-serif", margin: "1.5rem", lineHeight: 1.5 }}>
      <header style={{ marginBottom: "1rem" }}>
        <h1 style={{ margin: 0 }}>gRPC Bridge Operator Console</h1>
        <p style={{ marginTop: "0.5rem" }}>
          Runtime host for connection, SystemOrder, and telemetry workflows.
        </p>
      </header>

      <nav style={{ display: "flex", gap: "0.5rem", flexWrap: "wrap", marginBottom: "1rem" }}>
        {router.routes.map((route) => (
          <button
            key={route.id}
            onClick={() => router.navigate(route.id)}
            style={{
              padding: "0.45rem 0.7rem",
              borderRadius: "0.4rem",
              border: "1px solid #8891a3",
              backgroundColor: router.currentRoute.id === route.id ? "#1f2937" : "#ffffff",
              color: router.currentRoute.id === route.id ? "#ffffff" : "#1f2937",
              cursor: "pointer"
            }}
          >
            {route.label}
          </button>
        ))}
      </nav>

      {notifications.length > 0 ? (
        <section
          aria-live="polite"
          style={{
            marginBottom: "1rem",
            border: "1px solid #d54c4c",
            backgroundColor: "#fff6f6",
            borderRadius: "0.4rem",
            padding: "0.75rem"
          }}
        >
          <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
            <strong>Gateway notifications</strong>
            <button onClick={clearNotifications}>Clear</button>
          </div>
          <ul style={{ marginTop: "0.5rem", marginBottom: 0 }}>
            {notifications.map((item) => (
              <li key={item.id} style={{ color: item.level === "error" ? "#9d1b1b" : "#1f2937" }}>
                {item.message}
              </li>
            ))}
          </ul>
        </section>
      ) : null}

      <section
        style={{
          display: "grid",
          gap: "1rem",
          gridTemplateColumns: "repeat(auto-fit, minmax(300px, 1fr))",
          marginBottom: "1rem"
        }}
      >
        <article style={{ border: "1px solid #d1d5db", borderRadius: "0.4rem", padding: "0.75rem" }}>
          <h2 style={{ marginTop: 0 }}>Gateway runtime</h2>
          {runtime.isLoading ? <p>Loading runtime configuration...</p> : null}
          {!runtime.isLoading && runtime.error ? (
            <p style={{ color: "#9d1b1b" }}>Unable to load runtime configuration.</p>
          ) : null}
          {!runtime.isLoading && !runtime.error && runtime.data ? (
            <dl style={{ margin: 0 }}>
              <dt>Address</dt>
              <dd>{runtime.data.address}</dd>
              <dt>Host</dt>
              <dd>{runtime.data.host}</dd>
              <dt>Port</dt>
              <dd>{runtime.data.port}</dd>
            </dl>
          ) : null}
          <button onClick={() => void runtime.reload()} style={{ marginTop: "0.75rem" }}>
            Refresh runtime
          </button>
        </article>

        <article style={{ border: "1px solid #d1d5db", borderRadius: "0.4rem", padding: "0.75rem" }}>
          <h2 style={{ marginTop: 0 }}>{router.currentRoute.label} workspace</h2>
          <p>{router.currentRoute.description}</p>
          <p style={{ marginBottom: 0 }}>
            {isTelemetryRoute
              ? "The telemetry route consumes the shared browser-safe stream and keeps missing data visible so operators can see whether a command decision is based on current, stale, or absent runtime data."
              : "This route stays wired to the shared gateway foundation so feature beads can add panels without replacing the shell infrastructure."}
          </p>
        </article>
      </section>

      <section style={{ border: "1px solid #d1d5db", borderRadius: "0.4rem", padding: "0.75rem" }}>
        {isTelemetryRoute ? (
          <HeartbeatDashboard streamClient={streamClient} />
        ) : isConnectionRoute ? (
          <div style={{ display: "grid", gap: "0.85rem" }}>
            <GatewayTargetPanel api={connectionApi} onNotify={pushNotification} />
            <ConnectionPanel api={connectionApi} onNotify={pushNotification} />
            <ControlPanel api={connectionApi} onNotify={pushNotification} />
            <ClientsPanel api={connectionApi} onNotify={pushNotification} />
          </div>
        ) : (
          <>
            <h2 style={{ marginTop: 0 }}>{router.currentRoute.label} workspace</h2>
            <p>{router.currentRoute.description}</p>
            <p>
              This route is a feature host wired to the shared gateway and stream clients. Feature
              beads will add panels here without replacing the shell infrastructure.
            </p>
          </>
        )}
      </section>
    </main>
  );
}
