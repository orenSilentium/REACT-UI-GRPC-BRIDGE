import React, { useCallback, useState } from "react";
import { useGatewayQuery } from "../../app/queryClient";
import {
  formatConnectionStatusLabel,
  formatConnectionStatusSummary,
  formatGatewayError,
  type ConnectionApi,
  type ConnectionStatusResponse
} from "./connectionApi";

type NotificationLevel = "error" | "info";

export interface ConnectionPanelProps {
  api: ConnectionApi;
  onNotify?: (level: NotificationLevel, message: string) => void;
}

export interface ConnectionPanelViewProps {
  status: ConnectionStatusResponse | null;
  isLoading: boolean;
  isBusy: boolean;
  errorMessage: string | null;
  actionMessage: string | null;
  actionError: string | null;
  onRefresh: () => void;
  onConnect: () => void;
  onDisconnect: () => void;
}

function formatUpdatedTime(value: string | null) {
  if (!value) {
    return "Unavailable";
  }

  const parsed = Date.parse(value);
  if (Number.isNaN(parsed)) {
    return value;
  }

  return new Date(parsed).toLocaleString();
}

export function ConnectionPanelView({
  status,
  isLoading,
  isBusy,
  errorMessage,
  actionMessage,
  actionError,
  onRefresh,
  onConnect,
  onDisconnect
}: ConnectionPanelViewProps) {
  const statusLabel = formatConnectionStatusLabel(status?.status ?? "unknown");
  const summary = formatConnectionStatusSummary(status);

  return (
    <article style={{ border: "1px solid #d1d5db", borderRadius: "0.6rem", padding: "1rem" }}>
      <header style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: "0.75rem" }}>
        <h3 style={{ margin: 0 }}>Connection session</h3>
        <span
          style={{
            border: "1px solid #94a3b8",
            borderRadius: "999px",
            padding: "0.2rem 0.65rem",
            fontWeight: 700
          }}
        >
          {statusLabel}
        </span>
      </header>

      <p style={{ marginTop: "0.75rem", marginBottom: 0 }}>{summary}</p>

      {isLoading ? <p style={{ marginBottom: 0 }}>Loading connection status...</p> : null}
      {errorMessage ? <p style={{ marginBottom: 0, color: "#b91c1c" }}>{errorMessage}</p> : null}

      {status ? (
        <dl style={{ marginTop: "0.85rem", marginBottom: 0, display: "grid", gap: "0.4rem" }}>
          <div>
            <dt style={{ color: "#6b7280" }}>Gateway address</dt>
            <dd style={{ margin: 0 }}>{status.address}</dd>
          </div>
          <div>
            <dt style={{ color: "#6b7280" }}>Connected clients</dt>
            <dd style={{ margin: 0 }}>{status.connectedClientCount}</dd>
          </div>
          <div>
            <dt style={{ color: "#6b7280" }}>Last update</dt>
            <dd style={{ margin: 0 }}>{formatUpdatedTime(status.updatedAtUtc)}</dd>
          </div>
          <div>
            <dt style={{ color: "#6b7280" }}>Gateway detail</dt>
            <dd style={{ margin: 0 }}>{status.errorMessage ?? "No gateway fault reported."}</dd>
          </div>
        </dl>
      ) : null}

      {actionMessage ? (
        <p style={{ marginTop: "0.85rem", marginBottom: 0, color: "#065f46" }}>{actionMessage}</p>
      ) : null}
      {actionError ? (
        <p style={{ marginTop: "0.85rem", marginBottom: 0, color: "#b91c1c" }}>{actionError}</p>
      ) : null}

      <div style={{ display: "flex", gap: "0.6rem", flexWrap: "wrap", marginTop: "0.95rem" }}>
        <button type="button" onClick={onConnect} disabled={isBusy}>
          Connect
        </button>
        <button type="button" onClick={onDisconnect} disabled={isBusy}>
          Disconnect
        </button>
        <button type="button" onClick={onRefresh} disabled={isBusy}>
          Refresh status
        </button>
      </div>
    </article>
  );
}

export function ConnectionPanel({ api, onNotify }: ConnectionPanelProps) {
  const statusQuery = useGatewayQuery((signal) => api.getConnectionStatus(signal), [api]);
  const [isBusy, setIsBusy] = useState(false);
  const [actionMessage, setActionMessage] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  const refreshStatus = useCallback(() => {
    void statusQuery.reload().catch((error: unknown) => {
      const message = formatGatewayError(error);
      setActionError(message);
      onNotify?.("error", message);
    });
  }, [onNotify, statusQuery]);

  const runAction = useCallback(
    async (successMessage: string, action: () => Promise<void>) => {
      setIsBusy(true);
      setActionError(null);
      setActionMessage(null);

      try {
        await action();
        await statusQuery.reload();
        setActionMessage(successMessage);
        onNotify?.("info", successMessage);
      } catch (error) {
        const message = formatGatewayError(error);
        setActionError(message);
        onNotify?.("error", message);
      } finally {
        setIsBusy(false);
      }
    },
    [onNotify, statusQuery]
  );

  const connect = useCallback(() => {
    void runAction("Connection request accepted by the gateway.", () => api.connect());
  }, [api, runAction]);

  const disconnect = useCallback(() => {
    void runAction("Disconnect request accepted by the gateway.", () => api.disconnect());
  }, [api, runAction]);

  return (
    <ConnectionPanelView
      status={statusQuery.data}
      isLoading={statusQuery.isLoading}
      isBusy={isBusy}
      errorMessage={statusQuery.error ? formatGatewayError(statusQuery.error) : null}
      actionMessage={actionMessage}
      actionError={actionError}
      onRefresh={refreshStatus}
      onConnect={connect}
      onDisconnect={disconnect}
    />
  );
}
