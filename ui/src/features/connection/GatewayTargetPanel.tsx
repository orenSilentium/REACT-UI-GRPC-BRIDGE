import React, { useCallback, useState } from "react";
import { useGatewayQuery } from "../../app/queryClient";
import {
  formatGatewayError,
  formatGatewayTargetSummary,
  validateGatewayTargetPort,
  type ConnectionApi,
  type GatewayTargetResponse,
  type UpdateGatewayTargetRequest
} from "./connectionApi";

export interface GatewayTargetPanelProps {
  api: ConnectionApi;
  onNotify?: (level: "error" | "info", message: string) => void;
}

export interface GatewayTargetPanelViewProps {
  target: GatewayTargetResponse | null;
  isLoading: boolean;
  isBusy: boolean;
  errorMessage: string | null;
  actionMessage: string | null;
  actionError: string | null;
  editHost: string;
  editPort: string;
  editUseTls: boolean;
  onHostChange: (value: string) => void;
  onPortChange: (value: string) => void;
  onUseTlsChange: (value: boolean) => void;
  onApply: () => void;
  onReset: () => void;
}

export function GatewayTargetPanelView({
  target,
  isLoading,
  isBusy,
  errorMessage,
  actionMessage,
  actionError,
  editHost,
  editPort,
  editUseTls,
  onHostChange,
  onPortChange,
  onUseTlsChange,
  onApply,
  onReset
}: GatewayTargetPanelViewProps) {
  const summary = formatGatewayTargetSummary(target);

  return (
    <article style={{ border: "1px solid #d1d5db", borderRadius: "0.6rem", padding: "1rem" }}>
      <header style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: "0.75rem" }}>
        <h3 style={{ margin: 0 }}>Gateway target</h3>
      </header>

      <p style={{ marginTop: "0.75rem", marginBottom: 0 }}>{summary}</p>

      {isLoading ? <p style={{ marginBottom: 0 }}>Loading target settings...</p> : null}
      {errorMessage ? <p style={{ marginBottom: 0, color: "#b91c1c" }}>{errorMessage}</p> : null}

      <fieldset
        style={{ border: "1px solid #e5e7eb", borderRadius: "0.4rem", padding: "0.75rem", marginTop: "0.85rem" }}
        disabled={isBusy}
      >
        <legend style={{ padding: "0 0.3rem", color: "#374151" }}>Override target</legend>

        <div style={{ display: "grid", gap: "0.6rem" }}>
          <label style={{ display: "flex", flexDirection: "column", gap: "0.2rem" }}>
            <span style={{ fontSize: "0.875rem", color: "#6b7280" }}>Host</span>
            <input
              type="text"
              value={editHost}
              onChange={(e) => onHostChange(e.target.value)}
              placeholder="localhost"
              style={{ padding: "0.3rem 0.5rem", borderRadius: "0.3rem", border: "1px solid #d1d5db" }}
            />
          </label>

          <label style={{ display: "flex", flexDirection: "column", gap: "0.2rem" }}>
            <span style={{ fontSize: "0.875rem", color: "#6b7280" }}>Port</span>
            <input
              type="number"
              min={1}
              max={65535}
              value={editPort}
              onChange={(e) => onPortChange(e.target.value)}
              placeholder="7179"
              style={{ padding: "0.3rem 0.5rem", borderRadius: "0.3rem", border: "1px solid #d1d5db" }}
            />
          </label>

          <label style={{ display: "flex", alignItems: "center", gap: "0.5rem" }}>
            <input
              type="checkbox"
              checked={editUseTls}
              onChange={(e) => onUseTlsChange(e.target.checked)}
            />
            <span style={{ fontSize: "0.875rem", color: "#374151" }}>Use TLS</span>
          </label>
        </div>

        <div style={{ display: "flex", gap: "0.6rem", marginTop: "0.75rem" }}>
          <button type="button" onClick={onApply} disabled={isBusy}>
            Apply
          </button>
          <button type="button" onClick={onReset} disabled={isBusy}>
            Reset to current
          </button>
        </div>
      </fieldset>

      {actionMessage ? (
        <p style={{ marginTop: "0.85rem", marginBottom: 0, color: "#065f46" }}>{actionMessage}</p>
      ) : null}
      {actionError ? (
        <p style={{ marginTop: "0.85rem", marginBottom: 0, color: "#b91c1c" }}>{actionError}</p>
      ) : null}
    </article>
  );
}

export function GatewayTargetPanel({ api, onNotify }: GatewayTargetPanelProps) {
  const targetQuery = useGatewayQuery((signal) => api.getGatewayTarget(signal), [api]);
  const [isBusy, setIsBusy] = useState(false);
  const [actionMessage, setActionMessage] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  const currentTarget = targetQuery.data;

  const [editHost, setEditHost] = useState<string>(() => currentTarget?.host ?? "localhost");
  const [editPort, setEditPort] = useState<string>(() => String(currentTarget?.port ?? 7179));
  const [editUseTls, setEditUseTls] = useState<boolean>(() => currentTarget?.useTls ?? false);

  const resetToCurrentTarget = useCallback(() => {
    if (currentTarget) {
      setEditHost(currentTarget.host);
      setEditPort(String(currentTarget.port));
      setEditUseTls(currentTarget.useTls);
    }
    setActionMessage(null);
    setActionError(null);
  }, [currentTarget]);

  const applyTarget = useCallback(async () => {
    const portNum = parseInt(editPort, 10);
    const portError = validateGatewayTargetPort(portNum);
    if (portError) {
      setActionError(portError);
      onNotify?.("error", portError);
      return;
    }

    if (!editHost.trim()) {
      const msg = "Host must not be empty.";
      setActionError(msg);
      onNotify?.("error", msg);
      return;
    }

    setIsBusy(true);
    setActionError(null);
    setActionMessage(null);

    const request: UpdateGatewayTargetRequest = {
      host: editHost.trim(),
      port: portNum,
      useTls: editUseTls
    };

    try {
      const updated = await api.updateGatewayTarget(request);
      await targetQuery.reload();
      setEditHost(updated.host);
      setEditPort(String(updated.port));
      setEditUseTls(updated.useTls);
      const msg = `Gateway target updated to ${updated.address}.`;
      setActionMessage(msg);
      onNotify?.("info", msg);
    } catch (error) {
      const msg = formatGatewayError(error);
      setActionError(msg);
      onNotify?.("error", msg);
    } finally {
      setIsBusy(false);
    }
  }, [api, editHost, editPort, editUseTls, onNotify, targetQuery]);

  return (
    <GatewayTargetPanelView
      target={targetQuery.data}
      isLoading={targetQuery.isLoading}
      isBusy={isBusy}
      errorMessage={targetQuery.error ? formatGatewayError(targetQuery.error) : null}
      actionMessage={actionMessage}
      actionError={actionError}
      editHost={editHost}
      editPort={editPort}
      editUseTls={editUseTls}
      onHostChange={setEditHost}
      onPortChange={setEditPort}
      onUseTlsChange={setEditUseTls}
      onApply={() => void applyTarget()}
      onReset={resetToCurrentTarget}
    />
  );
}
