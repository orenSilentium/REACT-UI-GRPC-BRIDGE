import React from "react";
import { useGatewayQuery } from "../../app/queryClient";
import { formatGatewayError, type ConnectionApi } from "../connection/connectionApi";

type NotificationLevel = "error" | "info";

export interface ClientsPanelProps {
  api: ConnectionApi;
  onNotify?: (level: NotificationLevel, message: string) => void;
}

function formatConnectedAt(connectedAtUtc: number) {
  if (!Number.isFinite(connectedAtUtc) || connectedAtUtc <= 0) {
    return "Unavailable";
  }

  return new Date(connectedAtUtc * 1000).toLocaleString();
}

export function ClientsPanel({ api, onNotify }: ClientsPanelProps) {
  const clientsQuery = useGatewayQuery((signal) => api.getConnectedClients(signal), [api]);

  const refreshClients = () => {
    void clientsQuery.reload().catch((error: unknown) => {
      onNotify?.("error", formatGatewayError(error));
    });
  };

  return (
    <article style={{ border: "1px solid #d1d5db", borderRadius: "0.6rem", padding: "1rem" }}>
      <header style={{ display: "flex", justifyContent: "space-between", gap: "0.75rem", alignItems: "center" }}>
        <div>
          <h3 style={{ margin: 0 }}>Connected clients</h3>
          <p style={{ marginTop: "0.55rem", marginBottom: 0 }}>
            Read-only snapshot of clients currently reported by the gateway session.
          </p>
        </div>
        <button type="button" onClick={refreshClients}>
          Refresh clients
        </button>
      </header>

      {clientsQuery.isLoading ? <p>Loading connected clients...</p> : null}

      {clientsQuery.error ? (
        <p style={{ color: "#b91c1c" }}>{formatGatewayError(clientsQuery.error)}</p>
      ) : null}

      {!clientsQuery.isLoading && !clientsQuery.error && clientsQuery.data ? (
        clientsQuery.data.clients.length > 0 ? (
          <div style={{ overflowX: "auto", marginTop: "0.75rem" }}>
            <table style={{ width: "100%", borderCollapse: "collapse" }}>
              <thead>
                <tr>
                  <th style={{ textAlign: "left", borderBottom: "1px solid #d1d5db", padding: "0.4rem" }}>
                    Client
                  </th>
                  <th style={{ textAlign: "left", borderBottom: "1px solid #d1d5db", padding: "0.4rem" }}>
                    Address
                  </th>
                  <th style={{ textAlign: "left", borderBottom: "1px solid #d1d5db", padding: "0.4rem" }}>
                    Connected at
                  </th>
                </tr>
              </thead>
              <tbody>
                {clientsQuery.data.clients.map((client) => (
                  <tr key={client.clientId}>
                    <td style={{ borderBottom: "1px solid #e5e7eb", padding: "0.4rem" }}>
                      <strong>{client.clientName || client.clientId}</strong>
                      {client.isMaster || clientsQuery.data?.masterClientId === client.clientId ? (
                        <span
                          style={{
                            marginLeft: "0.45rem",
                            border: "1px solid #22c55e",
                            borderRadius: "999px",
                            padding: "0.1rem 0.45rem",
                            fontSize: "0.8rem",
                            color: "#166534"
                          }}
                        >
                          Master
                        </span>
                      ) : null}
                      <div style={{ color: "#6b7280", fontSize: "0.85rem" }}>{client.clientId}</div>
                    </td>
                    <td style={{ borderBottom: "1px solid #e5e7eb", padding: "0.4rem" }}>{client.ipAddress}</td>
                    <td style={{ borderBottom: "1px solid #e5e7eb", padding: "0.4rem" }}>
                      {formatConnectedAt(client.connectedAtUtc)}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : (
          <p style={{ marginTop: "0.8rem", marginBottom: 0 }}>
            No connected clients were reported by the gateway session.
          </p>
        )
      ) : null}
    </article>
  );
}
