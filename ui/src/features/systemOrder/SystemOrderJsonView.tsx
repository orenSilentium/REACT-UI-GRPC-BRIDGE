import React, { useMemo } from "react";

export interface SystemOrderJsonViewProps {
  sourcePath: string | null;
  schemaJson: string | null;
  diagnostics: readonly string[];
  parseError: string | null;
  initMessage: string | null;
  initError: string | null;
  isParsing: boolean;
  isInitializing: boolean;
  canInitialize: boolean;
  onInitialize: () => void;
}

export function SystemOrderJsonView({
  sourcePath,
  schemaJson,
  diagnostics,
  parseError,
  initMessage,
  initError,
  isParsing,
  isInitializing,
  canInitialize,
  onInitialize
}: SystemOrderJsonViewProps) {
  const formattedJson = useMemo(() => {
    if (!schemaJson) {
      return null;
    }

    try {
      return JSON.stringify(JSON.parse(schemaJson), null, 2);
    } catch {
      return schemaJson;
    }
  }, [schemaJson]);

  return (
    <article style={{ border: "1px solid #d1d5db", borderRadius: "0.6rem", padding: "1rem" }}>
      <header style={{ marginBottom: "0.75rem" }}>
        <h3 style={{ margin: 0 }}>Canonical JSON preview</h3>
        <p style={{ marginTop: "0.45rem", marginBottom: 0, color: "#4b5563" }}>
          Source path: {sourcePath ?? "inline"}
        </p>
      </header>

      {isParsing ? <p style={{ marginTop: 0 }}>Parsing source...</p> : null}
      {parseError ? <p style={{ marginTop: 0, color: "#b91c1c" }}>{parseError}</p> : null}

      {diagnostics.length > 0 ? (
        <section aria-label="Parse diagnostics" style={{ marginBottom: "0.8rem" }}>
          <p style={{ marginTop: 0, marginBottom: "0.4rem", color: "#92400e" }}>
            The parser returned diagnostics:
          </p>
          <ul style={{ marginTop: 0 }}>
            {diagnostics.map((diagnostic) => (
              <li key={diagnostic}>{diagnostic}</li>
            ))}
          </ul>
        </section>
      ) : null}

      {formattedJson ? (
        <pre
          style={{
            marginTop: 0,
            maxHeight: "24rem",
            overflow: "auto",
            padding: "0.75rem",
            borderRadius: "0.4rem",
            border: "1px solid #e5e7eb",
            backgroundColor: "#f9fafb"
          }}
        >
          {formattedJson}
        </pre>
      ) : (
        <p style={{ marginTop: 0, color: "#6b7280" }}>
          Parse a source file to preview canonical JSON before submitting InitOrder.
        </p>
      )}

      <div style={{ display: "flex", gap: "0.65rem", flexWrap: "wrap", marginTop: "0.75rem" }}>
        <button type="button" onClick={onInitialize} disabled={!canInitialize || isInitializing}>
          {isInitializing ? "Initializing order..." : "Initialize order"}
        </button>
      </div>

      {initMessage ? <p style={{ marginBottom: 0, color: "#065f46" }}>{initMessage}</p> : null}
      {initError ? <p style={{ marginBottom: 0, color: "#b91c1c" }}>{initError}</p> : null}
    </article>
  );
}
