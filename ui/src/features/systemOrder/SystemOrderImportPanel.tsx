import React, { useCallback, useMemo } from "react";
import type { GatewayClient } from "../../services/gatewayClient";
import { SystemOrderJsonView } from "./SystemOrderJsonView";
import { createSystemOrderApi, type SystemOrderApi } from "./systemOrderApi";
import { useSystemOrderParser } from "./useSystemOrderParser";

type NotificationLevel = "error" | "info";

export interface SystemOrderImportPanelProps {
  api?: SystemOrderApi;
  gatewayClient?: GatewayClient;
  onNotify?: (level: NotificationLevel, message: string) => void;
}

export interface SystemOrderImportPanelViewProps {
  sourceText: string;
  sourcePath: string | null;
  isParsing: boolean;
  canParse: boolean;
  schemaJson: string | null;
  diagnostics: readonly string[];
  parseError: string | null;
  initMessage: string | null;
  initError: string | null;
  isInitializing: boolean;
  canInitialize: boolean;
  onSourceTextChange: (value: string) => void;
  onFileSelected: (file: File) => void;
  onParse: () => void;
  onInitialize: () => void;
}

export function SystemOrderImportPanelView({
  sourceText,
  sourcePath,
  isParsing,
  canParse,
  schemaJson,
  diagnostics,
  parseError,
  initMessage,
  initError,
  isInitializing,
  canInitialize,
  onSourceTextChange,
  onFileSelected,
  onParse,
  onInitialize
}: SystemOrderImportPanelViewProps) {
  return (
    <section style={{ display: "grid", gap: "0.85rem" }}>
      <article style={{ border: "1px solid #d1d5db", borderRadius: "0.6rem", padding: "1rem" }}>
        <header>
          <h3 style={{ marginTop: 0, marginBottom: "0.4rem" }}>SystemOrder source input</h3>
          <p style={{ marginTop: 0, color: "#4b5563", marginBottom: 0 }}>
            Paste C# source or upload a <code>.cs</code> file, then parse to canonical JSON.
          </p>
        </header>

        <div style={{ marginTop: "0.75rem", display: "grid", gap: "0.5rem" }}>
          <label htmlFor="system-order-upload">Upload source file</label>
          <input
            id="system-order-upload"
            type="file"
            accept=".cs,text/plain"
            onChange={(event) => {
              const file = event.currentTarget.files?.[0];
              if (!file) {
                return;
              }

              onFileSelected(file);
              event.currentTarget.value = "";
            }}
          />
        </div>

        <label
          htmlFor="system-order-source"
          style={{ display: "grid", gap: "0.45rem", marginTop: "0.8rem" }}
        >
          Source text
          <textarea
            id="system-order-source"
            value={sourceText}
            onChange={(event) => onSourceTextChange(event.currentTarget.value)}
            rows={16}
            spellCheck={false}
            style={{
              width: "100%",
              resize: "vertical",
              fontFamily: "Consolas, Menlo, monospace",
              borderRadius: "0.45rem",
              border: "1px solid #d1d5db",
              padding: "0.6rem"
            }}
          />
        </label>

        <p style={{ marginBottom: 0, color: "#6b7280" }}>
          Active source label: <strong>{sourcePath ?? "inline"}</strong>
        </p>

        <div style={{ display: "flex", gap: "0.65rem", flexWrap: "wrap", marginTop: "0.85rem" }}>
          <button type="button" onClick={onParse} disabled={!canParse || isParsing}>
            {isParsing ? "Parsing source..." : "Parse source"}
          </button>
        </div>
      </article>

      <SystemOrderJsonView
        sourcePath={sourcePath}
        schemaJson={schemaJson}
        diagnostics={diagnostics}
        parseError={parseError}
        initMessage={initMessage}
        initError={initError}
        isParsing={isParsing}
        isInitializing={isInitializing}
        canInitialize={canInitialize}
        onInitialize={onInitialize}
      />
    </section>
  );
}

export function SystemOrderImportPanel({ api, gatewayClient, onNotify }: SystemOrderImportPanelProps) {
  const resolvedApi = useMemo(
    () => api ?? createSystemOrderApi({ gatewayClient }),
    [api, gatewayClient]
  );

  const {
    sourceText,
    sourcePath,
    schemaJson,
    diagnostics,
    parseError,
    initMessage,
    initError,
    isParsing,
    isInitializing,
    canParse,
    canInitialize,
    setSourceText,
    loadSourceFile,
    parseSource,
    initializeOrder
  } = useSystemOrderParser({
    api: resolvedApi,
    onNotify
  });

  const handleFileSelected = useCallback(
    (file: File) => {
      void loadSourceFile(file);
    },
    [loadSourceFile]
  );

  const handleParse = useCallback(() => {
    void parseSource();
  }, [parseSource]);

  const handleInitialize = useCallback(() => {
    void initializeOrder();
  }, [initializeOrder]);

  return (
    <SystemOrderImportPanelView
      sourceText={sourceText}
      sourcePath={sourcePath}
      isParsing={isParsing}
      canParse={canParse}
      schemaJson={schemaJson}
      diagnostics={diagnostics}
      parseError={parseError}
      initMessage={initMessage}
      initError={initError}
      isInitializing={isInitializing}
      canInitialize={canInitialize}
      onSourceTextChange={setSourceText}
      onFileSelected={handleFileSelected}
      onParse={handleParse}
      onInitialize={handleInitialize}
    />
  );
}
