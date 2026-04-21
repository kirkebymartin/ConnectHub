type Props = {
  size?: number;
  /** Falls back to the parent's text color via `currentColor` when omitted. */
  color?: string;
};

/**
 * Hub-and-spoke mark matching the browser-tab favicon. Uses `currentColor`
 * by default so it adopts the surrounding text color — the ConnectHub title
 * next to it picks the tone.
 */
export function ConnectHubLogo({ size = 28, color }: Props) {
  const stroke = color ?? "currentColor";
  const hubFill = color ?? "currentColor";
  return (
    <svg
      xmlns="http://www.w3.org/2000/svg"
      viewBox="0 0 24 24"
      width={size}
      height={size}
      role="img"
      aria-label="ConnectHub"
    >
      <line x1="12" y1="12" x2="12" y2="4"  stroke={stroke} strokeWidth={2} strokeLinecap="round" />
      <line x1="12" y1="12" x2="5"  y2="19" stroke={stroke} strokeWidth={2} strokeLinecap="round" />
      <line x1="12" y1="12" x2="19" y2="19" stroke={stroke} strokeWidth={2} strokeLinecap="round" />
      <circle cx="12" cy="4"  r="2.5" fill={stroke} />
      <circle cx="5"  cy="19" r="2.5" fill={stroke} />
      <circle cx="19" cy="19" r="2.5" fill={stroke} />
      <circle cx="12" cy="12" r="4"   fill={hubFill} opacity={0.85} />
    </svg>
  );
}
