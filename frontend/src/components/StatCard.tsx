interface StatCardProps {
  title: string;
  value: number;
  tone?: 'neutral' | 'warn' | 'danger';
}

export function StatCard({ title, value, tone = 'neutral' }: StatCardProps) {
  return (
    <div className={`stat-card stat-card--${tone}`}>
      <span className="stat-card__title">{title}</span>
      <strong className="stat-card__value">{value}</strong>
    </div>
  );
}
