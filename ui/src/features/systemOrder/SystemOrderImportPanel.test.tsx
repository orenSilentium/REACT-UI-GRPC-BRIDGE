import assert from "node:assert/strict";
import test from "node:test";
import React from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { SystemOrderImportPanelView } from "./SystemOrderImportPanel.tsx";

test("SystemOrderImportPanelView renders parse and init controls with canonical JSON", () => {
  const html = renderToStaticMarkup(
    React.createElement(SystemOrderImportPanelView, {
      sourceText: "namespace Demo; public class Example { public int Count { get; set; } }",
      sourcePath: "Info/SystemOrder.cs",
      isParsing: false,
      canParse: true,
      schemaJson: "{\"sourcePath\":\"Info/SystemOrder.cs\",\"types\":[]}",
      diagnostics: [],
      parseError: null,
      initMessage: "InitOrder accepted by the gateway.",
      initError: null,
      isInitializing: false,
      canInitialize: true,
      onSourceTextChange: () => undefined,
      onFileSelected: () => undefined,
      onParse: () => undefined,
      onInitialize: () => undefined
    })
  );

  assert.match(html, /SystemOrder source input/);
  assert.match(html, /Parse source/);
  assert.match(html, /Canonical JSON preview/);
  assert.match(html, /Initialize order/);
  assert.match(html, /InitOrder accepted by the gateway\./);
});

test("SystemOrderImportPanelView keeps parse errors and diagnostics visible", () => {
  const html = renderToStaticMarkup(
    React.createElement(SystemOrderImportPanelView, {
      sourceText: "namespace Demo; public class Example {",
      sourcePath: "Example.cs",
      isParsing: false,
      canParse: true,
      schemaJson: null,
      diagnostics: ["CS1513: } expected"],
      parseError: "SystemOrder source parsing failed because the input was invalid.",
      initMessage: null,
      initError: "Parse source into canonical JSON before calling InitOrder.",
      isInitializing: false,
      canInitialize: false,
      onSourceTextChange: () => undefined,
      onFileSelected: () => undefined,
      onParse: () => undefined,
      onInitialize: () => undefined
    })
  );

  assert.match(html, /The parser returned diagnostics/);
  assert.match(html, /CS1513: } expected/);
  assert.match(html, /SystemOrder source parsing failed because the input was invalid\./);
  assert.match(html, /Parse source into canonical JSON before calling InitOrder\./);
});
