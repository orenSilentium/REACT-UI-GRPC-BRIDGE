import { useCallback, useMemo, useState } from "react";
import { formatGatewayError } from "../connection/connectionApi";
import type { SystemOrderApi } from "./systemOrderApi";

type NotificationLevel = "error" | "info";

export interface UseSystemOrderParserOptions {
  api: SystemOrderApi;
  initialSourceText?: string;
  initialSourcePath?: string | null;
  onNotify?: (level: NotificationLevel, message: string) => void;
}

export interface UseSystemOrderParserResult {
  sourceText: string;
  sourcePath: string | null;
  schemaJson: string | null;
  diagnostics: string[];
  parseError: string | null;
  initMessage: string | null;
  initError: string | null;
  isParsing: boolean;
  isInitializing: boolean;
  canParse: boolean;
  canInitialize: boolean;
  setSourceText: (value: string) => void;
  loadSourceFile: (file: File) => Promise<void>;
  parseSource: () => Promise<void>;
  initializeOrder: () => Promise<void>;
}

export function useSystemOrderParser({
  api,
  initialSourceText = "",
  initialSourcePath = null,
  onNotify
}: UseSystemOrderParserOptions): UseSystemOrderParserResult {
  const [sourceText, setSourceTextState] = useState(initialSourceText);
  const [sourcePath, setSourcePath] = useState<string | null>(initialSourcePath);
  const [schemaJson, setSchemaJson] = useState<string | null>(null);
  const [diagnostics, setDiagnostics] = useState<string[]>([]);
  const [parseError, setParseError] = useState<string | null>(null);
  const [initMessage, setInitMessage] = useState<string | null>(null);
  const [initError, setInitError] = useState<string | null>(null);
  const [isParsing, setIsParsing] = useState(false);
  const [isInitializing, setIsInitializing] = useState(false);

  const resetOutput = useCallback(() => {
    setSchemaJson(null);
    setDiagnostics([]);
    setParseError(null);
    setInitMessage(null);
    setInitError(null);
  }, []);

  const setSourceText = useCallback(
    (value: string) => {
      setSourceTextState(value);
      resetOutput();
    },
    [resetOutput]
  );

  const loadSourceFile = useCallback(
    async (file: File) => {
      try {
        const text = await file.text();
        setSourcePath(file.name.trim().length > 0 ? file.name : null);
        setSourceTextState(text);
        resetOutput();
        onNotify?.("info", `Loaded source file: ${file.name}`);
      } catch (error) {
        const message = formatGatewayError(error);
        setParseError(message);
        onNotify?.("error", message);
      }
    },
    [onNotify, resetOutput]
  );

  const parseSource = useCallback(async () => {
    if (sourceText.trim().length === 0) {
      const message = "Paste C# source or upload a .cs file before parsing.";
      setParseError(message);
      setSchemaJson(null);
      setDiagnostics([]);
      onNotify?.("error", message);
      return;
    }

    setIsParsing(true);
    setParseError(null);
    setInitMessage(null);
    setInitError(null);

    try {
      const response = await api.parseSource({
        sourceText,
        sourcePath: sourcePath ?? "inline"
      });
      setSchemaJson(response.schemaJson);
      setDiagnostics(Array.isArray(response.diagnostics) ? response.diagnostics : []);
      if (response.diagnostics.length > 0) {
        onNotify?.("info", "Parse completed with diagnostics.");
      } else {
        onNotify?.("info", "SystemOrder source parsed successfully.");
      }
    } catch (error) {
      const message = formatGatewayError(error);
      setParseError(message);
      setSchemaJson(null);
      setDiagnostics([]);
      onNotify?.("error", message);
    } finally {
      setIsParsing(false);
    }
  }, [api, onNotify, sourcePath, sourceText]);

  const initializeOrder = useCallback(async () => {
    if (!schemaJson) {
      const message = "Parse source into canonical JSON before calling InitOrder.";
      setInitError(message);
      onNotify?.("error", message);
      return;
    }

    setIsInitializing(true);
    setInitMessage(null);
    setInitError(null);

    try {
      await api.initOrder({ systemOrderJson: schemaJson });
      const message = "InitOrder accepted by the gateway.";
      setInitMessage(message);
      onNotify?.("info", message);
    } catch (error) {
      const message = formatGatewayError(error);
      setInitError(message);
      onNotify?.("error", message);
    } finally {
      setIsInitializing(false);
    }
  }, [api, onNotify, schemaJson]);

  const canParse = useMemo(() => sourceText.trim().length > 0 && !isParsing, [isParsing, sourceText]);
  const canInitialize = useMemo(
    () => schemaJson !== null && !isParsing && !isInitializing,
    [isInitializing, isParsing, schemaJson]
  );

  return {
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
  };
}
