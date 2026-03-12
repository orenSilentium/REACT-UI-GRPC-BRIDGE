import { useCallback, useEffect, useRef, useState } from "react";
import { useGatewayQuery } from "../app/queryClient";
import type { OperatorRouterState } from "../app/router";
import type { GatewayClient } from "../services/gatewayClient";
import type {
  HeartbeatConnectionState,
  HeartbeatSnapshot,
  StreamClient,
  StreamSubscription
} from "../services/streamClient";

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

function formatConnectionState(value: HeartbeatConnectionState | "idle" | "connecting") {
  switch (value) {
    case "connected":
      return "Connected";
    case "stale":
      return "Stale";
    case "disconnected":
      return "Disconnected";
    case "connecting":
      return "Connecting";
    default:
      return "Idle";
  }
}

export function OperatorShell({ router, gatewayClient, streamClient }: OperatorShellProps) {
  const [notifications, setNotifications] = useState<NotificationItem[]>([]);
  const [streamState, setStreamState] =
    useState<HeartbeatConnectionState | "idle" | "connecting">("idle");
  const [lastHeartbeat, setLastHeartbeat] = useState<HeartbeatSnapshot | null>(null);
  const streamRef = useRef<StreamSubscription | null>(null);
  const notificationCounter = useRef(1);

  const runtime = useGatewayQuery((signal) => gatewayClient.getRuntime(signal), [gatewayClient]);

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

  const stopStream = useCallback(() => {
    streamRef.current?.close();
    streamRef.current = null;
    setStreamState("idle");
  }, []);

  const startStream = useCallback(() => {
    if (streamRef.current) {
      return;
    }

    setStreamState("connecting");

    streamRef.current = streamClient.subscribeToHeartbeat({
      onOpen: () => {
        setStreamState("connected");
      },
      onHeartbeat: (heartbeat) => {
        setStreamState(heartbeat.connectionState ?? "connected");
        setLastHeartbeat(heartbeat);
      },
      onStatus: (update) => {
        setStreamState(update.connectionState);
      },
      onError: (error) => {
        setStreamState("disconnected");
        pushNotification("error", error.message);
      }
    });
  }, [pushNotification, streamClient]);

  useEffect(() => {
    if (!runtime.error) {
      return;
    }

    pushNotification("error", runtime.error.message);
  }, [pushNotification, runtime.error]);

  useEffect(
    () => () => {
      streamRef.current?.close();
    },
    []
  );

  const streamButtonLabel = streamRef.current ? "Stop heartbeat stream" : "Start heartbeat stream";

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
          gridTemplateColumns: "repeat(auto-fit, minmax(280px, 1fr))",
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
          <h2 style={{ marginTop: 0 }}>Heartbeat stream</h2>
          <p>
            Current state: <strong>{formatConnectionState(streamState)}</strong>
          </p>
          {lastHeartbeat ? (
            <dl style={{ margin: 0 }}>
              <dt>Task</dt>
              <dd>{lastHeartbeat.task}</dd>
              <dt>RPM</dt>
              <dd>{lastHeartbeat.rpm}</dd>
              <dt>System status</dt>
              <dd>{lastHeartbeat.systemStatus}</dd>
            </dl>
          ) : (
            <p>No heartbeat received yet.</p>
          )}
          <button
            onClick={streamRef.current ? stopStream : startStream}
            style={{ marginTop: "0.75rem" }}
          >
            {streamButtonLabel}
          </button>
        </article>
      </section>

      <section style={{ border: "1px solid #d1d5db", borderRadius: "0.4rem", padding: "0.75rem" }}>
        <h2 style={{ marginTop: 0 }}>{router.currentRoute.label} workspace</h2>
        <p>{router.currentRoute.description}</p>
        <p>
          This route is a feature host wired to the shared gateway and stream clients. Feature beads
          will add panels here without replacing the shell infrastructure.
        </p>
      </section>
    </main>
  );
}
