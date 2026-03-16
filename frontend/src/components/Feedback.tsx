export function LoadingBlock({ label = 'Loading...' }: { label?: string }) {
  return <div className="panel">{label}</div>;
}

export function ErrorBlock({ message }: { message: string }) {
  return <div className="panel panel--error">{message}</div>;
}
