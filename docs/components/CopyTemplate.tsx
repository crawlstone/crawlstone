import { useState } from "react";

declare const DOKPLOY_TEMPLATE: string;

export function CopyTemplate() {
  const [label, setLabel] = useState("Copy Template");

  const copy = () =>
    navigator.clipboard.writeText(DOKPLOY_TEMPLATE).then(
      () => setLabel("Copied"),
      () => setLabel("Your browser refused to copy"),
    );

  return (
    <button type="button" className="home-action home-action--main" onClick={copy} aria-live="polite">
      {label}
    </button>
  );
}
